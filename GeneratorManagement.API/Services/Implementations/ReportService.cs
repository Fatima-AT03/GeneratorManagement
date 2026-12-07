using GeneratorManagement.API.Data;
using GeneratorManagement.API.DTOs.Reports;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Models;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Services.Implementations
{
     public class ReportService : IReportService
     {
          private const int DefaultMonths = 6;
          private const int MaxMonths = 24;
          private const int MaxOverdueRows = 100;

          /// <summary>A coolant reading at or above this is flagged on the health row.</summary>
          private const decimal HighTempC = 95m;

          /// <summary>An active generator with no reading for this long is flagged as stale.</summary>
          private const int StaleReadingDays = 7;

          private readonly AppDbContext _context;
          private readonly IMaintenanceService _maintenance;

          public ReportService(AppDbContext context, IMaintenanceService maintenance)
          {
               _context = context;
               _maintenance = maintenance;
          }

          public async Task<(ReportDto? report, string? error)> Build(
               DateTime? from,
               DateTime? to,
               int? ownerId,
               int currentUserId,
               bool isAdmin)
          {
               var now = DateTime.UtcNow;
               var today = now.Date;

               var toMonth = MonthStart(to ?? now);
               var fromMonth = from.HasValue ? MonthStart(from.Value) : toMonth.AddMonths(-(DefaultMonths - 1));

               if (fromMonth > toMonth)
               {
                    return (null, "The start month must be on or before the end month.");
               }

               if (MonthsBetween(fromMonth, toMonth) > MaxMonths)
               {
                    return (null, $"Reports can cover at most {MaxMonths} months.");
               }

               var endExclusive = toMonth.AddMonths(1);

               // Owners are always pinned to themselves; an admin may narrow to one owner.
               int? scope = isAdmin ? ownerId : currentUserId;
               string? ownerName = null;

               if (isAdmin && ownerId.HasValue)
               {
                    ownerName = await _context.Users
                         .Where(u => u.Id == ownerId.Value && u.Role!.Name == StaffRoles.GeneratorOwner)
                         .Select(u => u.FullName)
                         .FirstOrDefaultAsync();

                    if (ownerName == null)
                    {
                         return (null, "The selected owner was not found.");
                    }
               }

               var showOwnerNames = isAdmin && scope == null;

               var report = new ReportDto
               {
                    From = fromMonth,
                    To = toMonth,
                    OwnerId = isAdmin ? ownerId : currentUserId,
                    OwnerName = ownerName
               };

               // ------------------------------------------------------------ revenue

               var invoices = _context.Invoices.AsNoTracking().Where(i => i.Status != InvoiceStatuses.Void);
               var payments = _context.Payments.AsNoTracking().Where(p => p.Invoice!.Status != InvoiceStatuses.Void);

               if (scope.HasValue)
               {
                    invoices = invoices.Where(i => i.Subscriber!.OwnerId == scope.Value);
                    payments = payments.Where(p => p.Invoice!.Subscriber!.OwnerId == scope.Value);
               }

               var periodInvoices = invoices.Where(i => i.PeriodStart >= fromMonth && i.PeriodStart < endExclusive);
               var periodPayments = payments.Where(p => p.PaidAt >= fromMonth && p.PaidAt < endExclusive);

               var billedByMonth = await periodInvoices
                    .GroupBy(i => i.PeriodStart)
                    .Select(g => new { Month = g.Key, Amount = g.Sum(i => i.Amount) })
                    .ToListAsync();

               var collectedByMonth = await periodPayments
                    .GroupBy(p => new { p.PaidAt.Year, p.PaidAt.Month })
                    .Select(g => new { g.Key.Year, g.Key.Month, Amount = g.Sum(p => p.Amount) })
                    .ToListAsync();

               for (var month = fromMonth; month < endExclusive; month = month.AddMonths(1))
               {
                    report.RevenueTrend.Add(new RevenueMonthDto
                    {
                         Month = month.ToString("yyyy-MM"),
                         Billed = billedByMonth.Where(b => b.Month == month).Sum(b => b.Amount),
                         Collected = collectedByMonth
                              .Where(c => c.Year == month.Year && c.Month == month.Month)
                              .Sum(c => c.Amount)
                    });
               }

               // Every invoice with money still owed, whatever its period: the source for the
               // outstanding balance, the overdue list, and the per-generator/per-owner splits.
               var stillDue = await invoices
                    .Where(i => i.Status == InvoiceStatuses.Unpaid || i.Status == InvoiceStatuses.PartiallyPaid)
                    .Select(i => new
                    {
                         i.Id,
                         i.GeneratorId,
                         i.SubscriberId,
                         SubscriberName = i.Subscriber!.FullName,
                         i.Subscriber.OwnerId,
                         OwnerName = i.Subscriber.Owner!.FullName,
                         i.PeriodStart,
                         i.DueDate,
                         i.Amount,
                         Paid = i.Payments.Sum(p => (decimal?)p.Amount) ?? 0
                    })
                    .ToListAsync();

               var overdue = stillDue
                    .Where(i => i.DueDate.HasValue && i.DueDate.Value.Date < today)
                    .OrderBy(i => i.DueDate)
                    .ThenBy(i => i.SubscriberName)
                    .ToList();

               report.OverdueTotalCount = overdue.Count;

               report.Overdue = overdue
                    .Take(MaxOverdueRows)
                    .Select(i => new OverdueInvoiceDto
                    {
                         InvoiceId = i.Id,
                         SubscriberId = i.SubscriberId,
                         SubscriberName = i.SubscriberName,
                         OwnerName = showOwnerNames ? i.OwnerName : null,
                         Period = i.PeriodStart.ToString("yyyy-MM"),
                         DueDate = i.DueDate!.Value.ToString("yyyy-MM-dd"),
                         DaysOverdue = (int)(today - i.DueDate.Value.Date).TotalDays,
                         Amount = i.Amount,
                         AmountPaid = i.Paid,
                         Remaining = i.Amount - i.Paid
                    })
                    .ToList();

               // ---------------------------------------------------------- generators

               var generatorQuery = _context.Generators.AsNoTracking();

               if (scope.HasValue)
               {
                    generatorQuery = generatorQuery.Where(g => g.OwnerId == scope.Value);
               }

               var staleBefore = now.AddDays(-StaleReadingDays);

               var generators = await generatorQuery
                    .OrderBy(g => g.Name)
                    .Select(g => new
                    {
                         g.Id,
                         g.Name,
                         g.OwnerId,
                         OwnerName = g.Owner!.FullName,
                         g.Status,
                         g.IsActive,
                         g.TotalAmpsAvailable,

                         AllocatedAmps = g.Subscribers.Where(s => s.IsActive).Sum(s => (decimal?)s.AmpereAllocation) ?? 0,
                         ActiveSubscribers = g.Subscribers.Count(s => s.IsActive),
                         OpenFaults = g.Faults.Count(f => f.Status != FaultStatuses.Resolved),

                         LastReading = g.ReadingLogs
                              .OrderByDescending(r => r.Date).ThenByDescending(r => r.Id)
                              .Select(r => new { r.Date, r.RunHours, r.OilStatus, r.TempC })
                              .FirstOrDefault(),

                         HoursBeforePeriod = g.ReadingLogs
                              .Where(r => r.Date < fromMonth)
                              .OrderByDescending(r => r.Date).ThenByDescending(r => r.Id)
                              .Select(r => (decimal?)r.RunHours)
                              .FirstOrDefault(),
                         MinHoursInPeriod = g.ReadingLogs
                              .Where(r => r.Date >= fromMonth && r.Date < endExclusive)
                              .Min(r => (decimal?)r.RunHours),
                         MaxHoursInPeriod = g.ReadingLogs
                              .Where(r => r.Date >= fromMonth && r.Date < endExclusive)
                              .Max(r => (decimal?)r.RunHours),

                         LitersAdded = g.FuelLogs
                              .Where(f => f.Date >= fromMonth && f.Date < endExclusive)
                              .Sum(f => (decimal?)f.LitersAdded) ?? 0,
                         FuelCost = g.FuelLogs
                              .Where(f => f.Date >= fromMonth && f.Date < endExclusive)
                              .Sum(f => f.Cost) ?? 0,

                         JobsCompleted = g.MaintenanceRecords.Count(r =>
                              r.Status == MaintenanceStatuses.Completed &&
                              r.CompletedDate >= fromMonth &&
                              r.CompletedDate < endExclusive),
                         JobsOpen = g.MaintenanceRecords.Count(r =>
                              r.Status == MaintenanceStatuses.Scheduled ||
                              r.Status == MaintenanceStatuses.InProgress),
                         JobsOverdue = g.MaintenanceRecords.Count(r =>
                              (r.Status == MaintenanceStatuses.Scheduled ||
                               r.Status == MaintenanceStatuses.InProgress) &&
                              r.ScheduledDate < now)
                    })
                    .ToListAsync();

               var generatorById = generators.ToDictionary(g => g.Id);

               string? OwnerOf(int? generatorId) =>
                    showOwnerNames && generatorId.HasValue && generatorById.TryGetValue(generatorId.Value, out var g)
                         ? g.OwnerName
                         : null;

               // Revenue per generator: billed and collected in the period, outstanding right now.
               var billedByGenerator = await periodInvoices
                    .GroupBy(i => i.GeneratorId)
                    .Select(g => new { GeneratorId = g.Key, Amount = g.Sum(i => i.Amount) })
                    .ToDictionaryAsync(g => g.GeneratorId ?? 0, g => g.Amount);

               var collectedByGenerator = await periodPayments
                    .GroupBy(p => p.Invoice!.GeneratorId)
                    .Select(g => new { GeneratorId = g.Key, Amount = g.Sum(p => p.Amount) })
                    .ToDictionaryAsync(g => g.GeneratorId ?? 0, g => g.Amount);

               var outstandingByGenerator = stillDue
                    .GroupBy(i => i.GeneratorId ?? 0)
                    .ToDictionary(g => g.Key, g => g.Sum(i => i.Amount - i.Paid));

               report.RevenueByGenerator = billedByGenerator.Keys
                    .Union(collectedByGenerator.Keys)
                    .Union(outstandingByGenerator.Keys)
                    .Select(key => new RevenueByGeneratorDto
                    {
                         GeneratorId = key == 0 ? null : key,
                         GeneratorName = key != 0 && generatorById.TryGetValue(key, out var g) ? g.Name : null,
                         OwnerName = OwnerOf(key == 0 ? null : key),
                         Billed = billedByGenerator.GetValueOrDefault(key),
                         Collected = collectedByGenerator.GetValueOrDefault(key),
                         Outstanding = outstandingByGenerator.GetValueOrDefault(key)
                    })
                    .OrderByDescending(r => r.Billed)
                    .ThenByDescending(r => r.Outstanding)
                    .ToList();

               // --------------------------------------------------------- maintenance

               report.MaintenanceCost = await _maintenance.GetCostSummary(
                    null, fromMonth, endExclusive.AddTicks(-1), currentUserId, isAdmin, isAdmin ? ownerId : null);

               report.JobsByGenerator = generators
                    .Where(g => g.IsActive || g.JobsCompleted > 0 || g.JobsOpen > 0)
                    .Select(g => new JobsByGeneratorDto
                    {
                         GeneratorId = g.Id,
                         GeneratorName = g.Name,
                         OwnerName = OwnerOf(g.Id),
                         Completed = g.JobsCompleted,
                         Scheduled = g.JobsOpen,
                         Overdue = g.JobsOverdue
                    })
                    .ToList();

               if (!isAdmin)
               {
                    report.Technicians = await _maintenance.GetTechnicians(currentUserId, isAdmin: false);
               }

               var activeGeneratorIds = generators.Where(g => g.IsActive).Select(g => g.Id).ToHashSet();

               var schedules = (await _maintenance.GetSchedules(null, currentUserId, isAdmin))
                    .Where(s => s.IsActive && activeGeneratorIds.Contains(s.GeneratorId))
                    .ToList();

               // ------------------------------------------------------ fuel & health

               report.Fuel = generators
                    .Where(g => g.IsActive || g.LitersAdded > 0 || g.FuelCost > 0)
                    .Select(g =>
                    {
                         var runHours = RunHoursInPeriod(g.HoursBeforePeriod, g.MinHoursInPeriod, g.MaxHoursInPeriod);

                         return new FuelByGeneratorDto
                         {
                              GeneratorId = g.Id,
                              GeneratorName = g.Name,
                              OwnerName = OwnerOf(g.Id),
                              LitersAdded = g.LitersAdded,
                              FuelCost = g.FuelCost,
                              RunHours = runHours,
                              CostPerRunHour = runHours > 0 && g.FuelCost > 0
                                   ? Math.Round(g.FuelCost / runHours.Value, 2)
                                   : null
                         };
                    })
                    .ToList();

               report.Health = generators
                    .Where(g => g.IsActive)
                    .Select(g =>
                    {
                         var flags = new List<string>();
                         var reading = g.LastReading;

                         if (reading == null)
                         {
                              flags.Add("NoReadings");
                         }
                         else
                         {
                              if (reading.OilStatus == OilStatuses.Low) flags.Add("OilLow");
                              if (reading.OilStatus == OilStatuses.ChangeDue) flags.Add("OilChangeDue");
                              if (reading.TempC >= HighTempC) flags.Add("HighTemp");
                              if (reading.Date < staleBefore) flags.Add("StaleReading");
                         }

                         if (g.OpenFaults > 0) flags.Add("OpenFaults");

                         return new GeneratorHealthDto
                         {
                              GeneratorId = g.Id,
                              GeneratorName = g.Name,
                              OwnerName = OwnerOf(g.Id),
                              Status = g.Status,
                              LastReadingDate = reading == null ? null : DateTime.SpecifyKind(reading.Date, DateTimeKind.Utc),
                              RunHours = reading?.RunHours,
                              OilStatus = reading?.OilStatus,
                              TempC = reading?.TempC,
                              OpenFaults = g.OpenFaults,
                              Flags = flags
                         };
                    })
                    .OrderByDescending(h => h.Flags.Count)
                    .ThenBy(h => h.GeneratorName)
                    .ToList();

               // ----------------------------------------------- capacity & subscribers

               report.Capacity = generators
                    .Select(g => new GeneratorCapacityDto
                    {
                         GeneratorId = g.Id,
                         GeneratorName = g.Name,
                         OwnerName = OwnerOf(g.Id),
                         IsActive = g.IsActive,
                         TotalAmps = g.TotalAmpsAvailable,
                         AllocatedAmps = g.AllocatedAmps,
                         ActiveSubscribers = g.ActiveSubscribers
                    })
                    .OrderByDescending(c => c.IsActive)
                    .ThenByDescending(c => c.TotalAmps > 0 ? c.AllocatedAmps / c.TotalAmps : 0)
                    .ToList();

               var subscribers = _context.Subscribers.AsNoTracking();

               if (scope.HasValue)
               {
                    subscribers = subscribers.Where(s => s.OwnerId == scope.Value);
               }

               var growth = await subscribers
                    .Where(s => s.CreatedAt >= fromMonth && s.CreatedAt < endExclusive)
                    .GroupBy(s => new { s.CreatedAt.Year, s.CreatedAt.Month })
                    .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
                    .ToListAsync();

               for (var month = fromMonth; month < endExclusive; month = month.AddMonths(1))
               {
                    report.SubscriberGrowth.Add(new SubscriberGrowthDto
                    {
                         Month = month.ToString("yyyy-MM"),
                         NewSubscribers = growth
                              .Where(g => g.Year == month.Year && g.Month == month.Month)
                              .Sum(g => g.Count)
                    });
               }

               var byBuilding = await subscribers
                    .GroupBy(s => s.BuildingId)
                    .Select(g => new
                    {
                         BuildingId = g.Key,
                         Active = g.Count(s => s.IsActive),
                         Inactive = g.Count(s => !s.IsActive)
                    })
                    .ToListAsync();

               var buildingIds = byBuilding.Where(b => b.BuildingId.HasValue).Select(b => b.BuildingId!.Value).ToList();

               var buildingNames = await _context.Buildings
                    .Where(b => buildingIds.Contains(b.Id))
                    .ToDictionaryAsync(b => b.Id, b => b.Name);

               report.Buildings = byBuilding
                    .Select(b => new BuildingSubscribersDto
                    {
                         BuildingId = b.BuildingId,
                         BuildingName = b.BuildingId.HasValue ? buildingNames.GetValueOrDefault(b.BuildingId.Value) : null,
                         Active = b.Active,
                         Inactive = b.Inactive
                    })
                    .OrderByDescending(b => b.Active + b.Inactive)
                    .ToList();

               // ---------------------------------------------------------------- KPIs

               var activeGenerators = generators.Where(g => g.IsActive).ToList();

               report.Kpis = new ReportKpisDto
               {
                    TotalBilled = billedByMonth.Sum(b => b.Amount),
                    TotalCollected = collectedByMonth.Sum(c => c.Amount),
                    Outstanding = stillDue.Sum(i => i.Amount - i.Paid),
                    OverdueInvoices = overdue.Count,
                    MaintenanceCost = report.MaintenanceCost.TotalCost,
                    OpenFaults = generators.Sum(g => g.OpenFaults),
                    OverdueSchedules = schedules.Count(s => s.DueState == MaintenanceDueStates.Overdue),
                    DueSoonSchedules = schedules.Count(s => s.DueState == MaintenanceDueStates.DueSoon),
                    ActiveSubscribers = byBuilding.Sum(b => b.Active),
                    TotalSubscribers = byBuilding.Sum(b => b.Active + b.Inactive),
                    AllocatedAmps = activeGenerators.Sum(g => g.AllocatedAmps),
                    CapacityAmps = activeGenerators.Sum(g => g.TotalAmpsAvailable)
               };

               // ------------------------------------------------------ owner rollup

               if (isAdmin && scope == null)
               {
                    report.Owners = await BuildOwnerComparison(
                         fromMonth, endExclusive, periodPayments,
                         stillDue.Select(i => (i.OwnerId, Due: i.Amount - i.Paid)),
                         generators.Select(g => (g.OwnerId, g.IsActive)));
               }

               return (report, null);
          }

          private async Task<List<OwnerComparisonDto>> BuildOwnerComparison(
               DateTime fromMonth,
               DateTime endExclusive,
               IQueryable<Payment> periodPayments,
               IEnumerable<(int OwnerId, decimal Due)> stillDue,
               IEnumerable<(int OwnerId, bool IsActive)> generators)
          {
               var owners = await _context.Users
                    .AsNoTracking()
                    .Where(u => u.Role!.Name == StaffRoles.GeneratorOwner)
                    .OrderBy(u => u.FullName)
                    .Select(u => new { u.Id, u.FullName, u.IsActive })
                    .ToListAsync();

               var collected = await periodPayments
                    .GroupBy(p => p.Invoice!.Subscriber!.OwnerId)
                    .Select(g => new { OwnerId = g.Key, Amount = g.Sum(p => p.Amount) })
                    .ToDictionaryAsync(g => g.OwnerId, g => g.Amount);

               var maintenanceCosts = (await _context.MaintenanceRecords
                    .AsNoTracking()
                    .Where(r =>
                         r.Status == MaintenanceStatuses.Completed &&
                         r.CompletedDate >= fromMonth &&
                         r.CompletedDate < endExclusive)
                    .Select(r => new
                    {
                         r.Generator!.OwnerId,
                         Cost = r.LaborCost + r.OtherCost + (r.Parts.Sum(p => (decimal?)(p.Quantity * p.UnitCost)) ?? 0)
                    })
                    .ToListAsync())
                    .GroupBy(r => r.OwnerId)
                    .ToDictionary(g => g.Key, g => g.Sum(r => r.Cost));

               var activeSubscribers = await _context.Subscribers
                    .Where(s => s.IsActive)
                    .GroupBy(s => s.OwnerId)
                    .Select(g => new { OwnerId = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(g => g.OwnerId, g => g.Count);

               var outstanding = stillDue
                    .GroupBy(i => i.OwnerId)
                    .ToDictionary(g => g.Key, g => g.Sum(i => i.Due));

               var activeGenerators = generators
                    .Where(g => g.IsActive)
                    .GroupBy(g => g.OwnerId)
                    .ToDictionary(g => g.Key, g => g.Count());

               return owners
                    .Select(o => new OwnerComparisonDto
                    {
                         OwnerId = o.Id,
                         OwnerName = o.FullName,
                         IsActive = o.IsActive,
                         Collected = collected.GetValueOrDefault(o.Id),
                         Outstanding = outstanding.GetValueOrDefault(o.Id),
                         MaintenanceCost = maintenanceCosts.GetValueOrDefault(o.Id),
                         ActiveSubscribers = activeSubscribers.GetValueOrDefault(o.Id),
                         ActiveGenerators = activeGenerators.GetValueOrDefault(o.Id)
                    })
                    .OrderByDescending(o => o.Collected)
                    .ThenBy(o => o.OwnerName)
                    .ToList();
          }

          /// <summary>
          /// Hours run within the period from the hour-meter readings: the last reading in the
          /// period minus the last one before it (or the first one inside it, when there's none
          /// earlier). A meter that went backwards (replaced controller) counts as zero.
          /// </summary>
          private static decimal? RunHoursInPeriod(decimal? before, decimal? minInPeriod, decimal? maxInPeriod)
          {
               if (!maxInPeriod.HasValue)
               {
                    return null;
               }

               var baseline = before ?? minInPeriod ?? maxInPeriod.Value;

               return Math.Max(0, maxInPeriod.Value - baseline);
          }

          private static DateTime MonthStart(DateTime value) =>
               new(value.Year, value.Month, 1, 0, 0, 0, DateTimeKind.Utc);

          private static int MonthsBetween(DateTime from, DateTime to) =>
               (to.Year - from.Year) * 12 + to.Month - from.Month + 1;
     }
}
