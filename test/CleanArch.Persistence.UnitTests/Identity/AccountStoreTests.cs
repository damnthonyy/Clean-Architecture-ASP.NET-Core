using CleanArch.Persistence.Context.Seeds.Identity;
using CleanArch.Domain.Enums;
using CleanArch.Application.Contracts.Identity;
using CleanArch.Domain.Entities;
using CleanArch.Persistence.Context;
using CleanArch.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CleanArch.Persistence.UnitTests.Identity;

/// <summary>
/// Exercises <see cref="AccountStore"/> with the real ASP.NET Core Identity stack, registered exactly as
/// <see cref="PersistenceServiceRegistration.AddPersistenceServices"/> does, over an EF Core in-memory
/// store with the seed data.
/// </summary>
public sealed class AccountStoreTests : IDisposable
{
    private const string SeededEmail = DemoAccounts.SuperAdminEmail;
    private const string SeededPassword = "Password@123";

    private readonly ServiceProvider _provider;
    private readonly TestUser _currentUser = new();

    public AccountStoreTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string> { ["ConnectionStrings:CleanArchConnectionString"] = "Server=unused" })
            .Build();

        var databaseName = $"accounts-{Guid.NewGuid()}";
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<ICurrentUser>(_currentUser);
        services.AddPersistenceServices(configuration);
        // Swap SQL Server for the in-memory provider.
        services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
        services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(databaseName));

        _provider = services.BuildServiceProvider();
        using var scope = _provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreated();
        DemoAccounts.SeedAsync(scope.ServiceProvider, SeededPassword).GetAwaiter().GetResult();
    }

    public void Dispose() => _provider.Dispose();

    /// <summary>
    /// One scope per call, like one HTTP request each: the DbContext is NoTracking, so Identity
    /// attaches a fresh user instance on every update and cannot share a context across updates.
    /// </summary>
    private async Task<T> InScope<T>(Func<IAccountStore, Task<T>> action)
    {
        using var scope = _provider.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<IAccountStore>());
    }

    private async Task<ApplicationUser> FindUserAsync(string userId)
    {
        using var scope = _provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByIdAsync(userId);
    }

    private async Task<(string UserId, NewAccount Account, string Password)> CreateAccountAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var account = new NewAccount($"user{suffix}", $"user{suffix}@example.com", "Unit", "Test");
        var creation = await InScope(s => s.CreateAsync(account, "Password@123", Roles.Basic.ToString()));
        Assert.True(creation.Succeeded);
        return (creation.UserId, account, "Password@123");
    }

    private async Task<(NewAccount Account, string Password)> CreateConfirmedAccountAsync()
    {
        var (userId, account, password) = await CreateAccountAsync();
        var code = await InScope(s => s.GenerateEmailConfirmationCodeAsync(userId));
        Assert.NotNull(await InScope(s => s.ConfirmEmailAsync(userId, code)));
        return (account, password);
    }

    [Fact]
    public async Task CheckPassword_SeededUser_ReturnsTheAccountWithItsRoles()
    {
        var account = await InScope(s => s.CheckPasswordAsync(SeededEmail, SeededPassword));

        Assert.NotNull(account);
        Assert.Equal(SeedIds.SuperAdminUser, account.Id);
        Assert.Equal("superadmin", account.UserName);
        Assert.Equal(SeededEmail, account.Email);
        Assert.True(account.EmailConfirmed);
        Assert.Equivalent(new[] { "SuperAdmin", "Admin", "Moderator", "Basic" }, account.Roles);
    }

    [Fact]
    public async Task CheckPassword_UnknownEmailOrWrongPassword_ReturnsNull()
    {
        Assert.Null(await InScope(s => s.CheckPasswordAsync("nobody@example.com", SeededPassword)));
        Assert.Null(await InScope(s => s.CheckPasswordAsync(SeededEmail, "Wrong@123")));
    }

    [Fact]
    public async Task CheckPassword_FiveWrongPasswords_LockTheAccount()
    {
        var (account, password) = await CreateConfirmedAccountAsync();

        for (var attempt = 0; attempt < 5; attempt++)
        {
            Assert.Null(await InScope(s => s.CheckPasswordAsync(account.Email, "Wrong@123")));
        }

        // Even the right password is refused while the account is locked.
        Assert.Null(await InScope(s => s.CheckPasswordAsync(account.Email, password)));
    }

    [Fact]
    public async Task CheckPassword_Success_ResetsTheFailureCount()
    {
        var (account, password) = await CreateConfirmedAccountAsync();

        for (var attempt = 0; attempt < 4; attempt++)
        {
            await InScope(s => s.CheckPasswordAsync(account.Email, "Wrong@123"));
        }
        Assert.NotNull(await InScope(s => s.CheckPasswordAsync(account.Email, password)));
        await InScope(s => s.CheckPasswordAsync(account.Email, "Wrong@123"));

        Assert.NotNull(await InScope(s => s.CheckPasswordAsync(account.Email, password)));
    }

    [Fact]
    public async Task Create_AddsAnUnconfirmedAccount_WithTheRole()
    {
        var (userId, account, password) = await CreateAccountAsync();

        var user = await FindUserAsync(userId);
        var signIn = await InScope(s => s.CheckPasswordAsync(account.Email, password));

        Assert.Equal(account.UserName, user.UserName);
        Assert.Equal("Unit", user.FirstName);
        Assert.False(user.EmailConfirmed);
        Assert.Equal(["Basic"], signIn.Roles);
    }

    [Fact]
    public async Task Create_WeakPassword_IsRefusedWithIdentityErrors()
    {
        var creation = await InScope(s => s.CreateAsync(
            new NewAccount("weakling", "weak@example.com", "Weak", "Password"), "weak", Roles.Basic.ToString()));

        Assert.False(creation.Succeeded);
        Assert.Null(creation.UserId);
        Assert.NotEmpty(creation.Errors);
    }

    [Fact]
    public async Task UserNameAndEmailExists_FindSeededAccounts()
    {
        Assert.True(await InScope(s => s.UserNameExistsAsync("superadmin")));
        Assert.False(await InScope(s => s.UserNameExistsAsync("nobody")));
        Assert.True(await InScope(s => s.EmailExistsAsync(SeededEmail)));
        Assert.False(await InScope(s => s.EmailExistsAsync("nobody@example.com")));
    }

    [Fact]
    public async Task ConfirmEmail_WithIssuedCode_ConfirmsTheAccount()
    {
        var (userId, _, _) = await CreateAccountAsync();
        var code = await InScope(s => s.GenerateEmailConfirmationCodeAsync(userId));

        var confirmed = await InScope(s => s.ConfirmEmailAsync(userId, code));

        Assert.Equal(userId, confirmed.Id);
        Assert.True(confirmed.EmailConfirmed);
        Assert.True((await FindUserAsync(userId)).EmailConfirmed);
    }

    [Theory]
    [InlineData("Y29kZQ")]             // valid base64url, not a token
    [InlineData("%%%not-base64%%%")]   // not base64url at all
    public async Task ConfirmEmail_InvalidCode_ReturnsNull(string code)
    {
        var (userId, _, _) = await CreateAccountAsync();

        Assert.Null(await InScope(s => s.ConfirmEmailAsync(userId, code)));
        Assert.False((await FindUserAsync(userId)).EmailConfirmed);
    }

    [Fact]
    public async Task ConfirmEmail_UnknownUser_ReturnsNull()
    {
        Assert.Null(await InScope(s => s.ConfirmEmailAsync("unknown-user-id", "Y29kZQ")));
    }

    [Fact]
    public async Task PasswordReset_WithIssuedCode_ChangesThePassword()
    {
        var code = await InScope(s => s.GeneratePasswordResetCodeAsync(SeededEmail));

        var reset = await InScope(s => s.ResetPasswordAsync(SeededEmail, code, "NewPassword@456"));

        Assert.True(reset);
        Assert.Null(await InScope(s => s.CheckPasswordAsync(SeededEmail, SeededPassword)));
        Assert.NotNull(await InScope(s => s.CheckPasswordAsync(SeededEmail, "NewPassword@456")));
    }

    [Fact]
    public async Task PasswordReset_UnknownEmail_HasNoCode_AndIsRefused()
    {
        Assert.Null(await InScope(s => s.GeneratePasswordResetCodeAsync("nobody@example.com")));
        Assert.False(await InScope(s => s.ResetPasswordAsync("nobody@example.com", "x", "NewPassword@456")));
    }

    [Fact]
    public async Task PasswordReset_InvalidCode_IsRefused()
    {
        Assert.False(await InScope(s => s.ResetPasswordAsync(SeededEmail, "invalid", "NewPassword@456")));
    }

    [Fact]
    public async Task DemoAccounts_AreCreatedOnce_WithTheirRoles()
    {
        using (var scope = _provider.CreateScope())
        {
            // A second run, like a second start of the API, changes nothing.
            await DemoAccounts.SeedAsync(scope.ServiceProvider, SeededPassword);
        }

        var basic = await InScope(s => s.CheckPasswordAsync(DemoAccounts.BasicEmail, SeededPassword));
        using var check = _provider.CreateScope();
        Assert.Equal(2, await check.ServiceProvider.GetRequiredService<ApplicationDbContext>().Users.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(["Basic"], basic.Roles);
    }

    [Fact]
    public async Task AuditTrail_NeverHoldsPasswordHashesOrSecurityStamps()
    {
        var (userId, account, _) = await CreateAccountAsync();
        // Changes are audited when someone is signed in, an administrator for instance.
        _currentUser.UserId = SeedIds.SuperAdminUser;
        var code = await InScope(s => s.GeneratePasswordResetCodeAsync(account.Email));
        Assert.True(await InScope(s => s.ResetPasswordAsync(account.Email, code, "NewPassword@456")));
        var user = await FindUserAsync(userId);

        using var scope = _provider.CreateScope();
        var audits = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().AuditTrails
            .Where(a => a.TableName == nameof(ApplicationUser))
            .ToListAsync(TestContext.Current.CancellationToken);

        Assert.NotEmpty(audits);
        Assert.All(audits, audit =>
        {
            var values = audit.OldValues + audit.NewValues;
            Assert.DoesNotContain(user.PasswordHash, values ?? string.Empty);
            Assert.DoesNotContain(user.SecurityStamp, values ?? string.Empty);
            Assert.DoesNotContain("\"PasswordHash\"", values ?? string.Empty);
        });
        // The change itself is still recorded.
        Assert.Contains(audits, audit => audit.AffectedColumns?.Contains("PasswordHash") == true);
    }

    /// <summary>Anonymous by default, like registration; a test can sign someone in.</summary>
    private sealed class TestUser : ICurrentUser
    {
        public bool IsAuthenticated => UserId is not null;
        public string UserId { get; set; }
    }
}
