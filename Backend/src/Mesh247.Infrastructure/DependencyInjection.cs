using System.Text;
using Mesh247.Application.Common.Options;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Repositories;
using Mesh247.Application.Interfaces.Services;
using Mesh247.Domain.Entities;
using Mesh247.Infrastructure.Identity;
using Mesh247.Infrastructure.Persistence.Data;
using Mesh247.Infrastructure.Persistence.Repositories;
using Mesh247.Infrastructure.Services.Email;
using Mesh247.Infrastructure.Services.Ml;
using Mesh247.Infrastructure.Services.RiskClassification;
using Mesh247.Infrastructure.Services.Time;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Mesh247.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured.");
        }

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure();
                sqlOptions.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
            }));

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IPasswordResetOtpRepository, PasswordResetOtpRepository>();
        services.AddScoped<IWorkProfileRepository, WorkProfileRepository>();
        services.AddScoped<ICheckInRepository, CheckInRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager<SignInManager<ApplicationUser>>()
            .AddDefaultTokenProviders();

        services.AddOptions<JwtSettings>()
            .Bind(configuration.GetSection(JwtSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultForbidScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>((jwtBearerOptions, jwtOptions) =>
            {
                var jwtSettings = jwtOptions.Value;

                jwtBearerOptions.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidAudience = jwtSettings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));

        services.AddOptions<MlServiceOptions>()
            .Bind(configuration.GetSection(MlServiceOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => string.IsNullOrWhiteSpace(options.BaseUrl) ||
                           Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _),
                "MlService:BaseUrl must be a valid absolute URI when specified.")
            .ValidateOnStart();

        services.AddHttpClient<IMlPredictionService, FastApiMlPredictionService>((serviceProvider, client) =>
        {
            var mlOptions = serviceProvider.GetRequiredService<IOptions<MlServiceOptions>>().Value;

            if (!string.IsNullOrWhiteSpace(mlOptions.BaseUrl) &&
                Uri.TryCreate(mlOptions.BaseUrl.TrimEnd('/') + "/", UriKind.Absolute, out var baseUri))
            {
                client.BaseAddress = baseUri;
            }

            client.Timeout = TimeSpan.FromSeconds(mlOptions.TimeoutSeconds);
        });

        services.AddOptions<RiskClassificationOptions>()
            .Bind(configuration.GetSection(RiskClassificationOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => options.IsValid(),
                "RiskClassification thresholds are invalid. Ensure LowMaximum >= 0, ModerateMaximum <= 1, and LowMaximum < ModerateMaximum.")
            .ValidateOnStart();

        services.AddOptions<CheckInRetryOptions>()
            .Bind(configuration.GetSection(CheckInRetryOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => options.IsValid(),
                "CheckInRetry:MaxAttempts must be at least 1.")
            .ValidateOnStart();

        services.AddOptions<PasswordResetOtpOptions>()
            .Bind(configuration.GetSection(PasswordResetOtpOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ApplicationTimeOptions>()
            .Bind(configuration.GetSection(ApplicationTimeOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => AppClock.TryResolveTimeZone(options.TimeZoneId, out _),
                "ApplicationTime:TimeZoneId must be a valid system timezone identifier.")
            .ValidateOnStart();

        services.AddSingleton<IRiskClassifier, RiskClassifier>();
        services.AddSingleton<IOtpService, OtpService>();
        services.AddSingleton<IAppClock, AppClock>();

        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IIdentityAuthService, IdentityAuthService>();
        services.AddScoped<IEmailService, SmtpEmailService>();

        return services;
    }
}
