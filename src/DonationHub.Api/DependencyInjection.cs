using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Asp.Versioning;
using DonationHub.Api.Authorization;
using DonationHub.Api.Infrastructure;
using DonationHub.Api.Transformers;
using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Options;
using DonationHub.Application.Resources;
using DonationHub.Domain.Common.Errors;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.IdentityModel.Tokens;

namespace DonationHub.Api;

/// <summary>
/// Registers presentation-layer services (options validation, CORS, rate limiting, JWT auth,
/// localization, API versioning, OpenAPI, controllers, and RFC 9457 ProblemDetails).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApiServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);

        services
            .AddApiOptions()
            .AddApiLocalization()
            .AddApiCors(configuration)
            .AddApiRateLimiting(configuration)
            .AddApiAuthentication(configuration)
            .AddApiControllersAndErrors()
            .AddApiDocumentation();

        return services;
    }

    private static IServiceCollection AddApiOptions(this IServiceCollection services)
    {
        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<SeedAdminOptions>()
            .BindConfiguration(SeedAdminOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<DonationOptions>()
            .BindConfiguration(DonationOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<CorsOptions>()
            .BindConfiguration(CorsOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                o => o.AllowedOrigins.All(origin =>
                    Uri.TryCreate(origin, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)),
                "All Cors:AllowedOrigins entries must be valid absolute HTTP/HTTPS URLs.")
            .ValidateOnStart();

        services.AddOptions<RateLimitOptions>()
            .BindConfiguration(RateLimitOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    private static IServiceCollection AddApiLocalization(this IServiceCollection services)
    {
        services.AddLocalization();
        services.Configure<RequestLocalizationOptions>(options =>
        {
            var supportedCultures = new[] { new CultureInfo("en"), new CultureInfo("ar") };
            options.DefaultRequestCulture = new RequestCulture("en");
            options.SupportedCultures = supportedCultures;
            options.SupportedUICultures = supportedCultures;
            options.RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()];
        });

        return services;
    }

    private static IServiceCollection AddApiCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var allowedCorsOrigins = configuration
            .GetSection(CorsOptions.SectionName)
            .Get<CorsOptions>()?.AllowedOrigins ?? [];

        services.AddCors(options =>
        {
            options.AddPolicy(CorsOptions.PolicyName, policy =>
            {
                policy.WithOrigins(allowedCorsOrigins)
                      .WithMethods("GET", "POST", "PUT", "DELETE", "OPTIONS")
                      .WithHeaders("Authorization", "Content-Type", "Accept-Language", "Idempotency-Key");
            });
        });

        return services;
    }

    private static IServiceCollection AddApiRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var settings = configuration
            .GetSection(RateLimitOptions.SectionName)
            .Get<RateLimitOptions>() ?? new RateLimitOptions();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.OnRejected = async (context, cancellationToken) =>
            {
                var retryAfterSeconds = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
                    ? Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))
                    : settings.WindowSeconds;

                context.HttpContext.Response.Headers.RetryAfter = retryAfterSeconds.ToString();
                await ApiProblemDetails.WriteAsync(context.HttpContext, CommonErrors.RateLimited, cancellationToken);
            };

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    ResolveClientIp(httpContext),
                    _ => CreateFixedWindow(settings.GlobalPermitLimit, settings.WindowSeconds)));

            options.AddPolicy(RateLimitOptions.AuthPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    ResolveClientIp(httpContext),
                    _ => CreateFixedWindow(settings.AuthPermitLimit, settings.WindowSeconds)));

            options.AddPolicy(RateLimitOptions.DonationsPolicy, httpContext =>
            {
                var partitionKey = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
                                   ?? ResolveClientIp(httpContext);

                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey,
                    _ => CreateFixedWindow(settings.DonationsPermitLimit, settings.WindowSeconds));
            });
        });

        return services;

        static string ResolveClientIp(HttpContext context) =>
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        static FixedWindowRateLimiterOptions CreateFixedWindow(int permitLimit, int windowSeconds) => new()
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromSeconds(windowSeconds),
            QueueLimit = 0
        };
    }

    private static IServiceCollection AddApiAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtSection = configuration.GetSection(JwtOptions.SectionName);
        var secretKey = jwtSection[nameof(JwtOptions.SecretKey)]
            ?? throw new InvalidOperationException("JwtOptions:SecretKey is not configured.");
        var issuer = jwtSection[nameof(JwtOptions.Issuer)];
        var audience = jwtSection[nameof(JwtOptions.Audience)];

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = false;
            options.SaveToken = true;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };

            options.Events = new JwtBearerEvents
            {
                OnChallenge = async context =>
                {
                    context.HandleResponse();

                    if (!context.Response.HasStarted)
                    {
                        context.Response.Headers.Append("WWW-Authenticate", "Bearer");
                        await ApiProblemDetails.WriteAsync(context.HttpContext, CommonErrors.Unauthorized);
                    }
                },
                OnForbidden = context =>
                    ApiProblemDetails.WriteAsync(context.HttpContext, CommonErrors.Forbidden)
            };
        });

        services.AddHttpContextAccessor();
        services.AddAuthorization();
        services.AddScoped<IAuthorizationHandler, CampaignOwnershipHandler>();
        services.AddScoped<ICampaignAuthorizationService, CampaignAuthorizationService>();
        return services;
    }

    private static IServiceCollection AddApiControllersAndErrors(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddControllers()
            .ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var errors = context.ModelState
                        .Where(entry => entry.Value?.Errors.Count > 0)
                        .ToDictionary(
                            entry => entry.Key,
                            entry => entry.Value!.Errors
                                .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                                    ? "The supplied value is invalid."
                                    : error.ErrorMessage)
                                .Distinct()
                                .ToArray());

                    var localizer = context.HttpContext.RequestServices.GetService<IStringLocalizer<SharedMessages>>();
                    var problemDetails = ApiProblemDetails.Build(
                        ValidationErrors.Failed,
                        errors,
                        ApiProblemDetails.ResolveTraceId(context.HttpContext),
                        localizer);

                    return new ObjectResult(problemDetails)
                    {
                        StatusCode = problemDetails.Status,
                        ContentTypes = { ApiProblemDetails.ContentType }
                    };
                };
            });

        return services;
    }

    private static IServiceCollection AddApiDocumentation(this IServiceCollection services)
    {
        services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ReportApiVersions = true;
            options.ApiVersionReader = new UrlSegmentApiVersionReader();
        })
        .AddMvc()
        .AddApiExplorer(options =>
        {
            options.GroupNameFormat = "'v'VVV";
            options.SubstituteApiVersionInUrl = true;
        });

        services.AddOpenApi("v1", options =>
        {
            options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
        });

        return services;
    }
}
