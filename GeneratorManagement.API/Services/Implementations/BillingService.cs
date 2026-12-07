using GeneratorManagement.API.Data;
using GeneratorManagement.API.DTOs.Billing;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Models;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Services.Implementations
{
     public class BillingService : IBillingService
     {
          private static readonly TimeSpan FutureDateTolerance = TimeSpan.FromDays(1);

          private const decimal OverpaymentTolerance = 0.01m;

          private readonly AppDbContext _context;
          private readonly IStaffNotifier _notifier;

          public BillingService(AppDbContext context, IStaffNotifier notifier)
          {
               _context = context;
               _notifier = notifier;
          }

          public async Task<List<InvoiceDto>> GetInvoices(
              int currentUserId,
              bool isAdmin,
              int? subscriberId,
              string? status,
              DateTime? periodStart,
              int? ownerId)
          {
               var query = VisibleInvoices(currentUserId, isAdmin);

               if (isAdmin && ownerId.HasValue)
               {
                    query = query.Where(i => i.Subscriber!.OwnerId == ownerId.Value);
               }

               if (subscriberId.HasValue)
               {
                    query = query.Where(i => i.SubscriberId == subscriberId.Value);
               }

               if (!string.IsNullOrWhiteSpace(status))
               {
                    query = query.Where(i => i.Status == status);
               }

               if (periodStart.HasValue)
               {
                    var period = ToPeriodStart(periodStart.Value);

                    query = query.Where(i => i.PeriodStart == period);
               }

               return await ToDtos(query
                    .OrderByDescending(i => i.PeriodStart)
                    .ThenBy(i => i.Subscriber!.FullName)
                    .ThenByDescending(i => i.Id))
                   .ToListAsync();
          }

          public async Task<InvoiceDto?> GetById(int id, int currentUserId, bool isAdmin)
          {
               return await ToDtos(VisibleInvoices(currentUserId, isAdmin)
                    .Where(i => i.Id == id))
                   .FirstOrDefaultAsync();
          }

          public async Task<(InvoiceDto? invoice, string? error)> Create(
              CreateInvoiceDto dto,
              int currentUserId,
              bool isAdmin)
          {
               var employerIds = _context.CashierOwnerIds(currentUserId);

               var subscriber = await _context.Subscribers
                   .Where(s => s.Id == dto.SubscriberId!.Value)
                   .Where(s => isAdmin || s.OwnerId == currentUserId || employerIds.Contains(s.OwnerId))
                   .Select(s => new { s.Id, s.FullName, s.OwnerId })
                   .FirstOrDefaultAsync();

               if (subscriber == null)
               {
                    return (null, "The selected subscriber was not found.");
               }

               var period = ToPeriodStart(dto.PeriodStart!.Value);
               var duplicateError = $"{subscriber.FullName} already has an invoice for {period:MMMM yyyy}.";

               if (await _context.Invoices.AnyAsync(i => i.SubscriberId == subscriber.Id && i.PeriodStart == period))
               {
                    return (null, duplicateError);
               }

               var invoice = new Invoice
               {
                    SubscriberId = subscriber.Id,
                    PeriodStart = period,
                    Amount = RoundMoney(dto.Amount),
                    Status = InvoiceStatuses.Unpaid,
                    IssuedAt = DateTime.UtcNow,
                    DueDate = dto.DueDate,
                    Notes = dto.Notes
               };

               _context.Invoices.Add(invoice);

               if (!await TrySaveNewInvoicesAsync())
               {
                    await NotifyGenerationFailedAsync(
                         subscriber.OwnerId, period, currentUserId, "single", "ConcurrentDuplicate", subscriber.FullName);

                    return (null, duplicateError);
               }

               return (await GetById(invoice.Id, currentUserId, isAdmin), null);
          }

          public async Task<(GenerateInvoicesResultDto? result, string? error)> Generate(
              GenerateInvoicesDto dto,
              int currentUserId,
              bool isAdmin)
          {
               var ownerId = isAdmin ? 0 : await EffectiveOwnerIdAsync(currentUserId);

               if (isAdmin)
               {
                    if (!dto.OwnerId.HasValue)
                    {
                         return (null, "An owner must be specified when an admin generates invoices.");
                    }

                    var ownerIsValid = await _context.Users.AnyAsync(u =>
                        u.Id == dto.OwnerId.Value &&
                        u.IsActive &&
                        u.Role!.Name == "GeneratorOwner");

                    if (!ownerIsValid)
                    {
                         return (null, "The selected owner is not an active generator owner.");
                    }

                    ownerId = dto.OwnerId.Value;
               }

               var period = ToPeriodStart(dto.PeriodStart!.Value);

               try
               {
                    return await GenerateForOwner(ownerId, period, dto.DueDate, currentUserId);
               }
               catch (Exception ex)
               {
                    await NotifyGenerationFailedAsync(ownerId, period, currentUserId, "bulk", ex.GetType().Name);

                    throw;
               }
          }

          private async Task<(GenerateInvoicesResultDto? result, string? error)> GenerateForOwner(
              int ownerId,
              DateTime period,
              DateTime? dueDate,
              int currentUserId)
          {
               var activeSubscribers = await _context.Subscribers
                   .Include(s => s.Generator)
                   .Where(s => s.OwnerId == ownerId && s.IsActive)
                   .ToListAsync();

               // Subscribers without a generator or amps can't be priced, so they're left out -
               // but reported, instead of silently vanishing from the run.
               var unbillable = activeSubscribers
                   .Where(s => s.GeneratorId == null || s.AmpereAllocation <= 0)
                   .OrderBy(s => s.FullName)
                   .Select(s => new UnbillableSubscriberDto
                   {
                        Id = s.Id,
                        FullName = s.FullName,
                        Reason = s.GeneratorId == null
                             ? UnbillableSubscriberDto.NoGenerator
                             : UnbillableSubscriberDto.NoAmps
                   })
                   .ToList();

               var subscribers = activeSubscribers
                   .Where(s => s.GeneratorId != null && s.AmpereAllocation > 0)
                   .ToList();

               var alreadyInvoiced = (await _context.Invoices
                   .Where(i => i.PeriodStart == period && i.Subscriber!.OwnerId == ownerId)
                   .Select(i => i.SubscriberId)
                   .ToListAsync())
                   .ToHashSet();

               var issuedAt = DateTime.UtcNow;

               var invoices = subscribers
                   .Where(s => !alreadyInvoiced.Contains(s.Id))
                   .Select(s => new Invoice
                   {
                        SubscriberId = s.Id,
                        GeneratorId = s.GeneratorId,
                        PeriodStart = period,
                        AmpereAllocation = s.AmpereAllocation,
                        RatePerAmp = s.Generator!.PricePerAmpMonthly,
                        Amount = RoundMoney(s.AmpereAllocation * s.Generator.PricePerAmpMonthly),
                        Status = InvoiceStatuses.Unpaid,
                        IssuedAt = issuedAt,
                        DueDate = dueDate
                   })
                   .ToList();

               _context.Invoices.AddRange(invoices);

               if (!await TrySaveNewInvoicesAsync())
               {
                    await NotifyGenerationFailedAsync(ownerId, period, currentUserId, "bulk", "ConcurrentDuplicate");

                    return (null, "Invoices for this period were just created by another request. Refresh and try again.");
               }

               var createdIds = invoices.Select(i => i.Id).ToList();

               var created = createdIds.Count == 0
                    ? new List<InvoiceDto>()
                    : await ToDtos(_context.Invoices
                         .Where(i => createdIds.Contains(i.Id))
                         .OrderBy(i => i.Subscriber!.FullName))
                        .ToListAsync();

               var result = new GenerateInvoicesResultDto
               {
                    Created = invoices.Count,
                    Skipped = subscribers.Count - invoices.Count,
                    Unbillable = unbillable,
                    Invoices = created
               };

               // Always sent, even when the owner ran it: the list of left-out subscribers is the
               // part worth keeping after the result dialog closes.
               await _notifier.NotifyUserAsync(
                    ownerId,
                    NotificationTypes.InvoicesGenerated,
                    unbillable.Count > 0 ? NotificationSeverities.Warning : NotificationSeverities.Success,
                    new
                    {
                         period = period.ToString("yyyy-MM"),
                         created = result.Created,
                         alreadyInvoiced = result.Skipped,
                         total = result.Invoices.Sum(i => i.Amount),
                         unbillableCount = unbillable.Count,
                         unbillable = unbillable.Take(NotificationThresholds.MaxListedSubscribers),
                         byAdmin = ownerId != currentUserId
                    },
                    targetType: "Invoice");

               return (result, null);
          }

          private async Task NotifyGenerationFailedAsync(
              int ownerId,
              DateTime period,
              int currentUserId,
              string mode,
              string reason,
              string? subscriberName = null)
          {
               string? ownerName = null;

               try
               {
                    ownerName = await _context.Users
                         .Where(u => u.Id == ownerId)
                         .Select(u => u.FullName)
                         .FirstOrDefaultAsync();
               }
               catch (Exception)
               {
                    // The context may be what failed; the notification still goes out with the id only.
               }

               await _notifier.NotifyAdminsAsync(
                    NotificationTypes.InvoiceGenerationFailed,
                    NotificationSeverities.Critical,
                    new
                    {
                         ownerId,
                         ownerName,
                         period = period.ToString("yyyy-MM"),
                         mode,
                         reason,
                         subscriberName
                    },
                    targetType: "User",
                    targetId: ownerId);
          }

          public async Task<(InvoiceDto? invoice, string? error)> Update(
              int id,
              UpdateInvoiceDto dto,
              int currentUserId,
              bool isAdmin)
          {
               await using var transaction = await _context.Database.BeginTransactionAsync();

               await LockInvoiceAsync(id);

               var invoice = await LoadVisibleInvoiceAsync(id, currentUserId, isAdmin);

               if (invoice == null)
               {
                    return (null, "Invoice not found.");
               }

               var amount = RoundMoney(dto.Amount);

               if (amount != invoice.Amount && invoice.Payments.Count > 0)
               {
                    return (null, "Can't change the amount on an invoice that already has payments.");
               }

               invoice.Amount = amount;
               invoice.DueDate = dto.DueDate;
               invoice.Notes = dto.Notes;
               invoice.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();

               await transaction.CommitAsync();

               return (await GetById(id, currentUserId, isAdmin), null);
          }

          public async Task<(InvoiceDto? invoice, string? error)> Void(
              int id,
              int currentUserId,
              bool isAdmin)
          {
               await using var transaction = await _context.Database.BeginTransactionAsync();

               await LockInvoiceAsync(id);

               var invoice = await LoadVisibleInvoiceAsync(id, currentUserId, isAdmin);

               if (invoice == null)
               {
                    return (null, "Invoice not found.");
               }

               if (invoice.Payments.Count > 0)
               {
                    return (null, "Can't void an invoice that has payments. Remove its payments first.");
               }

               if (invoice.Status != InvoiceStatuses.Void)
               {
                    invoice.Status = InvoiceStatuses.Void;
                    invoice.UpdatedAt = DateTime.UtcNow;

                    await _context.SaveChangesAsync();
               }

               await transaction.CommitAsync();

               return (await GetById(id, currentUserId, isAdmin), null);
          }

          public async Task<string?> Delete(int id, int currentUserId, bool isAdmin)
          {
               await using var transaction = await _context.Database.BeginTransactionAsync();

               await LockInvoiceAsync(id);

               var invoice = await LoadVisibleInvoiceAsync(id, currentUserId, isAdmin);

               if (invoice == null)
               {
                    return "Invoice not found.";
               }

               if (invoice.Status == InvoiceStatuses.Void)
               {
                    return "Void invoices stay on record and can't be deleted.";
               }

               if (invoice.Status != InvoiceStatuses.Unpaid || invoice.Payments.Count > 0)
               {
                    return "Only unpaid invoices without payments can be deleted. Remove its payments and void it instead.";
               }

               _context.Invoices.Remove(invoice);

               await _context.SaveChangesAsync();

               await transaction.CommitAsync();

               return null;
          }

          public async Task<(InvoiceDto? invoice, string? error)> AddPayment(
              int invoiceId,
              CreatePaymentDto dto,
              int currentUserId,
              bool isAdmin)
          {
               await using var transaction = await _context.Database.BeginTransactionAsync();

               await LockInvoiceAsync(invoiceId);

               var invoice = await LoadVisibleInvoiceAsync(invoiceId, currentUserId, isAdmin);

               if (invoice == null)
               {
                    return (null, "Invoice not found.");
               }

               if (invoice.Status == InvoiceStatuses.Void)
               {
                    return (null, "Can't record a payment on a void invoice.");
               }

               var paidAt = dto.PaidAt ?? DateTime.UtcNow;

               if (paidAt > DateTime.UtcNow + FutureDateTolerance)
               {
                    return (null, "The payment date can't be in the future.");
               }

               var amount = RoundMoney(dto.Amount);
               var amountPaid = invoice.Payments.Sum(p => p.Amount);

               if (amountPaid + amount > invoice.Amount + OverpaymentTolerance)
               {
                    return (null, $"Payment exceeds the {invoice.Amount - amountPaid:0.##} still due.");
               }

               invoice.Payments.Add(new Payment
               {
                    Amount = amount,
                    PaidAt = paidAt,
                    Method = dto.Method,
                    RecordedByUserId = currentUserId,
                    Notes = dto.Notes
               });

               invoice.Status = StatusFor(invoice.Amount, amountPaid + amount);
               invoice.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();

               await transaction.CommitAsync();

               return (await GetById(invoiceId, currentUserId, isAdmin), null);
          }

          public async Task<(InvoiceDto? invoice, string? error)> RemovePayment(
              int invoiceId,
              int paymentId,
              int currentUserId,
              bool isAdmin)
          {
               await using var transaction = await _context.Database.BeginTransactionAsync();

               await LockInvoiceAsync(invoiceId);

               var invoice = await LoadVisibleInvoiceAsync(invoiceId, currentUserId, isAdmin);

               if (invoice == null)
               {
                    return (null, "Invoice not found.");
               }

               var payment = invoice.Payments.FirstOrDefault(p => p.Id == paymentId);

               if (payment == null)
               {
                    return (null, "Payment not found.");
               }

               _context.Payments.Remove(payment);

               var remainingPaid = invoice.Payments
                   .Where(p => p.Id != paymentId)
                   .Sum(p => p.Amount);

               invoice.Status = StatusFor(invoice.Amount, remainingPaid);
               invoice.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();

               await transaction.CommitAsync();

               return (await GetById(invoiceId, currentUserId, isAdmin), null);
          }

          public async Task<BillingSummaryDto> GetSummary(int currentUserId, bool isAdmin, int? ownerId)
          {
               var invoices = VisibleInvoices(currentUserId, isAdmin);

               if (isAdmin && ownerId.HasValue)
               {
                    invoices = invoices.Where(i => i.Subscriber!.OwnerId == ownerId.Value);
               }

               var notVoid = invoices.Where(i => i.Status != InvoiceStatuses.Void);

               var totalBilled = await notVoid.SumAsync(i => i.Amount);
               var totalPaid = await notVoid.SelectMany(i => i.Payments).SumAsync(p => p.Amount);

               var now = DateTime.UtcNow;
               var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
               var nextMonthStart = monthStart.AddMonths(1);

               var collectedThisMonth = await invoices
                   .SelectMany(i => i.Payments)
                   .Where(p => p.PaidAt >= monthStart && p.PaidAt < nextMonthStart)
                   .SumAsync(p => p.Amount);

               var stillDue = invoices.Where(i =>
                    i.Status == InvoiceStatuses.Unpaid ||
                    i.Status == InvoiceStatuses.PartiallyPaid);

               var today = now.Date;

               return new BillingSummaryDto
               {
                    TotalOutstanding = totalBilled - totalPaid,
                    CollectedThisMonth = collectedThisMonth,
                    UnpaidCount = await stillDue.CountAsync(),
                    OverdueCount = await stillDue.CountAsync(i => i.DueDate != null && i.DueDate < today)
               };
          }

          private IQueryable<Invoice> VisibleInvoices(int currentUserId, bool isAdmin)
          {
               var employerIds = _context.CashierOwnerIds(currentUserId);

               return _context.Invoices.Where(i =>
                    isAdmin || i.Subscriber!.OwnerId == currentUserId || employerIds.Contains(i.Subscriber!.OwnerId));
          }

          /// <summary>
          /// The Owner id to scope a non-admin's billing to: themselves for a GeneratorOwner,
          /// their employer for a Cashier.
          /// </summary>
          private async Task<int> EffectiveOwnerIdAsync(int currentUserId)
          {
               var employerId = await _context.CashierOwnerIds(currentUserId)
                    .Cast<int?>()
                    .FirstOrDefaultAsync();

               return employerId ?? currentUserId;
          }

          private Task<Invoice?> LoadVisibleInvoiceAsync(int id, int currentUserId, bool isAdmin)
          {
               return VisibleInvoices(currentUserId, isAdmin)
                   .Include(i => i.Payments)
                   .FirstOrDefaultAsync(i => i.Id == id);
          }

          private async Task LockInvoiceAsync(int id)
          {
               await _context.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT Id FROM Invoices WITH (UPDLOCK, HOLDLOCK) WHERE Id = {id}");
          }

          private async Task<bool> TrySaveNewInvoicesAsync()
          {
               try
               {
                    await _context.SaveChangesAsync();

                    return true;
               }
               catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
               {
                    _context.ChangeTracker.Clear();

                    return false;
               }
          }

          private static string StatusFor(decimal amount, decimal amountPaid)
          {
               if (amountPaid <= 0)
               {
                    return InvoiceStatuses.Unpaid;
               }

               return amountPaid >= amount ? InvoiceStatuses.Paid : InvoiceStatuses.PartiallyPaid;
          }

          private static decimal RoundMoney(decimal value)
          {
               return Math.Round(value, 2, MidpointRounding.AwayFromZero);
          }

          private static DateTime ToPeriodStart(DateTime value)
          {
               return new DateTime(value.Year, value.Month, 1, 0, 0, 0, DateTimeKind.Utc);
          }

          private static IQueryable<InvoiceDto> ToDtos(IQueryable<Invoice> invoices)
          {
               return invoices.Select(i => new InvoiceDto
               {
                    Id = i.Id,
                    SubscriberId = i.SubscriberId,
                    SubscriberName = i.Subscriber!.FullName,
                    OwnerId = i.Subscriber!.OwnerId,
                    GeneratorId = i.GeneratorId,
                    GeneratorName = i.Generator != null ? i.Generator.Name : null,
                    PeriodStart = i.PeriodStart,
                    AmpereAllocation = i.AmpereAllocation,
                    RatePerAmp = i.RatePerAmp,
                    Amount = i.Amount,
                    Status = i.Status,
                    IssuedAt = i.IssuedAt,
                    DueDate = i.DueDate,
                    Notes = i.Notes,

                    Payments = i.Payments
                         .OrderBy(p => p.PaidAt)
                         .ThenBy(p => p.Id)
                         .Select(p => new PaymentDto
                         {
                              Id = p.Id,
                              InvoiceId = p.InvoiceId,
                              Amount = p.Amount,
                              PaidAt = p.PaidAt,
                              Method = p.Method,
                              RecordedByUserId = p.RecordedByUserId,
                              RecordedByName = p.RecordedByUser != null ? p.RecordedByUser.FullName : null,
                              Notes = p.Notes
                         })
                         .ToList()
               });
          }
     }
}
