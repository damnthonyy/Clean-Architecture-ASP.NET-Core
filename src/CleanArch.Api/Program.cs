using CleanArch.Api.Configuration;
using CleanArch.Api.ExceptionHandling;
using CleanArch.Api.Extensions;
using CleanArch.Api.Services;
using CleanArch.Application;
using CleanArch.Application.Contracts.Identity;
using CleanArch.Infrastructure;
using CleanArch.Persistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Logging
builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services));

// Layers
builder.Services.AddApplicationServices(builder.Configuration);
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddPersistenceServices(builder.Configuration);

// What the API itself provides to the inner layers
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IAccountLinks, AccountLinks>();
builder.Services.AddOptions<PublicUrlSettings>()
    .Bind(builder.Configuration.GetSection(PublicUrlSettings.SectionName))
    .Validate(PublicUrlSettings.IsValid, $"{PublicUrlSettings.SectionName}:Api must be an absolute http(s) URL.")
    .ValidateOnStart();

// Security. JwtSigningKey.Ensure must run before AddJwtAuthentication, which reads the key.
var usesTemporaryJwtKey = JwtSigningKey.Ensure(builder.Configuration, builder.Environment);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddApiAuthorization();
builder.Services.AddCorsPolicy(builder.Configuration);

// HTTP
builder.Services.AddControllers();
builder.Services.AddApiVersioningAndDocumentation();
builder.Services.AddApiHealthChecks(builder.Configuration);

// Errors: RFC 9457 problem details (application/problem+json), with a traceId on every error.
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions.TryAdd("traceId", context.HttpContext.TraceIdentifier));
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

if (usesTemporaryJwtKey)
{
    app.Logger.LogWarning(
        "No JwtSettings:Key configured: using a temporary key, tokens will be invalid after a restart. " +
        "Run 'dotnet user-secrets set \"JwtSettings:Key\" \"<at least 32 characters>\"' in src/CleanArch.Api to keep one.");
}

// Development only (ADR 0015): migrations and demo accounts at startup. Elsewhere, the deployment
// pipeline applies the migrations and there is no demo account.
if (app.Environment.IsDevelopment())
{
    await DevelopmentDatabase.PrepareAsync(app.Services, app.Configuration["DemoAccounts:Password"]);
}

// HTTP pipeline
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();
app.UseHttpsRedirection();
app.UseRouting();
app.UseCorsPolicy();
app.UseAuthentication();
app.UseAuthorization();

// The API description is published in Development only (ADR 0015).
if (app.Environment.IsDevelopment())
{
    app.UseApiDocumentation();
}

app.MapApiHealthChecks();
app.MapControllers();

await app.RunAsync();

// Exposed for WebApplicationFactory-based integration tests and MetaController.
public partial class Program;
