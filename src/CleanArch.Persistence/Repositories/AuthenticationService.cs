using CleanArch.Application.Contracts.Infrastructure;
using CleanArch.Application.Contracts.Persistence;
using CleanArch.Application.Exceptions;
using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;
using CleanArch.Domain.Enum;
using CleanArch.Domain.Services.Authentication;
using CleanArch.Domain.Services.Mail;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace CleanArch.Persistence.Repositories;

public class AuthenticationService(
    UserManager<ApplicationUser> userManager,
    IOptions<JwtSettings> jwtSettings,
    SignInManager<ApplicationUser> signInManager,
    RoleManager<IdentityRole> roleManager,
    IEmailService emailService,
    IFeatureManager featureManager,
    TimeProvider timeProvider)
    : IAuthenticationService
{
    private readonly RoleManager<IdentityRole> _roleManager = roleManager;
    private readonly JwtSettings _jwtSettings = jwtSettings.Value;

    // One message for an unknown email and a wrong password, so the API does not reveal which
    // emails have an account. Same idea for confirmation and reset requests.
    private const string InvalidCredentials = "Invalid credentials.";
    private const string InvalidEmailConfirmation = "Invalid email confirmation request.";
    private const string InvalidPasswordReset = "Invalid password reset request.";

    public async Task<BaseResponse<AuthenticationResponse>> AuthenticateAsync(AuthenticationRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email)
            ?? throw new UnauthorizedException(InvalidCredentials);

        // lockoutOnFailure: repeated wrong passwords lock the account (Identity defaults: 5 attempts, 5 minutes).
        var result = await signInManager.PasswordSignInAsync(user.UserName, request.Password, false, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            throw new UnauthorizedException(InvalidCredentials);
        }
        if (!user.EmailConfirmed)
        {
            throw new UnauthorizedException("Email address not confirmed.");
        }
        JwtSecurityToken jwtSecurityToken = await GenerateJWToken(user);
        AuthenticationResponse response = new AuthenticationResponse();
        response.Id = user.Id;
        response.JWToken = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken);
        response.Email = user.Email;
        response.UserName = user.UserName;
        var rolesList = await userManager.GetRolesAsync(user).ConfigureAwait(false);
        response.Roles = rolesList.ToList();
        response.IsVerified = user.EmailConfirmed;

        string ipAddress = IpHelper.GetIpAddress();
        var refreshToken = GenerateRefreshToken(ipAddress);
        response.RefreshToken = refreshToken.Token;
        return new BaseResponse<AuthenticationResponse>(response, $"Authenticated {user.UserName}");
    }

    public async Task<BaseResponse<string>> RegisterAsync(RegistrationRequest request, string origin)
    {
        var userWithSameUserName = await userManager.FindByNameAsync(request.UserName);
        if (userWithSameUserName != null)
        {
            throw new ApiException($"Username '{request.UserName}' is already taken.");
        }
        var user = new ApplicationUser
        {
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            UserName = request.UserName
        };
        var userWithSameEmail = await userManager.FindByEmailAsync(request.Email);
        if (userWithSameEmail == null)
        {
            var result = await userManager.CreateAsync(user, request.Password);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(user, Roles.Basic.ToString());
                var verificationUri = await SendVerificationEmail(user, origin);

                if (await featureManager.IsEnabledAsync(nameof(FeatureManagement.EnableEmailService)))
                {
                    var email = new MailRequest() { ToEmail = user.Email, Body = $"Please confirm your account by visiting this URL {verificationUri}", Subject = "Confirm Registration" };
                    await emailService.SendEmailAsync(email);
                }
                return new BaseResponse<string>(user.Id, message: $"User Registered. Please confirm your account by visiting this URL {verificationUri}");
            }
            else
            {
                throw new ApiException($"{result.Errors.ToList()[0].Description}");
            }
        }
        else
        {
            throw new ApiException($"Email {request.Email} is already registered.");
        }
    }

    private async Task<JwtSecurityToken> GenerateJWToken(ApplicationUser user)
    {
        var userClaims = await userManager.GetClaimsAsync(user);
        var roles = await userManager.GetRolesAsync(user);

        var roleClaims = new List<Claim>();

        for (int i = 0; i < roles.Count; i++)
        {
            roleClaims.Add(new Claim("roles", roles[i]));
        }

        string ipAddress = IpHelper.GetIpAddress();

        var claims = new[]
        {
                new Claim(JwtRegisteredClaimNames.Sub, user.UserName),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim("uid", user.Id),
                new Claim("ip", ipAddress)
            }
        .Union(userClaims)
        .Union(roleClaims);

        var symmetricSecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Key));
        var signingCredentials = new SigningCredentials(symmetricSecurityKey, SecurityAlgorithms.HmacSha256);

        var jwtSecurityToken = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: timeProvider.GetUtcNow().UtcDateTime.AddMinutes(_jwtSettings.DurationInMinutes),
            signingCredentials: signingCredentials);
        return jwtSecurityToken;
    }

    private string RandomTokenString()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(40);
        // convert random bytes to hex string
        return Convert.ToHexString(randomBytes);
    }

    private async Task<string> SendVerificationEmail(ApplicationUser user, string origin)
    {
        var code = await userManager.GenerateEmailConfirmationTokenAsync(user);
        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
        var route = "api/account/confirm-email/";
        var _enpointUri = new Uri(string.Concat($"{origin}/", route));
        var verificationUri = QueryHelpers.AddQueryString(_enpointUri.ToString(), "userId", user.Id);
        verificationUri = QueryHelpers.AddQueryString(verificationUri, "code", code);
        //Email Service Call Here
        return verificationUri;
    }

    public async Task<BaseResponse<string>> ConfirmEmailAsync(string userId, string code)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(code))
        {
            throw new BadRequestException(InvalidEmailConfirmation);
        }

        var user = await userManager.FindByIdAsync(userId)
            ?? throw new BadRequestException(InvalidEmailConfirmation);

        string decodedCode;
        try
        {
            decodedCode = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        }
        catch (FormatException)
        {
            throw new BadRequestException(InvalidEmailConfirmation);
        }

        var result = await userManager.ConfirmEmailAsync(user, decodedCode);
        if (!result.Succeeded)
        {
            throw new BadRequestException(InvalidEmailConfirmation);
        }

        return new BaseResponse<string>(user.Id, message: $"Account Confirmed for {user.Email}. You can now use the /api/Account/authenticate endpoint.");
    }

    private RefreshToken GenerateRefreshToken(string ipAddress)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        return new RefreshToken
        {
            Token = RandomTokenString(),
            Expires = now.AddDays(7),
            Created = now,
            CreatedByIp = ipAddress
        };
    }

    public async Task ForgotPassword(ForgotPasswordRequest model, string origin)
    {
        var account = await userManager.FindByEmailAsync(model.Email);

        // always return ok response to prevent email enumeration
        if (account == null) return;

        var code = await userManager.GeneratePasswordResetTokenAsync(account);
        var route = "api/account/reset-password/";
        var _enpointUri = new Uri(string.Concat($"{origin}/", route));
        var emailRequest = new MailRequest()
        {
            Body = $"You reset token is - {code}",
            ToEmail = model.Email,
            Subject = "Reset Password",
        };
        await emailService.SendEmailAsync(emailRequest);
    }

    public async Task<BaseResponse<string>> ResetPassword(ResetPasswordRequest model)
    {
        var account = await userManager.FindByEmailAsync(model.Email)
            ?? throw new BadRequestException(InvalidPasswordReset);

        var result = await userManager.ResetPasswordAsync(account, model.Token, model.Password);
        if (!result.Succeeded)
        {
            throw new BadRequestException(InvalidPasswordReset);
        }

        return new BaseResponse<string>(model.Email, message: "Password reset.");
    }


}