using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Scalar.AspNetCore;
using VitaLink.Platform.API.Alerting.Application.Internal.QueryServices;
using VitaLink.Platform.API.Alerting.Application.Internal.CommandServices;
using VitaLink.Platform.API.Alerting.Application.Internal.OutboundServices.ACL;
using VitaLink.Platform.API.Alerting.Application.CommandServices;
using VitaLink.Platform.API.Alerting.Application.ACL;
using VitaLink.Platform.API.Alerting.Interfaces.ACL;
using VitaLink.Platform.API.PreventiveMonitoring.Application.Internal.OutboundServices.ACL;
using VitaLink.Platform.API.Alerting.Application.QueryServices;
using VitaLink.Platform.API.Alerting.Domain.Repositories;
using VitaLink.Platform.API.Alerting.Infrastructure.Persistence.EntityFrameworkCore.Repositories;
using VitaLink.Platform.API.IAM.Application.CommandServices;
using VitaLink.Platform.API.IAM.Application.Internal.CommandServices;
using VitaLink.Platform.API.IAM.Application.Internal.OutboundServices;
using VitaLink.Platform.API.IAM.Application.Internal.OutboundServices.ACL;
using VitaLink.Platform.API.IAM.Domain.Repositories;
using VitaLink.Platform.API.IAM.Domain.Services;
using VitaLink.Platform.API.IAM.Infrastructure.Hashing.BCrypt;
using VitaLink.Platform.API.IAM.Infrastructure.Persistence.EntityFrameworkCore.Repositories;
using VitaLink.Platform.API.IAM.Infrastructure.Tokens.JWT;
using VitaLink.Platform.API.IAM.Infrastructure.Seeding;
using VitaLink.Platform.API.IAM.Application.QueryServices;
using VitaLink.Platform.API.IAM.Application.Internal.QueryServices;
using VitaLink.Platform.API.IAM.Infrastructure.Pipeline.Middleware.Extensions;
using VitaLink.Platform.API.IAM.Resources;
using VitaLink.Platform.API.Notification.Domain.Repositories;
using VitaLink.Platform.API.Notification.Infrastructure.Persistence.EntityFrameworkCore.Repositories;
using VitaLink.Platform.API.Shared.Resources;
using VitaLink.Platform.API.Shared.Domain.Repositories;
using VitaLink.Platform.API.Shared.Infrastructure.Persistence.EntityFrameworkCore.Configuration;
using VitaLink.Platform.API.Shared.Infrastructure.Persistence.EntityFrameworkCore.Repositories;
using VitaLink.Platform.API.Shared.Infrastructure.Interfaces.AspNetCore.Configuration;
using VitaLink.Platform.API.Shared.Interfaces.REST.ProblemDetails;
using VitaLink.Platform.API.Shared.Infrastructure.Pipeline.Middleware;
using VitaLink.Platform.API.Notification.Application.Internal.OutboundServices;
using VitaLink.Platform.API.Notification.Infrastructure.Email;
// ElderCare
using VitaLink.Platform.API.ElderCare.Domain.Repositories;
using VitaLink.Platform.API.ElderCare.Infrastructure.Persistence.EntityFrameworkCore.Repositories;
using VitaLink.Platform.API.ElderCare.Application.ACL;
using VitaLink.Platform.API.ElderCare.Application.CommandServices;
using VitaLink.Platform.API.ElderCare.Application.Internal.CommandServices;
using VitaLink.Platform.API.ElderCare.Interfaces.ACL;
using VitaLink.Platform.API.ElderCare.Application.Internal.QueryServices;
using VitaLink.Platform.API.ElderCare.Application.QueryServices;
using VitaLink.Platform.API.ElderCare.Domain.Services;
using VitaLink.Platform.API.ElderCare.Infrastructure.Licensing;
using VitaLink.Platform.API.ElderCare.Infrastructure.Seeding;

// Notification
using VitaLink.Platform.API.Notification.Application.Internal.CommandServices;
using VitaLink.Platform.API.Notification.Application.CommandServices;
using VitaLink.Platform.API.Notification.Application.QueryServices;
using VitaLink.Platform.API.Notification.Application.Internal.QueryServices;
using VitaLink.Platform.API.Notification.Application.Internal.EventHandlers;

// PreventiveMonitoring
using VitaLink.Platform.API.PreventiveMonitoring.Domain.Repositories;
using VitaLink.Platform.API.PreventiveMonitoring.Infrastructure.Persistence.EntityFrameworkCore.Repositories;
using VitaLink.Platform.API.PreventiveMonitoring.Domain.Services;
using VitaLink.Platform.API.PreventiveMonitoring.Application.Internal.CommandServices;
using VitaLink.Platform.API.PreventiveMonitoring.Application.CommandServices;
using VitaLink.Platform.API.PreventiveMonitoring.Application.Internal.QueryServices;
using VitaLink.Platform.API.PreventiveMonitoring.Application.QueryServices;
using VitaLink.Platform.API.PreventiveMonitoring.Application.ACL;
using VitaLink.Platform.API.PreventiveMonitoring.Interfaces.ACL;
using VitaLink.Platform.API.Shared.Infrastructure.Interfaces.AspNetCore.OpenApi;



var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// En el bloque de Preventive Monitoring Services:
builder.Services.AddScoped<IRecordTypeRepository, RecordTypeRepository>();
builder.Services.AddScoped<IHealthRecordCommandService, HealthRecordCommandService>();
builder.Services.AddScoped<IHealthRecordQueryService, HealthRecordQueryService>();
// VTL-108: a saved health record is evaluated by Alerting through its facade
builder.Services.AddScoped<ExternalAlertingService>();
builder.Services.AddScoped<IAlertingContextFacade, AlertingContextFacade>();

builder.Services.AddControllers(options =>
{
    options.Conventions.Add(new KebabCaseRouteNamingConvention());
    options.UseGeneralRoutePrefix("api/v1");
})
    // Data annotation messages (e.g. [Required(ErrorMessage = "Key")]) are looked up in the messages of the bounded context that owns the annotated type
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (modelType, factory) =>
            MessageResourceSelector.Create(modelType, factory));

// Error handling: unexpected exceptions are returned as RFC 7807 ProblemDetails
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = ProblemDetailsConfiguration.Customize);

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Localization: messages come from the Resources folder of each bounded context (*Messages.resx) and Shared/Resources (CommonMessages.resx)
builder.Services.AddLocalization();

// CORS: allowed origins are defined per environment in appsettings.{Environment}.json
const string allowedOriginsPolicy = "AllowedOriginsPolicy";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy(allowedOriginsPolicy, policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

// Database: PostgreSQL connection string from user-secrets (Development) or environment variables
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not set. Configure it with dotnet user-secrets (see README).");

builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
{
    options.UseNpgsql(connectionString)
        .UseLoggerFactory(serviceProvider.GetRequiredService<ILoggerFactory>())
        .EnableDetailedErrors();

    if (builder.Environment.IsDevelopment())
        options.EnableSensitiveDataLogging();
});

// Shared Bounded Context Injection Configuration
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    options.AddSchemaTransformer<ExamplesSchemaTransformer>();
});

// IAM Bounded Context
builder.Services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ExternalElderCareService>();
builder.Services.AddScoped<IUserCommandService, UserCommandService>();
builder.Services.AddScoped<IFamilyCaregiverLinkRepository, FamilyCaregiverLinkRepository>();
builder.Services.AddScoped<IElderCarePatientFacade, ElderCarePatientFacade>();
builder.Services.AddScoped<IMonitoringRegistrationFacade, MonitoringRegistrationFacade>();
builder.Services.AddScoped<ExternalCaregiverRegistrationService>();
builder.Services.AddScoped<ICaregiverRegistrationCommandService, CaregiverRegistrationCommandService>();
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .Validate(o => o.IsValid, "IAM:Jwt:SigningKey is required and must have at least 32 characters.")
    .ValidateOnStart();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();
builder.Services.AddScoped<IUserQueryService, UserQueryService>();
builder.Services.AddScoped<ISessionCommandService, SessionCommandService>();

// TS-04 CA-04: at most 5 sign-in attempts per minute from the same client IP
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        HttpMethods.IsPost(context.Request.Method)
        && context.Request.Path.StartsWithSegments("/api/v1/authentication/sign-in")
            ? RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                })
            : RateLimitPartition.GetNoLimiter("not-limited"));
    options.OnRejected = (rejected, _) =>
    {
        var localizer = rejected.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<IamMessages>>();
        return new ValueTask(Results.Problem(
                statusCode: StatusCodes.Status429TooManyRequests,
                title: localizer["IamTooManyAttempts"].Value)
            .ExecuteAsync(rejected.HttpContext));
    };
});
builder.Services.Configure<DemoUserOptions>(builder.Configuration.GetSection(DemoUserOptions.SectionName));
builder.Services.AddScoped<DemoUserSeeder>();

// Notification Bounded Context
builder.Services.Configure<EmailSenderOptions>(
    builder.Configuration.GetSection(EmailSenderOptions.SectionName));

builder.Services.AddHttpClient(ResendEmailSenderService.HttpClientName, client =>
    client.BaseAddress = new Uri("https://api.resend.com/"));

var emailOptions = builder.Configuration.GetSection(EmailSenderOptions.SectionName).Get<EmailSenderOptions>()
                   ?? new EmailSenderOptions();

if (emailOptions.UsesSmtp)
    builder.Services.AddScoped<IEmailSenderService, SmtpEmailSenderService>();
else if (emailOptions.HasApiKey)
    builder.Services.AddScoped<IEmailSenderService, ResendEmailSenderService>();
else
    builder.Services.AddScoped<IEmailSenderService, LoggingEmailSenderService>();

builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationCommandService, NotificationCommandService>();
builder.Services.AddScoped<INotificationQueryService, NotificationQueryService>();
builder.Services.Configure<AlertRecipientOptions>(
    builder.Configuration.GetSection(AlertRecipientOptions.SectionName));
builder.Services.AddScoped<AlertRaisedEmailNotifier>();

// Alerting Bounded Context
builder.Services.AddScoped<IAlertRepository, AlertRepository>();
builder.Services.AddScoped<IAlertQueryService, AlertQueryService>();
builder.Services.AddScoped<IAlertStatusCommandService, AlertStatusCommandService>();
builder.Services.AddScoped<AlertCommandService>();
// T-15: sends the email notification of every new alert (see NotifyingAlertCommandService)
builder.Services.AddScoped<IAlertCommandService, NotifyingAlertCommandService>();
builder.Services.AddScoped<IAlertObservationRepository, AlertObservationRepository>();
builder.Services.AddScoped<IAlertObservationCommandService, AlertObservationCommandService>();
builder.Services.AddScoped<IAlertObservationQueryService, AlertObservationQueryService>();
builder.Services.AddScoped<ExternalMonitoringService>();

// Preventive Monitoring Bounded Context
builder.Services.AddScoped<IHealthRecordRepository, HealthRecordRepository>();
builder.Services.AddScoped<IMonitoringRuleRepository, MonitoringRuleRepository>();
builder.Services.AddScoped<RiskEvaluationService>();
builder.Services.AddScoped<IMonitoringRuleCommandService, MonitoringRuleCommandService>();
builder.Services.AddScoped<IMonitoringRuleQueryService, MonitoringRuleQueryService>();
builder.Services.AddScoped<IMonitoringContextFacade, MonitoringContextFacade>();

// Elder Care Bounded Context
builder.Services.AddScoped<ICareProviderRepository, CareProviderRepository>();
builder.Services.AddScoped<IOlderAdultRepository, OlderAdultRepository>();
builder.Services.AddScoped<IOlderAdultCommandService, OlderAdultCommandService>();
builder.Services.AddScoped<IElderCareContextFacade, ElderCareContextFacade>();
builder.Services.AddScoped<IClinicRepository, ClinicRepository>();
builder.Services.AddScoped<IRegisteredLicenseRepository, RegisteredLicenseRepository>();
builder.Services.AddScoped<ILicenseValidationService, SimulatedLicenseValidationService>();
builder.Services.AddScoped<IClinicQueryService, ClinicQueryService>();
builder.Services.AddScoped<ICareProviderQueryService, CareProviderQueryService>();
builder.Services.AddScoped<ILicenseQueryService, LicenseQueryService>();
builder.Services.AddScoped<IOlderAdultQueryService, OlderAdultQueryService>();
builder.Services.AddScoped<ElderCareSeeder>();

var app = builder.Build();

// Apply pending migrations and create the demo users (when enabled) on startup
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.Migrate();

    await scope.ServiceProvider.GetRequiredService<ElderCareSeeder>().SeedAsync();

    await scope.ServiceProvider.GetRequiredService<DemoUserSeeder>().SeedAsync();
}

// Configure the HTTP request pipeline.

// Localization runs first so error responses also use the request culture (Accept-Language).
// en-US is the default; es-419 covers Latin American Spanish and es any other Spanish variant.
string[] supportedCultures = ["en-US", "es-419", "es"];

var localizationOptions = new RequestLocalizationOptions()
    .SetDefaultCulture(supportedCultures[0])
    .AddSupportedCultures(supportedCultures)
    .AddSupportedUICultures(supportedCultures);

localizationOptions.ApplyCurrentCultureToResponseHeaders = true;
app.UseRequestLocalization(localizationOptions);

app.UseExceptionHandler();

// OpenAPI / Scalar are available in every environment (also Azure) to verify the contracts
app.MapOpenApi();
app.MapScalarApiReference();

app.UseHttpsRedirection();

app.UseCors(allowedOriginsPolicy);

app.UseRateLimiter();

// IAM: sets the signed-in user from the Bearer token; [Authorize] on the controllers decides the access
app.UseRequestAuthorization();

app.UseAuthorization();

app.MapControllers();

app.Run();
