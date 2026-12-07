using GeneratorManagement.API.Data;
using GeneratorManagement.API.DTOs.Subscribers;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Models;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Services.Implementations
{
     public class SubscriberService : ISubscriberService
     {
          private const int ActivationCodeLifetimeHours = 24;

          private readonly AppDbContext _context;
          private readonly INotificationService _notificationService;
          private readonly ActivationCodeProtector _codeProtector;
          private readonly ILoginThrottle _throttle;
          private readonly IStaffNotifier _notifier;
          private readonly ILogger<SubscriberService> _logger;

          public SubscriberService(
              AppDbContext context,
              INotificationService notificationService,
              ActivationCodeProtector codeProtector,
              ILoginThrottle throttle,
              IStaffNotifier notifier,
              ILogger<SubscriberService> logger)
          {
               _context = context;
               _notificationService = notificationService;
               _codeProtector = codeProtector;
               _throttle = throttle;
               _notifier = notifier;
               _logger = logger;
          }

          public async Task<List<SubscriberDto>> GetAll(int currentUserId, bool isAdmin, int? ownerId)
          {
               var query = _context.Subscribers
                    .Include(s => s.Building)
                    .Include(s => s.Generator)
                    .Include(s => s.Owner)
                    .Include(s => s.Account)
                    .AsQueryable();

               if (isAdmin)
               {
                    if (ownerId.HasValue)
                    {
                         query = query.Where(s => s.OwnerId == ownerId.Value);
                    }
               }
               else
               {
                    query = query.Where(s => s.OwnerId == currentUserId);
               }

               var subscribers = await query
                    .OrderByDescending(s => s.CreatedAt)
                    .ToListAsync();

               var sharedAccounts = await AccountsSharedWithOtherOwners(subscribers, currentUserId, isAdmin);

               return subscribers.Select(s => ToDto(s, sharedAccounts)).ToList();
          }

          public async Task<SubscriberDto?> GetById(int id, int currentUserId, bool isAdmin)
          {
               var subscriber = await _context.Subscribers
                   .Include(s => s.Building)
                   .Include(s => s.Generator)
                   .Include(s => s.Owner)
                   .Include(s => s.Account)
                   .FirstOrDefaultAsync(s => s.Id == id);

               if (subscriber == null)
               {
                    return null;
               }

               if (!isAdmin && subscriber.OwnerId != currentUserId)
               {
                    return null;
               }

               return ToDto(subscriber, await AccountsSharedWithOtherOwners(new[] { subscriber }, currentUserId, isAdmin));
          }

          public async Task<(SubscriberDto? subscriber, string? error)> Create(
              CreateSubscriberDto dto,
              int currentUserId,
              bool isAdmin)
          {
               var ownerId = currentUserId;

               if (isAdmin)
               {
                    if (!dto.OwnerId.HasValue)
                    {
                         return (null, "An owner must be specified when an admin creates a subscriber.");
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

               if (dto.BuildingId.HasValue &&
                   !await _context.Buildings.AnyAsync(b => b.Id == dto.BuildingId.Value))
               {
                    return (null, "The selected building does not exist.");
               }

               if (!PhoneNumber.TryNormalize(dto.Phone, out var phone))
               {
                    return (null, "Invalid phone number.");
               }

               await using var transaction = await _context.Database.BeginTransactionAsync();

               var allocationError = await ValidateAllocation(dto.GeneratorId, dto.AmpereAllocation, ownerId, existing: null);

               if (allocationError != null)
               {
                    return (null, allocationError);
               }

               var (account, newCode) = await FindOrCreateAccount(phone);

               var subscriber = new Subscriber
               {
                    FullName = dto.FullName,
                    Email = dto.Email,
                    Address = dto.Address,
                    BuildingId = dto.BuildingId,
                    GeneratorId = dto.GeneratorId,
                    AmpereAllocation = dto.AmpereAllocation,
                    OwnerId = ownerId,
                    Account = account,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
               };

               _context.Subscribers.Add(subscriber);
               await _context.SaveChangesAsync();

               await transaction.CommitAsync();

               if (newCode != null)
               {
                    await DeliverActivationCodeAsync(account.Phone, newCode, subscriber, "created", codeShownTo: null);
               }

               await _context.Entry(subscriber).Reference(s => s.Owner).LoadAsync();
               await _context.Entry(subscriber).Reference(s => s.Building).LoadAsync();
               await _context.Entry(subscriber).Reference(s => s.Generator).LoadAsync();

               return (ToDto(subscriber, await AccountsSharedWithOtherOwners(new[] { subscriber }, currentUserId, isAdmin)), null);
          }

          public async Task<(ActivationCodeDto? result, string? error)> RegenerateActivationCode(
              int id,
              int currentUserId,
              bool isAdmin)
          {
               var subscriber = await _context.Subscribers
                   .Include(s => s.Account)
                   .FirstOrDefaultAsync(s => s.Id == id);

               if (subscriber == null || (!isAdmin && subscriber.OwnerId != currentUserId))
               {
                    return (null, "Subscriber not found.");
               }

               var account = subscriber.Account!;

               if (!isAdmin &&
                   await _context.Subscribers.AnyAsync(s => s.AccountId == account.Id && s.OwnerId != currentUserId))
               {
                    return (null, "An admin needs to issue the activation code for this subscriber.");
               }

               if (account.IsActivated)
               {
                    return (null, "This subscriber has already activated their account.");
               }

               var code = IssueActivationCode(account);

               await _context.SaveChangesAsync();

               await _throttle.ClearAsync(LoginThrottle.Activation, account.Id);

               await DeliverActivationCodeAsync(account.Phone, code, subscriber, "regenerated",
                    codeShownTo: isAdmin ? currentUserId : null);

               return (ToActivationCodeDto(code, account), null);
          }

          public async Task<(ActivationCodeDto? result, string? error)> ResetAccount(int id, int currentUserId)
          {
               var subscriber = await _context.Subscribers
                   .Include(s => s.Account)
                   .FirstOrDefaultAsync(s => s.Id == id);

               if (subscriber == null)
               {
                    return (null, "Subscriber not found.");
               }

               var account = subscriber.Account!;

               account.PasswordHash = null;
               account.IsActivated = false;
               account.TokenVersion++;

               var code = IssueActivationCode(account);

               await _context.SaveChangesAsync();

               await _throttle.ClearAsync(LoginThrottle.SubscriberLogin, account.Id);
               await _throttle.ClearAsync(LoginThrottle.Activation, account.Id);

               await DeliverActivationCodeAsync(account.Phone, code, subscriber, "reset", codeShownTo: currentUserId);

               return (ToActivationCodeDto(code, account), null);
          }

          public async Task<(SubscriberDto? subscriber, string? error)> Update(
              int id,
              UpdateSubscriberDto dto,
              int currentUserId,
              bool isAdmin)
          {
               var subscriber = await _context.Subscribers
                   .Include(s => s.Building)
                   .Include(s => s.Owner)
                   .Include(s => s.Account)
                   .FirstOrDefaultAsync(s => s.Id == id);

               if (subscriber == null || (!isAdmin && subscriber.OwnerId != currentUserId))
               {
                    return (null, "Subscriber not found.");
               }

               if (dto.BuildingId.HasValue &&
                   !await _context.Buildings.AnyAsync(b => b.Id == dto.BuildingId.Value))
               {
                    return (null, "The selected building does not exist.");
               }

               if (!PhoneNumber.TryNormalize(dto.Phone, out var phone))
               {
                    return (null, "Invalid phone number.");
               }

               await using var transaction = await _context.Database.BeginTransactionAsync();

               var allocationError = await ValidateAllocation(dto.GeneratorId, dto.AmpereAllocation, subscriber.OwnerId, subscriber);

               if (allocationError != null)
               {
                    return (null, allocationError);
               }

               string? newCode = null;

               if (subscriber.Account!.Phone != phone)
               {
                    (subscriber.Account, newCode) = await FindOrCreateAccount(phone);
               }

               subscriber.FullName = dto.FullName;
               subscriber.Email = dto.Email;
               subscriber.Address = dto.Address;
               subscriber.BuildingId = dto.BuildingId;
               subscriber.GeneratorId = dto.GeneratorId;
               subscriber.AmpereAllocation = dto.AmpereAllocation;
               subscriber.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();

               await transaction.CommitAsync();

               if (newCode != null)
               {
                    await DeliverActivationCodeAsync(phone, newCode, subscriber, "phoneChanged", codeShownTo: null);
               }

               await _context.Entry(subscriber).Reference(s => s.Building).LoadAsync();
               await _context.Entry(subscriber).Reference(s => s.Generator).LoadAsync();

               return (ToDto(subscriber, await AccountsSharedWithOtherOwners(new[] { subscriber }, currentUserId, isAdmin)), null);
          }

          public async Task<(SubscriberDto? subscriber, string? error)> UpdateStatus(
              int id,
              bool isActive,
              int currentUserId,
              bool isAdmin)
          {
               var subscriber = await _context.Subscribers
                   .Include(s => s.Building)
                   .Include(s => s.Generator)
                   .Include(s => s.Owner)
                   .Include(s => s.Account)
                   .FirstOrDefaultAsync(s => s.Id == id);

               if (subscriber == null)
               {
                    return (null, "Subscriber not found.");
               }

               if (!isAdmin && subscriber.OwnerId != currentUserId)
               {
                    return (null, "Subscriber not found.");
               }

               await using var transaction = await _context.Database.BeginTransactionAsync();

               if (isActive && !subscriber.IsActive && subscriber.GeneratorId.HasValue)
               {
                    await _context.LockGeneratorAsync(subscriber.GeneratorId.Value);

                    var capacityError = await CheckCapacity(
                         subscriber.GeneratorId.Value,
                         subscriber.AmpereAllocation,
                         subscriber.Id);

                    if (capacityError != null)
                    {
                         return (null, capacityError);
                    }
               }

               subscriber.IsActive = isActive;
               subscriber.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();

               await transaction.CommitAsync();

               return (ToDto(subscriber, await AccountsSharedWithOtherOwners(new[] { subscriber }, currentUserId, isAdmin)), null);
          }

          public async Task<string?> Delete(int id, int currentUserId, bool isAdmin)
          {
               var subscriber =
                   await _context.Subscribers.FindAsync(id);

               if (subscriber == null || (!isAdmin && subscriber.OwnerId != currentUserId))
               {
                    return "Subscriber not found.";
               }

               if (await _context.Invoices.AnyAsync(i => i.SubscriberId == id))
               {
                    return "This subscriber has invoices, so they can't be deleted. Deactivate them instead.";
               }

               _context.Subscribers.Remove(subscriber);

               await _context.SaveChangesAsync();

               return null;
          }

          /// <summary>
          /// Sends the code and, when it didn't go out, tells the admins so someone relays it by hand.
          /// <paramref name="codeShownTo"/> is the admin who already has the code on screen; they're skipped.
          /// </summary>
          private async Task DeliverActivationCodeAsync(
              string phone,
              string code,
              Subscriber subscriber,
              string trigger,
              int? codeShownTo)
          {
               bool delivered;

               try
               {
                    delivered = await _notificationService.SendActivationCode(phone, code);
               }
               catch (Exception ex)
               {
                    _logger.LogError(ex, "Activation code delivery failed for subscriber {SubscriberId}", subscriber.Id);
                    delivered = false;
               }

               if (delivered)
               {
                    return;
               }

               // The code itself is never stored in a notification; the admin issues a fresh one
               // from the subscriber's page and relays that.
               await _notifier.NotifyAdminsAsync(
                    NotificationTypes.ActivationDeliveryFailed,
                    NotificationSeverities.Warning,
                    new
                    {
                         subscriberId = subscriber.Id,
                         subscriberName = subscriber.FullName,
                         ownerId = subscriber.OwnerId,
                         phone,
                         trigger
                    },
                    targetType: "Subscriber",
                    targetId: subscriber.Id,
                    exceptUserId: codeShownTo);
          }

          private async Task<string?> ValidateAllocation(
              int? generatorId,
              decimal ampereAllocation,
              int ownerId,
              Subscriber? existing)
          {
               if (generatorId == null)
               {
                    return ampereAllocation == 0
                         ? null
                         : "Select the generator the amps are allocated on.";
               }

               if (ampereAllocation <= 0)
               {
                    return "Enter the amps allocated on the selected generator.";
               }

               await _context.LockGeneratorAsync(generatorId.Value);

               var generator = await _context.Generators
                    .AsNoTracking()
                    .Where(g => g.Id == generatorId.Value)
                    .Select(g => new { g.OwnerId, g.IsActive })
                    .FirstOrDefaultAsync();

               if (generator == null || generator.OwnerId != ownerId)
               {
                    return "The selected generator was not found for this subscriber's owner.";
               }

               var generatorChanged = existing?.GeneratorId != generatorId;

               if (!generator.IsActive && generatorChanged)
               {
                    return "The selected generator is not active.";
               }

               var subscriptionIsActive = existing?.IsActive ?? true;
               var claimsMoreAmps = generatorChanged || ampereAllocation > existing!.AmpereAllocation;

               if (!subscriptionIsActive || !claimsMoreAmps)
               {
                    return null;
               }

               return await CheckCapacity(generatorId.Value, ampereAllocation, existing?.Id);
          }

          private async Task<string?> CheckCapacity(int generatorId, decimal ampereAllocation, int? subscriberId)
          {
               var generator = await _context.Generators
                    .AsNoTracking()
                    .Where(g => g.Id == generatorId)
                    .Select(g => new { g.Name, g.TotalAmpsAvailable })
                    .FirstAsync();

               var allocated = await _context.AmpsAllocatedAsync(generatorId, excludingSubscriberId: subscriberId);

               if (allocated + ampereAllocation <= generator.TotalAmpsAvailable)
               {
                    return null;
               }

               var remaining = Math.Max(0, generator.TotalAmpsAvailable - allocated);

               return $"{generator.Name} only has {remaining:0.##} A left " +
                    $"({allocated:0.##} of {generator.TotalAmpsAvailable:0.##} A allocated), " +
                    $"so it can't take {ampereAllocation:0.##} A.";
          }

          private async Task<HashSet<int>> AccountsSharedWithOtherOwners(
              IEnumerable<Subscriber> subscribers,
              int currentUserId,
              bool isAdmin)
          {
               if (isAdmin)
               {
                    return new HashSet<int>();
               }

               var accountIds = subscribers.Select(s => s.AccountId).Distinct().ToList();

               var shared = await _context.Subscribers
                    .Where(s => accountIds.Contains(s.AccountId) && s.OwnerId != currentUserId)
                    .Select(s => s.AccountId)
                    .Distinct()
                    .ToListAsync();

               return shared.ToHashSet();
          }

          private async Task<(SubscriberAccount account, string? newCode)> FindOrCreateAccount(string phone)
          {
               var account = await _context.SubscriberAccounts
                   .FirstOrDefaultAsync(a => a.Phone == phone);

               if (account != null)
               {
                    return (account, null);
               }

               account = new SubscriberAccount
               {
                    Phone = phone,
                    CreatedAt = DateTime.UtcNow
               };

               var code = IssueActivationCode(account);

               _context.SubscriberAccounts.Add(account);

               return (account, code);
          }

          private string IssueActivationCode(SubscriberAccount account)
          {
               var (code, hash) = _codeProtector.Generate();

               account.ActivationCodeHash = hash;
               account.ActivationCodeExpiresAt = DateTime.UtcNow.AddHours(ActivationCodeLifetimeHours);
               account.UpdatedAt = DateTime.UtcNow;

               return code;
          }

          private static ActivationCodeDto ToActivationCodeDto(string code, SubscriberAccount account)
          {
               return new ActivationCodeDto
               {
                    ActivationCode = code,
                    ExpiresAt = account.ActivationCodeExpiresAt!.Value
               };
          }

          private static SubscriberDto ToDto(
              Subscriber s,
              HashSet<int> accountsSharedWithOtherOwners)
          {
               return new SubscriberDto
               {
                    Id = s.Id,
                    FullName = s.FullName,
                    Email = s.Email ?? string.Empty,
                    Phone = s.Account?.Phone,
                    Address = s.Address,

                    BuildingId = s.BuildingId,
                    BuildingName = s.Building?.Name,

                    OwnerId = s.OwnerId,
                    OwnerName = s.Owner?.FullName,

                    GeneratorId = s.GeneratorId,
                    GeneratorName = s.Generator?.Name,
                    AmpereAllocation = s.AmpereAllocation,

                    IsActive = s.IsActive,
                    IsActivated = accountsSharedWithOtherOwners.Contains(s.AccountId)
                         ? null
                         : s.Account?.IsActivated ?? false,
                    CreatedAt = s.CreatedAt
               };
          }
     }
}
