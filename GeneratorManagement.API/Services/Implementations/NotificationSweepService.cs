using GeneratorManagement.API.Data;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Services.Implementations
{
     /// <summary>
     /// Raises the notifications nothing happens to trigger - an invoice passing its due date,
     /// maintenance coming due, a temporary password left unchanged - and purges old read ones.
     /// Each alert carries a dedupe key, so hourly runs (and several instances) raise it once.
     /// </summary>
     public class NotificationSweepService : BackgroundService
     {
          private const int KeyLookupChunk = 500;

          private readonly IServiceScopeFactory _scopeFactory;
          private readonly ILogger<NotificationSweepService> _logger;

          public NotificationSweepService(IServiceScopeFactory scopeFactory, ILogger<NotificationSweepService> logger)
          {
               _scopeFactory = scopeFactory;
               _logger = logger;
          }

          protected override async Task ExecuteAsync(CancellationToken stoppingToken)
          {
               // Let startup (and any pending migration) finish before the first run.
               try
               {
                    await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
               }
               catch (OperationCanceledException)
               {
                    return;
               }

               using var timer = new PeriodicTimer(NotificationThresholds.SweepInterval);

               do
               {
                    try
                    {
                         await RunOnceAsync(stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                         return;
                    }
                    catch (Exception ex)
                    {
                         _logger.LogError(ex, "Notification sweep failed");
                    }
               }
               while (await WaitAsync(timer, stoppingToken));
          }

          private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken stoppingToken)
          {
               try
               {
                    return await timer.WaitForNextTickAsync(stoppingToken);
               }
               catch (OperationCanceledException)
               {
                    return false;
               }
          }

          private async Task RunOnceAsync(CancellationToken ct)
          {
               using var scope = _scopeFactory.CreateScope();

               var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
               var notifier = scope.ServiceProvider.GetRequiredService<IStaffNotifier>();
               var maintenance = scope.ServiceProvider.GetRequiredService<IMaintenanceService>();

               await SweepOverdueInvoices(db, notifier, ct);
               await SweepMaintenance(db, notifier, maintenance, ct);
               await SweepPendingPasswordChanges(db, notifier, ct);
               await PurgeOld(db, ct);
          }

          private static async Task SweepOverdueInvoices(AppDbContext db, IStaffNotifier notifier, CancellationToken ct)
          {
               var today = DateTime.UtcNow.Date;

               var overdue = await db.Invoices
                    .AsNoTracking()
                    .Where(i =>
                         (i.Status == InvoiceStatuses.Unpaid || i.Status == InvoiceStatuses.PartiallyPaid) &&
                         i.DueDate != null &&
                         i.DueDate < today)
                    .Select(i => new
                    {
                         i.Id,
                         i.Subscriber!.OwnerId,
                         i.SubscriberId,
                         SubscriberName = i.Subscriber.FullName,
                         i.PeriodStart,
                         i.Amount,
                         i.Status,
                         DueDate = i.DueDate!.Value,
                         Paid = i.Payments.Sum(p => (decimal?)p.Amount) ?? 0
                    })
                    .ToListAsync(ct);

               // The due date is part of the key: pushing it out and missing it again is a new alert.
               var withKeys = overdue
                    .Select(i => (Invoice: i, Key: $"invoice-overdue:{i.Id}:{i.DueDate:yyyyMMdd}"))
                    .ToList();

               var existing = await ExistingKeys(db, withKeys.Select(x => x.Key), ct);

               foreach (var (invoice, key) in withKeys.Where(x => !existing.Contains(x.Key)))
               {
                    await notifier.NotifyUserAsync(
                         invoice.OwnerId,
                         NotificationTypes.InvoiceOverdue,
                         NotificationSeverities.Warning,
                         new
                         {
                              invoiceId = invoice.Id,
                              subscriberId = invoice.SubscriberId,
                              subscriberName = invoice.SubscriberName,
                              period = invoice.PeriodStart.ToString("yyyy-MM"),
                              dueDate = invoice.DueDate.ToString("yyyy-MM-dd"),
                              daysOverdue = (int)(today - invoice.DueDate.Date).TotalDays,
                              amount = invoice.Amount,
                              amountPaid = invoice.Paid,
                              remaining = invoice.Amount - invoice.Paid,
                              partiallyPaid = invoice.Status == InvoiceStatuses.PartiallyPaid
                         },
                         targetType: "Invoice",
                         targetId: invoice.Id,
                         dedupeKey: key);
               }
          }

          private static async Task SweepMaintenance(
               AppDbContext db,
               IStaffNotifier notifier,
               IMaintenanceService maintenance,
               CancellationToken ct)
          {
               var generators = await db.Generators
                    .AsNoTracking()
                    .Where(g => g.IsActive)
                    .Select(g => new { g.Id, g.OwnerId })
                    .ToDictionaryAsync(g => g.Id, g => g.OwnerId, ct);

               // Admin scope returns every schedule with its Ok / DueSoon / Overdue verdict applied.
               var schedules = (await maintenance.GetSchedules(null, 0, isAdmin: true))
                    .Where(s =>
                         s.IsActive &&
                         s.DueState != MaintenanceDueStates.Ok &&
                         generators.ContainsKey(s.GeneratorId))
                    .Select(s => (
                         Schedule: s,
                         Key: $"maintenance-{s.DueState}:{s.Id}:{s.NextDueDate:yyyyMMdd}:{s.NextDueHours:0.#}"))
                    .ToList();

               var existing = await ExistingKeys(db, schedules.Select(x => x.Key), ct);

               foreach (var (schedule, key) in schedules.Where(x => !existing.Contains(x.Key)))
               {
                    var overdue = schedule.DueState == MaintenanceDueStates.Overdue;

                    await notifier.NotifyUserAsync(
                         generators[schedule.GeneratorId],
                         overdue ? NotificationTypes.MaintenanceOverdue : NotificationTypes.MaintenanceDueSoon,
                         overdue ? NotificationSeverities.Critical : NotificationSeverities.Warning,
                         new
                         {
                              scheduleId = schedule.Id,
                              generatorId = schedule.GeneratorId,
                              generatorName = schedule.GeneratorName,
                              maintenanceType = schedule.Type,
                              description = schedule.Description,
                              nextDueDate = schedule.NextDueDate?.ToString("yyyy-MM-dd"),
                              daysUntilDue = schedule.DaysUntilDue,
                              hoursUntilDue = schedule.HoursUntilDue
                         },
                         targetType: "Generator",
                         targetId: schedule.GeneratorId,
                         dedupeKey: key);
               }
          }

          private static async Task SweepPendingPasswordChanges(AppDbContext db, IStaffNotifier notifier, CancellationToken ct)
          {
               var cutoff = DateTime.UtcNow - NotificationThresholds.PasswordChangeGrace;

               // Admin-created accounts only (OwnerId == null); an owner's staff are the owner's business.
               var pending = await db.Users
                    .AsNoTracking()
                    .Where(u => u.IsActive && u.MustChangePassword && u.OwnerId == null && u.CreatedAt < cutoff)
                    .Select(u => new { u.Id, u.FullName, u.Email, u.CreatedAt, RoleName = u.Role!.Name })
                    .ToListAsync(ct);

               foreach (var user in pending)
               {
                    await notifier.NotifyAdminsAsync(
                         NotificationTypes.PasswordChangePending,
                         NotificationSeverities.Warning,
                         new
                         {
                              userName = user.FullName,
                              email = user.Email,
                              role = user.RoleName,
                              createdAt = DateTime.SpecifyKind(user.CreatedAt, DateTimeKind.Utc),
                              days = (int)(DateTime.UtcNow - user.CreatedAt).TotalDays
                         },
                         targetType: "User",
                         targetId: user.Id,
                         exceptUserId: user.Id,
                         dedupeKey: $"password-pending:{user.Id}");
               }
          }

          private static Task PurgeOld(AppDbContext db, CancellationToken ct)
          {
               var cutoff = DateTime.UtcNow - NotificationThresholds.ReadRetention;

               // Unread ones stay until they're seen. A purged alert whose condition still holds
               // is raised again on the next run, which doubles as a reminder.
               return db.Notifications
                    .Where(n => n.ReadAt != null && n.CreatedAt < cutoff)
                    .ExecuteDeleteAsync(ct);
          }

          private static async Task<HashSet<string>> ExistingKeys(
               AppDbContext db,
               IEnumerable<string> keys,
               CancellationToken ct)
          {
               var found = new HashSet<string>();

               foreach (var chunk in keys.Distinct().Chunk(KeyLookupChunk))
               {
                    var existing = await db.Notifications
                         .Where(n => n.DedupeKey != null && chunk.Contains(n.DedupeKey))
                         .Select(n => n.DedupeKey!)
                         .ToListAsync(ct);

                    found.UnionWith(existing);
               }

               return found;
          }
     }
}
