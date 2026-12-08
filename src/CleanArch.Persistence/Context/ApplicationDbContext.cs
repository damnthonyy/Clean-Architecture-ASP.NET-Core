using CleanArch.Application.Contracts.Identity;
using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;
using CleanArch.Persistence.Context.Seeds.Application;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Persistence.Context;

public sealed class ApplicationDbContext : AuditableContext
{
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
       : base(options)
    {
        ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public DbSet<Event> Events { get; set; }
    public DbSet<Category> Categories { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity model, custom Identity table names and Identity seed data (IdentityContext).
        base.OnModelCreating(builder);

        foreach (var property in builder.Model.GetEntityTypes()
       .SelectMany(t => t.GetProperties())
       .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
        {
            property.SetColumnType("decimal(18,2)");
        }

        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        builder.ApplicationSeed();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = new CancellationToken())
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedBy = _currentUser.UserId;
                    entry.Entity.CreatedDate = now;
                    break;
                case EntityState.Modified:
                    entry.Entity.LastModifiedBy = _currentUser.UserId;
                    entry.Entity.LastModifiedDate = now;
                    break;
            }
        }
        if (_currentUser.UserId == null)
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        else
        {
            return await SaveChangesWithAuditAsync(_currentUser.UserId, now, cancellationToken);
        }
    }
}