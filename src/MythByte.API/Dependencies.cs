using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using MythByte.API.Errors;
using MythByte.API.Json;
using MythByte.API.Live;
using MythByte.API.Options;
using MythByte.API.Security;
using MythByte.Application.Accounts;
using MythByte.Application.BugReports;
using MythByte.Application.World;
using MythByte.Application.World.Backups;
using MythByte.Application.World.Live;
using MythByte.Domain.Services;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;
using MythByte.Shared.Validation;
using MythByte.Shared.World.Live;

namespace MythByte.API;

public static class Dependencies
{
    public static IServiceCollection RegisterAPI(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .RegisterOptions(configuration)
            .RegisterControllers()
            .RegisterErrorHandling()
            .RegisterAuthentication()
            .RegisterRateLimiter()
            .RegisterBugReports()
            .RegisterWorld()
            .RegisterForwardedHeaders()
            .RegisterSwagger();

        return services;
    }

    private static IServiceCollection RegisterOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services
            .AddOptions<RateLimitOptions>()
            .Bind(configuration.GetSection(RateLimitOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services
            .AddOptions<LoginLockoutOptions>()
            .Bind(configuration.GetSection(LoginLockoutOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services
            .AddOptions<BugReportOptions>()
            .Bind(configuration.GetSection(BugReportOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services
            .AddOptions<LiveEditingOptions>()
            .Bind(configuration.GetSection(LiveEditingOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services
            .AddOptions<WorldBackupOptions>()
            .Bind(configuration.GetSection(WorldBackupOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    private static IServiceCollection RegisterControllers(this IServiceCollection services)
    {
        services
            .AddControllers()
            .AddJsonOptions(options => ApplyJsonDefaults(options.JsonSerializerOptions))
            .ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var malformed = context.ModelState.Keys.Any(k => k.StartsWith('$'));
                    var message = malformed
                        ? null
                        : context.ModelState.Values
                            .SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                            .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));
                    var texts = context.HttpContext.RequestServices.GetRequiredService<LanguageCatalog>();

                    return new BadRequestObjectResult(ApiResponse<object>.Fail(ApiMessages.InvalidRequest, message ?? texts.InEnglish(ApiMessages.InvalidRequest)));
                };
            });

        services.ConfigureHttpJsonOptions(options => ApplyJsonDefaults(options.SerializerOptions));

        return services;
    }

    private static void ApplyJsonDefaults(JsonSerializerOptions options)
    {
        options.Converters.Add(new JsonStringEnumConverter());
        options.Converters.Add(new UtcDateTimeJsonConverter());
        options.Converters.Add(new TextJsonConverter());
        options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    }

    private static IServiceCollection RegisterErrorHandling(this IServiceCollection services)
    {
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();

        return services;
    }

    private static IServiceCollection RegisterAuthentication(this IServiceCollection services)
    {
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<ILoginLockout, LoginLockout>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccountService, AccountService>();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((options, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = TokenService.SigningKey(jwt),
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role
                };
                options.Events = new JwtBearerEvents
                {
                    OnChallenge = context =>
                    {
                        context.HandleResponse();
                        return context.Response.WriteFailureAsync(StatusCodes.Status401Unauthorized, ApiMessages.NotLoggedIn);
                    },
                    OnForbidden = context => context.Response.WriteFailureAsync(StatusCodes.Status403Forbidden, ApiMessages.Forbidden)
                };
            });

        services.AddAuthorization();

        return services;
    }

    private static IServiceCollection RegisterRateLimiter(this IServiceCollection services)
    {
        services.AddRateLimiter(_ => { });

        services
            .AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitOptions>, IOptions<LoginLockoutOptions>>((options, rateLimitOptions, lockoutOptions) =>
            {
                var limits = rateLimitOptions.Value;
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                    RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = limits.PermitLimit,
                        Window = TimeSpan.FromSeconds(limits.WindowSeconds),
                        QueueLimit = 0
                    }));
                var loginLimits = lockoutOptions.Value;
                options.AddPolicy(RateLimitPolicies.Login, context =>
                    RateLimitPartition.GetFixedWindowLimiter(IpPartitionKey(context), _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = loginLimits.IpPermitLimit,
                        Window = TimeSpan.FromSeconds(loginLimits.IpWindowSeconds),
                        QueueLimit = 0
                    }));
                options.OnRejected = (context, cancellationToken) =>
                    new ValueTask(context.HttpContext.Response.WriteFailureAsync(StatusCodes.Status429TooManyRequests, ApiMessages.TooManyRequests, cancellationToken));
            });

        return services;
    }

    private static string PartitionKey(HttpContext context)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(userId))
            return "user:" + userId;

        return IpPartitionKey(context);
    }

    private static string IpPartitionKey(HttpContext context) =>
        "ip:" + (context.Connection.RemoteIpAddress?.ToString() ?? "unknown");

    private static IServiceCollection RegisterBugReports(this IServiceCollection services)
    {
        services.AddSingleton<IBugReportLimiter, BugReportLimiter>();
        services.AddScoped<IBugReportService, BugReportService>();

        return services;
    }

    private static IServiceCollection RegisterWorld(this IServiceCollection services)
    {
        services.AddScoped<IWorldDocumentService, WorldDocumentService>();
        services.AddScoped<IWorldBackupService, WorldBackupService>();
        services.AddSingleton<ILiveEditors, LiveEditors>();
        services.AddSingleton<ILiveWorld, LiveWorld>();
        services.AddHostedService<LiveSaver>();
        services.AddHostedService<DailyBackups>();
        services
            .AddSignalR(options =>
            {
                options.KeepAliveInterval = LiveHub.KeepAlive;
                options.ClientTimeoutInterval = LiveHub.Timeout;
                options.MaximumReceiveMessageSize = FieldLimits.LiveMessageMaxBytes;
                options.AddFilter<LiveErrorFilter>();
            })
            .AddJsonProtocol(options => options.PayloadSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull);

        return services;
    }

    private static IServiceCollection RegisterForwardedHeaders(this IServiceCollection services)
    {
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        return services;
    }

    private static IServiceCollection RegisterSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "MythByte API", Version = "v1" });
            options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Paste the token from /api/auth/login."
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(JwtBearerDefaults.AuthenticationScheme, document)] = []
            });
        });

        return services;
    }
}
