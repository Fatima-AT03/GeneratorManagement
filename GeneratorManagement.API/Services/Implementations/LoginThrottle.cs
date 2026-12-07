using GeneratorManagement.API.Data;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Models;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Services.Implementations
{
     public class LoginThrottle : ILoginThrottle
     {
          public const string StaffLogin = "staff-login";
          public const string SubscriberLogin = "subscriber-login";
          public const string Activation = "activation";
          public const string PasswordReset = "password-reset";

          private const string AllIps = "*";

          private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

          private static readonly Dictionary<string, (int perIp, int perAccount)> Limits = new()
          {
               [StaffLogin] = (5, 50),
               [SubscriberLogin] = (5, 50),
               [Activation] = (5, 20),
               [PasswordReset] = (3, 10)
          };

          private readonly AppDbContext _context;
          private readonly IHttpContextAccessor _httpContextAccessor;
          private readonly IAuditLogger _audit;
          private readonly IStaffNotifier _notifier;

          public LoginThrottle(
               AppDbContext context,
               IHttpContextAccessor httpContextAccessor,
               IAuditLogger audit,
               IStaffNotifier notifier)
          {
               _context = context;
               _httpContextAccessor = httpContextAccessor;
               _audit = audit;
               _notifier = notifier;
          }

          private string ClientIp =>
               _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "unknown";

          public Task<bool> IsBlockedAsync(string scope, int accountId)
          {
               var now = DateTime.UtcNow;
               var clientIp = ClientIp;

               return _context.AuthThrottles.AnyAsync(t =>
                    t.Scope == scope &&
                    t.AccountId == accountId &&
                    (t.ClientIp == clientIp || t.ClientIp == AllIps) &&
                    t.LockedUntil > now);
          }

          public async Task RegisterFailureAsync(string scope, int accountId)
          {
               var now = DateTime.UtcNow;
               var staleBefore = now.AddDays(-1);

               await _context.AuthThrottles
                    .Where(t => t.WindowStartedAt < staleBefore && (t.LockedUntil == null || t.LockedUntil < now))
                    .ExecuteDeleteAsync();

               var (perIp, perAccount) = Limits[scope];

               var lockedForIp = false;
               var lockedForAccount = false;
               var saved = false;

               // A concurrent failed attempt for the same scope/account/IP can insert the row
               // first, and the second save then hits the unique index. Retry against the
               // now-existing row instead of silently dropping this attempt's count.
               for (var attempt = 0; attempt < 3 && !saved; attempt++)
               {
                    lockedForIp = await CountFailure(scope, accountId, ClientIp, perIp, now);
                    lockedForAccount = await CountFailure(scope, accountId, AllIps, perAccount, now);

                    try
                    {
                         await _context.SaveChangesAsync();
                         saved = true;
                    }
                    catch (DbUpdateException)
                    {
                         foreach (var entry in _context.ChangeTracker.Entries<AuthThrottle>().ToList())
                         {
                              entry.State = EntityState.Detached;
                         }
                    }
               }

               if (!saved)
               {
                    return;
               }

               if (lockedForIp || lockedForAccount)
               {
                    await _audit.LogAsync(
                         AuditActions.SecurityLockout,
                         succeeded: false,
                         targetType: scope == StaffLogin ? "User" : "SubscriberAccount",
                         targetId: accountId,
                         details: $"{scope} locked for {(lockedForAccount ? "all IPs" : "this IP")} for {Window.TotalMinutes:0} minutes");

                    var isStaff = scope is StaffLogin or PasswordReset;

                    var account = isStaff
                         ? await _context.Users.Where(u => u.Id == accountId).Select(u => u.Email).FirstOrDefaultAsync()
                         : await _context.SubscriberAccounts.Where(a => a.Id == accountId).Select(a => a.Phone).FirstOrDefaultAsync();

                    await _notifier.NotifyAdminsAsync(
                         NotificationTypes.AccountLockout,
                         NotificationSeverities.Critical,
                         new
                         {
                              scope,
                              account,
                              allIps = lockedForAccount,
                              clientIp = ClientIp,
                              minutes = (int)Window.TotalMinutes,
                              until = now.Add(Window)
                         },
                         targetType: isStaff ? "User" : "SubscriberAccount",
                         targetId: accountId);
               }
          }

          public Task ResetAsync(string scope, int accountId)
          {
               var clientIp = ClientIp;

               return _context.AuthThrottles
                    .Where(t => t.Scope == scope && t.AccountId == accountId && t.ClientIp == clientIp)
                    .ExecuteDeleteAsync();
          }

          public Task ClearAsync(string scope, int accountId)
          {
               return _context.AuthThrottles
                    .Where(t => t.Scope == scope && t.AccountId == accountId)
                    .ExecuteDeleteAsync();
          }

          private async Task<bool> CountFailure(string scope, int accountId, string clientIp, int limit, DateTime now)
          {
               var entry = await _context.AuthThrottles.FirstOrDefaultAsync(t =>
                    t.Scope == scope && t.AccountId == accountId && t.ClientIp == clientIp);

               if (entry == null)
               {
                    entry = new AuthThrottle
                    {
                         Scope = scope,
                         AccountId = accountId,
                         ClientIp = clientIp,
                         WindowStartedAt = now
                    };

                    _context.AuthThrottles.Add(entry);
               }
               else if (entry.WindowStartedAt.Add(Window) < now)
               {
                    entry.FailedAttempts = 0;
                    entry.WindowStartedAt = now;
               }

               entry.FailedAttempts++;

               if (entry.FailedAttempts < limit)
               {
                    return false;
               }

               entry.LockedUntil = now.Add(Window);
               entry.FailedAttempts = 0;
               entry.WindowStartedAt = now;

               return true;
          }
     }
}
