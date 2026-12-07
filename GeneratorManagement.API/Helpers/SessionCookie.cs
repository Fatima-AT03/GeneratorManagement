namespace GeneratorManagement.API.Helpers
{
     public static class SessionCookie
     {
          public const string Name = "genpro_session";

          public const string CsrfHeader = "X-Requested-With";

          public const string CsrfHeaderValue = "GenPro";

          /// <summary>
          /// Native clients send this header set to <see cref="BearerAuthMode"/> to get the token
          /// in the response body instead of a cookie, then call the API with Authorization: Bearer.
          /// </summary>
          public const string AuthModeHeader = "X-Auth-Mode";

          public const string BearerAuthMode = "bearer";

          /// <summary>
          /// A remembered session gets a cookie that outlives the browser; a normal one is a
          /// session cookie (no MaxAge), so closing the browser drops it.
          /// </summary>
          public static CookieOptions Options(IWebHostEnvironment environment, TimeSpan lifetime, bool persistent = true) => new()
          {
               HttpOnly = true,
               Secure = !environment.IsDevelopment(),
               SameSite = SameSiteMode.Strict,
               Path = "/api",
               MaxAge = persistent ? lifetime : null
          };
     }

     /// <summary>How long a staff sign-in lasts, with and without "Remember me".</summary>
     public static class SessionLifetime
     {
          public const string RememberClaim = "rememberMe";

          private const int DefaultRememberMeDays = 30;

          public static TimeSpan For(IConfiguration configuration, bool rememberMe)
          {
               if (rememberMe)
               {
                    return TimeSpan.FromDays(
                         configuration.GetValue<int?>("Jwt:RememberMeDays") ?? DefaultRememberMeDays);
               }

               return TimeSpan.FromMinutes(configuration.GetValue<int>("Jwt:DurationInMinutes"));
          }
     }
}
