using GeneratorManagement.API.Data;
using GeneratorManagement.API.DTOs.Generators;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Models;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Services.Implementations
{
     public class GeneratorService : IGeneratorService
     {
          private static readonly TimeSpan FutureDateTolerance = TimeSpan.FromDays(1);

          private readonly AppDbContext _context;

          public GeneratorService(AppDbContext context)
          {
               _context = context;
          }

          public async Task<List<GeneratorDto>> GetAll(int currentUserId, bool isAdmin)
          {
               return await ToDtos(VisibleGenerators(currentUserId, isAdmin)
                    .OrderBy(g => g.Name))
                   .ToListAsync();
          }

          public async Task<GeneratorDto?> GetById(int id, int currentUserId, bool isAdmin)
          {
               return await ToDtos(VisibleGenerators(currentUserId, isAdmin)
                    .Where(g => g.Id == id))
                   .FirstOrDefaultAsync();
          }

          public async Task<List<GeneratorOptionDto>> GetOptions(int currentUserId, bool isAdmin)
          {
               return await VisibleGenerators(currentUserId, isAdmin)
                   .Where(g => g.IsActive)
                   .OrderBy(g => g.Name)
                   .Select(g => new GeneratorOptionDto
                   {
                        Id = g.Id,
                        Name = g.Name,
                        OwnerId = g.OwnerId,
                        TotalAmpsAvailable = g.TotalAmpsAvailable,
                        PricePerAmpMonthly = g.PricePerAmpMonthly,
                        AmpsAllocated = g.Subscribers.Where(s => s.IsActive).Sum(s => s.AmpereAllocation)
                   })
                   .ToListAsync();
          }

          public async Task<(GeneratorDto? generator, string? error)> Create(
              CreateGeneratorDto dto,
              int currentUserId,
              bool isAdmin)
          {
               var ownerId = currentUserId;

               if (isAdmin)
               {
                    if (!dto.OwnerId.HasValue)
                    {
                         return (null, "An owner must be specified when an admin creates a generator.");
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

               var generator = new Generator
               {
                    Name = dto.Name,
                    OwnerId = ownerId,
                    BuildingId = dto.BuildingId,
                    BrandModel = dto.BrandModel,
                    ControllerModel = dto.ControllerModel,
                    CapacityKva = dto.CapacityKva,
                    PhaseType = dto.PhaseType,
                    TotalAmpsAvailable = dto.TotalAmpsAvailable,
                    PricePerAmpMonthly = dto.PricePerAmpMonthly,
                    Status = dto.Status,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
               };

               _context.Generators.Add(generator);

               await _context.SaveChangesAsync();

               return (await GetById(generator.Id, currentUserId, isAdmin)
                   ?? throw new Exception("Failed to create generator."), null);
          }

          public async Task<(GeneratorDto? generator, string? error)> Update(
              int id,
              UpdateGeneratorDto dto,
              int currentUserId,
              bool isAdmin)
          {
               var generator = await VisibleGenerators(currentUserId, isAdmin)
                   .FirstOrDefaultAsync(g => g.Id == id);

               if (generator == null)
               {
                    return (null, "Generator not found.");
               }

               if (dto.BuildingId.HasValue &&
                   !await _context.Buildings.AnyAsync(b => b.Id == dto.BuildingId.Value))
               {
                    return (null, "The selected building does not exist.");
               }

               await using var transaction = await _context.Database.BeginTransactionAsync();

               if (dto.TotalAmpsAvailable < generator.TotalAmpsAvailable)
               {
                    await _context.LockGeneratorAsync(id);

                    var allocated = await _context.AmpsAllocatedAsync(id);

                    if (dto.TotalAmpsAvailable < allocated)
                    {
                         return (null,
                              $"{allocated:0.##} A are already allocated to active subscribers on this generator. " +
                              "Reduce their allocations before lowering the total.");
                    }
               }

               generator.Name = dto.Name;
               generator.BuildingId = dto.BuildingId;
               generator.BrandModel = dto.BrandModel;
               generator.ControllerModel = dto.ControllerModel;
               generator.CapacityKva = dto.CapacityKva;
               generator.PhaseType = dto.PhaseType;
               generator.TotalAmpsAvailable = dto.TotalAmpsAvailable;
               generator.PricePerAmpMonthly = dto.PricePerAmpMonthly;
               generator.Status = dto.Status;
               generator.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();

               await transaction.CommitAsync();

               return (await GetById(id, currentUserId, isAdmin), null);
          }

          public async Task<GeneratorDto?> UpdateStatus(
              int id,
              bool isActive,
              int currentUserId,
              bool isAdmin)
          {
               var generator = await VisibleGenerators(currentUserId, isAdmin)
                   .FirstOrDefaultAsync(g => g.Id == id);

               if (generator == null)
               {
                    return null;
               }

               generator.IsActive = isActive;
               generator.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();

               return await GetById(id, currentUserId, isAdmin);
          }

          public async Task<string?> Delete(int id, int currentUserId, bool isAdmin)
          {
               var generator = await VisibleGenerators(currentUserId, isAdmin)
                   .Include(g => g.Subscribers)
                   .FirstOrDefaultAsync(g => g.Id == id);

               if (generator == null)
               {
                    return "Generator not found.";
               }

               if (await _context.Invoices.AnyAsync(i => i.GeneratorId == id))
               {
                    return "This generator has invoices, so it can't be deleted. Deactivate it instead.";
               }

               foreach (var subscriber in generator.Subscribers)
               {
                    subscriber.GeneratorId = null;
                    subscriber.AmpereAllocation = 0;
                    subscriber.UpdatedAt = DateTime.UtcNow;
               }

               _context.Generators.Remove(generator);

               await _context.SaveChangesAsync();

               return null;
          }

          public async Task<CapacitySummaryDto?> GetCapacitySummary(
              int generatorId,
              int currentUserId,
              bool isAdmin)
          {
               return await VisibleGenerators(currentUserId, isAdmin)
                   .Where(g => g.Id == generatorId)
                   .Select(g => new CapacitySummaryDto
                   {
                        GeneratorId = g.Id,
                        TotalAmpsAvailable = g.TotalAmpsAvailable,
                        AmpsAllocated = g.Subscribers.Where(s => s.IsActive).Sum(s => s.AmpereAllocation),
                        ActiveSubscriberCount = g.Subscribers.Count(s => s.IsActive)
                   })
                   .FirstOrDefaultAsync();
          }

          public async Task<(FuelLogDto? log, string? error)> AddFuelLog(
              int generatorId,
              CreateFuelLogDto dto,
              int currentUserId,
              bool isAdmin)
          {
               if (!await VisibleGenerators(currentUserId, isAdmin).AnyAsync(g => g.Id == generatorId))
               {
                    return (null, "Generator not found.");
               }

               var date = dto.Date ?? DateTime.UtcNow;

               if (date > DateTime.UtcNow + FutureDateTolerance)
               {
                    return (null, "The date can't be in the future.");
               }

               var log = new FuelLog
               {
                    GeneratorId = generatorId,
                    Date = date,
                    LitersAdded = dto.LitersAdded,
                    Cost = dto.Cost,
                    RecordedByUserId = currentUserId,
                    Notes = dto.Notes
               };

               _context.FuelLogs.Add(log);

               await _context.SaveChangesAsync();

               return (await ToFuelLogDtos(_context.FuelLogs.Where(f => f.Id == log.Id)).FirstAsync(), null);
          }

          public async Task<List<FuelLogDto>?> GetFuelLogs(
              int generatorId,
              int currentUserId,
              bool isAdmin)
          {
               if (!await VisibleGenerators(currentUserId, isAdmin).AnyAsync(g => g.Id == generatorId))
               {
                    return null;
               }

               return await ToFuelLogDtos(_context.FuelLogs
                    .Where(f => f.GeneratorId == generatorId)
                    .OrderByDescending(f => f.Date)
                    .ThenByDescending(f => f.Id))
                   .ToListAsync();
          }

          public async Task<(ReadingLogDto? log, string? error)> AddReadingLog(
              int generatorId,
              CreateReadingLogDto dto,
              int currentUserId,
              bool isAdmin)
          {
               if (!await VisibleGenerators(currentUserId, isAdmin).AnyAsync(g => g.Id == generatorId))
               {
                    return (null, "Generator not found.");
               }

               var date = dto.Date ?? DateTime.UtcNow;

               if (date > DateTime.UtcNow + FutureDateTolerance)
               {
                    return (null, "The date can't be in the future.");
               }

               var previousRunHours = await _context.ReadingLogs
                    .Where(r => r.GeneratorId == generatorId && r.Date <= date)
                    .OrderByDescending(r => r.Date)
                    .ThenByDescending(r => r.Id)
                    .Select(r => (decimal?)r.RunHours)
                    .FirstOrDefaultAsync();

               if (dto.RunHours < previousRunHours)
               {
                    return (null, $"Run hours can't be lower than the previous reading ({previousRunHours:0.#} h).");
               }

               var nextRunHours = await _context.ReadingLogs
                    .Where(r => r.GeneratorId == generatorId && r.Date > date)
                    .OrderBy(r => r.Date)
                    .ThenBy(r => r.Id)
                    .Select(r => (decimal?)r.RunHours)
                    .FirstOrDefaultAsync();

               if (dto.RunHours > nextRunHours)
               {
                    return (null, $"Run hours can't be higher than a later reading ({nextRunHours:0.#} h).");
               }

               var log = new ReadingLog
               {
                    GeneratorId = generatorId,
                    Date = date,
                    RunHours = dto.RunHours,
                    OilStatus = dto.OilStatus,
                    TempC = dto.TempC,
                    RecordedByUserId = currentUserId
               };

               _context.ReadingLogs.Add(log);

               await _context.SaveChangesAsync();

               return (await ToReadingLogDtos(_context.ReadingLogs.Where(r => r.Id == log.Id)).FirstAsync(), null);
          }

          public async Task<List<ReadingLogDto>?> GetReadingLogs(
              int generatorId,
              int currentUserId,
              bool isAdmin)
          {
               if (!await VisibleGenerators(currentUserId, isAdmin).AnyAsync(g => g.Id == generatorId))
               {
                    return null;
               }

               return await ToReadingLogDtos(_context.ReadingLogs
                    .Where(r => r.GeneratorId == generatorId)
                    .OrderByDescending(r => r.Date)
                    .ThenByDescending(r => r.Id))
                   .ToListAsync();
          }

          // A Technician works on their Owner's generators; the controller limits them to
          // reading and logging, so this only decides which rows they can reach.
          private IQueryable<Generator> VisibleGenerators(int currentUserId, bool isAdmin)
          {
               var employerIds = _context.TechnicianOwnerIds(currentUserId);

               return _context.Generators.Where(g =>
                    isAdmin || g.OwnerId == currentUserId || employerIds.Contains(g.OwnerId));
          }

          private static IQueryable<GeneratorDto> ToDtos(IQueryable<Generator> generators)
          {
               return generators.Select(g => new GeneratorDto
               {
                    Id = g.Id,
                    Name = g.Name,
                    OwnerId = g.OwnerId,
                    OwnerName = g.Owner != null ? g.Owner.FullName : null,
                    BuildingId = g.BuildingId,
                    BuildingName = g.Building != null ? g.Building.Name : null,
                    BrandModel = g.BrandModel,
                    ControllerModel = g.ControllerModel,
                    CapacityKva = g.CapacityKva,
                    PhaseType = g.PhaseType,
                    TotalAmpsAvailable = g.TotalAmpsAvailable,
                    PricePerAmpMonthly = g.PricePerAmpMonthly,
                    Status = g.Status,
                    IsActive = g.IsActive,
                    CreatedAt = g.CreatedAt,

                    SubscriberCount = g.Subscribers.Count(),
                    ActiveSubscriberCount = g.Subscribers.Count(s => s.IsActive),
                    AmpsAllocated = g.Subscribers.Where(s => s.IsActive).Sum(s => s.AmpereAllocation),

                    LatestFuelLog = g.FuelLogs
                         .OrderByDescending(f => f.Date)
                         .ThenByDescending(f => f.Id)
                         .Select(f => new FuelLogDto
                         {
                              Id = f.Id,
                              GeneratorId = f.GeneratorId,
                              Date = f.Date,
                              LitersAdded = f.LitersAdded,
                              Cost = f.Cost,
                              RecordedByUserId = f.RecordedByUserId,
                              RecordedByName = f.RecordedByUser != null ? f.RecordedByUser.FullName : null,
                              Notes = f.Notes
                         })
                         .FirstOrDefault(),

                    LatestReading = g.ReadingLogs
                         .OrderByDescending(r => r.Date)
                         .ThenByDescending(r => r.Id)
                         .Select(r => new ReadingLogDto
                         {
                              Id = r.Id,
                              GeneratorId = r.GeneratorId,
                              Date = r.Date,
                              RunHours = r.RunHours,
                              OilStatus = r.OilStatus,
                              TempC = r.TempC,
                              RecordedByUserId = r.RecordedByUserId,
                              RecordedByName = r.RecordedByUser != null ? r.RecordedByUser.FullName : null
                         })
                         .FirstOrDefault()
               });
          }

          private static IQueryable<FuelLogDto> ToFuelLogDtos(IQueryable<FuelLog> logs)
          {
               return logs.Select(f => new FuelLogDto
               {
                    Id = f.Id,
                    GeneratorId = f.GeneratorId,
                    Date = f.Date,
                    LitersAdded = f.LitersAdded,
                    Cost = f.Cost,
                    RecordedByUserId = f.RecordedByUserId,
                    RecordedByName = f.RecordedByUser != null ? f.RecordedByUser.FullName : null,
                    Notes = f.Notes
               });
          }

          private static IQueryable<ReadingLogDto> ToReadingLogDtos(IQueryable<ReadingLog> logs)
          {
               return logs.Select(r => new ReadingLogDto
               {
                    Id = r.Id,
                    GeneratorId = r.GeneratorId,
                    Date = r.Date,
                    RunHours = r.RunHours,
                    OilStatus = r.OilStatus,
                    TempC = r.TempC,
                    RecordedByUserId = r.RecordedByUserId,
                    RecordedByName = r.RecordedByUser != null ? r.RecordedByUser.FullName : null
               });
          }
     }
}
