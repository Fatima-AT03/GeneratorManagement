using System.Net;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using GeneratorManagement.API.Data;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Services.Implementations;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var jwtKey = builder.Configuration["Jwt:Key"];

if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
     throw new InvalidOperationException(
          "Jwt:Key is missing or shorter than 32 bytes. " +
          "Development: run `dotnet user-secrets set \"Jwt:Key\" \"<random value>\"`. " +
          "Production: set the Jwt__Key environment variable.");
}

var dataProtectionKey = builder.Configuration["Security:DataProtectionKey"];

if (string.IsNullOrWhiteSpace(dataProtectionKey) || Encoding.UTF8.GetByteCount(dataProtectionKey) < 32)
{
     throw new InvalidOperationException(
          "Security:DataProtectionKey is missing or shorter than 32 bytes. " +
          "Development: run `dotnet user-secrets set \"Security:DataProtectionKey\" \"<random value>\"`. " +
          "Production: set the Security__DataProtectionKey environment variable.");
}

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
     throw new InvalidOperationException(
          "ConnectionStrings:DefaultConnection is missing. " +
          "Development: set it in appsettings.Development.json. " +
          "Production: set the ConnectionStrings__DefaultConnection environment variable.");
}

var allowedOrigins = builder.Configuration
     .GetSection("Cors:AllowedOrigins")
     .Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
     options.AddPolicy("AllowReactApp", policy =>
     {
          policy
              .WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
     });
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
     options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

     // X-Forwarded-For is only honored from a hop listed here. Left unconfigured, ASP.NET Core's
     // loopback-only default applies: the header is ignored, so RemoteIpAddress (used to key the
     // login rate limiter) stays as whatever actually connected. That's the safe failure mode -
     // without this, an untrusted deployment would either silently rate-limit everyone together
     // behind a shared proxy IP, or, if the proxy runs on loopback, let a caller forge the header
     // and dodge the per-IP login throttle. Set ReverseProxy:KnownProxies/KnownNetworks in config
     // to the real reverse proxy/load balancer in front of this API.
     foreach (var proxy in builder.Configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [])
     {
          if (IPAddress.TryParse(proxy, out var address))
          {
               options.KnownProxies.Add(address);
          }
     }

     foreach (var network in builder.Configuration.GetSection("ReverseProxy:KnownNetworks").Get<string[]>() ?? [])
     {
          var parts = network.Split('/');

          if (parts.Length == 2 &&
              IPAddress.TryParse(parts[0], out var prefix) &&
              int.TryParse(parts[1], out var prefixLength))
          {
               options.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(prefix, prefixLength));
          }
     }
});

builder.Services.AddControllers();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ISubscriberAuthService, SubscriberAuthService>();
builder.Services.AddScoped<ISubscriberService, SubscriberService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IBuildingService, BuildingService>();
builder.Services.AddScoped<IGeneratorService, GeneratorService>();
builder.Services.AddScoped<IBillingService, BillingService>();
builder.Services.AddScoped<IMaintenanceService, MaintenanceService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<INotificationService, ManualNotificationService>();
builder.Services.AddSingleton<ActivationCodeProtector>();
builder.Services.AddScoped<ILoginThrottle, LoginThrottle>();
builder.Services.AddScoped<IAuditLogger, AuditLogger>();
builder.Services.AddScoped<IStaffNotifier, StaffNotifier>();
builder.Services.AddHostedService<NotificationSweepService>();
builder.Services.AddHttpContextAccessor();

TokenValidationParameters CreateTokenParameters(string? audience) => new()
{
     ValidateIssuer = true,
     ValidateAudience = true,
     ValidateLifetime = true,
     ValidateIssuerSigningKey = true,
     ValidIssuer = builder.Configuration["Jwt:Issuer"],
     ValidAudience = audience,
     IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey!))
};

builder.Services.AddAuthentication(
    JwtBearerDefaults.AuthenticationScheme
)
.AddJwtBearer(options =>
{
     options.TokenValidationParameters = CreateTokenParameters(builder.Configuration["Jwt:Audience"]);

     options.Events = new JwtBearerEvents
     {
          OnMessageReceived = context =>
          {
               if (!string.IsNullOrEmpty(context.Request.Headers.Authorization) ||
                   !context.Request.Cookies.TryGetValue(SessionCookie.Name, out var cookieToken))
               {
                    return Task.CompletedTask;
               }

               if (context.Request.Headers[SessionCookie.CsrfHeader] == SessionCookie.CsrfHeaderValue)
               {
                    context.Token = cookieToken;
               }

               return Task.CompletedTask;
          },

          OnTokenValidated = async context =>
          {
               var principal = context.Principal!;

               if (principal.FindFirst("tokenType")?.Value == "Subscriber")
               {
                    context.Fail("Subscriber tokens are not accepted on staff endpoints.");
                    return;
               }

               if (!int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
                   !int.TryParse(principal.FindFirstValue("tokenVersion"), out var tokenVersion))
               {
                    context.Fail("Token is missing required claims.");
                    return;
               }

               var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();

               var user = await db.Users
                    .AsNoTracking()
                    .Where(u => u.Id == userId)
                    .Select(u => new
                    {
                         u.IsActive,
                         u.TokenVersion,
                         u.MustChangePassword,
                         RoleName = u.Role!.Name
                    })
                    .FirstOrDefaultAsync();

               if (user == null ||
                   !user.IsActive ||
                   user.TokenVersion != tokenVersion ||
                   user.RoleName != principal.FindFirstValue(ClaimTypes.Role))
               {
                    context.Fail("User is deleted, deactivated, signed out, or their role has changed.");
                    return;
               }

               if (user.MustChangePassword)
               {
                    ((ClaimsIdentity)principal.Identity!).AddClaim(
                         new Claim(AuthPolicies.SetupRequiredClaim, "true"));
               }
          }
     };
})
.AddJwtBearer(AuthSchemes.Subscriber, options =>
{
     options.TokenValidationParameters = CreateTokenParameters(builder.Configuration["Jwt:SubscriberAudience"]);

     options.Events = new JwtBearerEvents
     {
          OnTokenValidated = async context =>
          {
               var principal = context.Principal!;

               if (principal.FindFirst("tokenType")?.Value != "Subscriber" ||
                   !int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId) ||
                   !int.TryParse(principal.FindFirstValue("tokenVersion"), out var tokenVersion))
               {
                    context.Fail("Not a valid subscriber token.");
                    return;
               }

               var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();

               var accountIsValid = await db.SubscriberAccounts.AnyAsync(a =>
                    a.Id == accountId &&
                    a.IsActivated &&
                    a.TokenVersion == tokenVersion);

               if (!accountIsValid)
               {
                    context.Fail("Subscriber account no longer exists, was reset, or signed out.");
               }
          }
     };
});

builder.Services.AddAuthorization(options =>
{
     options.AddPolicy(AuthPolicies.SessionSetup, policy => policy.RequireAuthenticatedUser());
});

builder.Services.AddRateLimiter(options =>
{
     options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

     options.OnRejected = async (context, cancellationToken) =>
     {
          await context.HttpContext.Response.WriteAsJsonAsync(
               new { message = "Too many attempts. Please wait a minute and try again." },
               cancellationToken);
     };

     options.AddPolicy("auth", httpContext =>
          RateLimitPartition.GetFixedWindowLimiter(
               httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
               _ => new FixedWindowRateLimiterOptions
               {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
               }));
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var webRoot = builder.Environment.WebRootPath ?? Path.Combine(builder.Environment.ContentRootPath, "wwwroot");

Directory.CreateDirectory(Path.Combine(webRoot, "avatars"));
Directory.CreateDirectory(Path.Combine(webRoot, "maintenance"));

var app = builder.Build();

app.UseForwardedHeaders();

// Every other error path in this API returns { message }; without this, an unhandled exception
// fell through to Kestrel's bare default response instead, which neither frontend expects.
app.UseExceptionHandler(errorApp =>
{
     errorApp.Run(async context =>
     {
          var feature = context.Features.Get<IExceptionHandlerPathFeature>();

          if (feature?.Error is { } error)
          {
               context.RequestServices.GetRequiredService<ILoggerFactory>()
                    .CreateLogger("UnhandledException")
                    .LogError(error, "Unhandled exception on {Path}", feature.Path);
          }

          context.Response.StatusCode = StatusCodes.Status500InternalServerError;

          await context.Response.WriteAsJsonAsync(
               new { message = "Something went wrong. Please try again." });
     });
});

app.UseStaticFiles();

app.Use(async (context, next) =>
{
     context.Response.Headers["X-Content-Type-Options"] = "nosniff";
     context.Response.Headers["X-Frame-Options"] = "DENY";
     context.Response.Headers["Referrer-Policy"] = "no-referrer";

     await next();
});

app.UseCors("AllowReactApp");

if (app.Environment.IsDevelopment())
{
     app.UseSwagger();
     app.UseSwaggerUI();
}
else
{
     app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRateLimiter();

app.UseAuthentication();

app.Use(async (context, next) =>
{
     if (context.User.HasClaim(AuthPolicies.SetupRequiredClaim, "true"))
     {
          var authorizeData = context.GetEndpoint()?.Metadata.GetOrderedMetadata<IAuthorizeData>();

          if (authorizeData is { Count: > 0 } &&
              !authorizeData.Any(a => a.Policy == AuthPolicies.SessionSetup))
          {
               context.Response.StatusCode = StatusCodes.Status403Forbidden;

               await context.Response.WriteAsJsonAsync(new
               {
                    message = "Change your password before continuing."
               });

               return;
          }
     }

     await next();
});

app.UseAuthorization();

app.MapControllers();

app.Run();
