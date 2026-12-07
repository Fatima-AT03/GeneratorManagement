using GeneratorManagement.API.Data;
using GeneratorManagement.API.DTOs.Maintenance;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Models;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Services.Implementations
{
     public class MaintenanceService : IMaintenanceService
     {
          private static readonly TimeSpan FutureDateTolerance = TimeSpan.FromDays(1);

          private static readonly (string Extension, string ContentType, byte[] Signature)[] DocumentSignatures =
          {
               (".jpg", "image/jpeg", new byte[] { 0xFF, 0xD8, 0xFF }),
               (".png", "image/png", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
               (".pdf", "application/pdf", new byte[] { 0x25, 0x50, 0x44, 0x46 })
          };

          private readonly AppDbContext _context;
          private readonly IWebHostEnvironment _environment;

          public MaintenanceService(AppDbContext context, IWebHostEnvironment environment)
          {
               _context = context;
               _environment = environment;
          }

          // ----------------------------------------------------------------- overview

          public async Task<MaintenanceOverviewDto> GetOverview(int currentUserId, bool isAdmin)
          {
               var now = DateTime.UtcNow;
               var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
               var yearStart = new DateTime(now.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);

               var generators = await VisibleGenerators(currentUserId, isAdmin)
                    .OrderBy(g => g.Name)
                    .Select(g => new GeneratorFacts
                    {
                         Id = g.Id,
                         Name = g.Name,
                         Status = g.Status,
                         LatestReadingDate = g.ReadingLogs
                              .OrderByDescending(r => r.Date).ThenByDescending(r => r.Id)
                              .Select(r => (DateTime?)r.Date).FirstOrDefault(),
                         LatestRunHours = g.ReadingLogs
                              .OrderByDescending(r => r.Date).ThenByDescending(r => r.Id)
                              .Select(r => (decimal?)r.RunHours).FirstOrDefault(),
                         OpenFaultCount = g.Faults.Count(f => f.Status != FaultStatuses.Resolved),
                         OpenJobCount = g.MaintenanceRecords.Count(r =>
                              r.Status == MaintenanceStatuses.Scheduled ||
                              r.Status == MaintenanceStatuses.InProgress),
                         CompletedJobCount = g.MaintenanceRecords.Count(r => r.Status == MaintenanceStatuses.Completed),
                         LastServiceDate = g.MaintenanceRecords
                              .Where(r => r.Status == MaintenanceStatuses.Completed)
                              .OrderByDescending(r => r.CompletedDate).ThenByDescending(r => r.Id)
                              .Select(r => r.CompletedDate).FirstOrDefault(),
                         LastServiceHours = g.MaintenanceRecords
                              .Where(r => r.Status == MaintenanceStatuses.Completed)
                              .OrderByDescending(r => r.CompletedDate).ThenByDescending(r => r.Id)
                              .Select(r => r.RunHoursAtService).FirstOrDefault()
                    })
                    .ToListAsync();

               var generatorIds = generators.Select(g => g.Id).ToList();

               var completedCosts = await CompletedCosts(generatorIds);

               var schedules = await ScheduleDtos(generatorIds, activeOnly: true).ToListAsync();

               foreach (var schedule in schedules)
               {
                    var generator = generators.FirstOrDefault(g => g.Id == schedule.GeneratorId);

                    ApplyDueState(schedule, generator?.LatestRunHours, now);
               }

               var jobCounts = await _context.MaintenanceRecords
                    .Where(r => generatorIds.Contains(r.GeneratorId))
                    .GroupBy(r => r.Status)
                    .Select(group => new { Status = group.Key, Count = group.Count() })
                    .ToListAsync();

               var overview = new MaintenanceOverviewDto
               {
                    OpenFaultCount = generators.Sum(g => g.OpenFaultCount),
                    OverdueCount = schedules.Count(s => s.DueState == MaintenanceDueStates.Overdue),
                    DueSoonCount = schedules.Count(s => s.DueState == MaintenanceDueStates.DueSoon),
                    ScheduledJobCount = jobCounts
                         .Where(j => j.Status == MaintenanceStatuses.Scheduled)
                         .Sum(j => j.Count),
                    InProgressJobCount = jobCounts
                         .Where(j => j.Status == MaintenanceStatuses.InProgress)
                         .Sum(j => j.Count),
                    CompletedThisMonthCount = completedCosts.Count(c => c.CompletedDate >= monthStart),
                    CostThisMonth = completedCosts
                         .Where(c => c.CompletedDate >= monthStart)
                         .Sum(c => c.Cost),
                    CostYearToDate = completedCosts
                         .Where(c => c.CompletedDate >= yearStart)
                         .Sum(c => c.Cost)
               };

               foreach (var generator in generators)
               {
                    overview.Generators.Add(BuildSummary(generator, schedules, completedCosts, now));
               }

               return overview;
          }

          public async Task<GeneratorMaintenanceSummaryDto?> GetGeneratorSummary(
              int generatorId,
              int currentUserId,
              bool isAdmin)
          {
               if (!await VisibleGenerators(currentUserId, isAdmin).AnyAsync(g => g.Id == generatorId))
               {
                    return null;
               }

               var overview = await GetOverview(currentUserId, isAdmin);

               return overview.Generators.FirstOrDefault(g => g.GeneratorId == generatorId);
          }

          public async Task<List<MaintenanceRecordDto>?> GetGeneratorHistory(
              int generatorId,
              int currentUserId,
              bool isAdmin)
          {
               if (!await VisibleGenerators(currentUserId, isAdmin).AnyAsync(g => g.Id == generatorId))
               {
                    return null;
               }

               return await ToRecordDtos(_context.MaintenanceRecords
                         .Where(r => r.GeneratorId == generatorId)
                         .OrderByDescending(r => r.CompletedDate ?? r.ScheduledDate)
                         .ThenByDescending(r => r.Id))
                    .ToListAsync();
          }

          // ---------------------------------------------------------------- schedules

          public async Task<List<MaintenanceScheduleDto>> GetSchedules(
              int? generatorId,
              int currentUserId,
              bool isAdmin)
          {
               var visible = VisibleGenerators(currentUserId, isAdmin);

               if (generatorId.HasValue)
               {
                    visible = visible.Where(g => g.Id == generatorId.Value);
               }

               var hours = await visible
                    .Select(g => new
                    {
                         g.Id,
                         RunHours = g.ReadingLogs
                              .OrderByDescending(r => r.Date).ThenByDescending(r => r.Id)
                              .Select(r => (decimal?)r.RunHours).FirstOrDefault()
                    })
                    .ToListAsync();

               var generatorIds = hours.Select(h => h.Id).ToList();

               var schedules = await ScheduleDtos(generatorIds, activeOnly: false).ToListAsync();

               var now = DateTime.UtcNow;

               foreach (var schedule in schedules)
               {
                    ApplyDueState(
                         schedule,
                         hours.FirstOrDefault(h => h.Id == schedule.GeneratorId)?.RunHours,
                         now);
               }

               return schedules;
          }

          public async Task<(MaintenanceScheduleDto? schedule, string? error)> CreateSchedule(
              CreateMaintenanceScheduleDto dto,
              int currentUserId,
              bool isAdmin)
          {
               if (!dto.IntervalHours.HasValue && !dto.IntervalDays.HasValue)
               {
                    return (null, "A schedule needs an interval in run hours, in days, or both.");
               }

               if (!await VisibleGenerators(currentUserId, isAdmin).AnyAsync(g => g.Id == dto.GeneratorId))
               {
                    return (null, "Generator not found.");
               }

               var duplicate = await _context.MaintenanceSchedules.AnyAsync(s =>
                    s.GeneratorId == dto.GeneratorId &&
                    s.Type == dto.Type &&
                    s.IsActive);

               if (duplicate)
               {
                    return (null, "This generator already has an active schedule of that type.");
               }

               var schedule = new MaintenanceSchedule
               {
                    GeneratorId = dto.GeneratorId,
                    Type = dto.Type,
                    Description = dto.Description,
                    IntervalHours = dto.IntervalHours,
                    IntervalDays = dto.IntervalDays,
                    LastServiceDate = dto.LastServiceDate,
                    LastServiceHours = dto.LastServiceHours,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
               };

               var currentHours = await CurrentRunHours(dto.GeneratorId);

               SeedNextDue(schedule, currentHours, DateTime.UtcNow);

               _context.MaintenanceSchedules.Add(schedule);

               await _context.SaveChangesAsync();

               return (await LoadSchedule(schedule.Id, currentHours), null);
          }

          public async Task<(MaintenanceScheduleDto? schedule, string? error)> UpdateSchedule(
              int id,
              UpdateMaintenanceScheduleDto dto,
              int currentUserId,
              bool isAdmin)
          {
               if (!dto.IntervalHours.HasValue && !dto.IntervalDays.HasValue)
               {
                    return (null, "A schedule needs an interval in run hours, in days, or both.");
               }

               var schedule = await VisibleSchedules(currentUserId, isAdmin)
                    .FirstOrDefaultAsync(s => s.Id == id);

               if (schedule == null)
               {
                    return (null, "Schedule not found.");
               }

               schedule.Type = dto.Type;
               schedule.Description = dto.Description;
               schedule.IntervalHours = dto.IntervalHours;
               schedule.IntervalDays = dto.IntervalDays;
               schedule.LastServiceDate = dto.LastServiceDate;
               schedule.LastServiceHours = dto.LastServiceHours;
               schedule.IsActive = dto.IsActive;
               schedule.UpdatedAt = DateTime.UtcNow;

               var currentHours = await CurrentRunHours(schedule.GeneratorId);

               SeedNextDue(schedule, currentHours, DateTime.UtcNow);

               await _context.SaveChangesAsync();

               return (await LoadSchedule(schedule.Id, currentHours), null);
          }

          public async Task<string?> DeleteSchedule(int id, int currentUserId, bool isAdmin)
          {
               var schedule = await VisibleSchedules(currentUserId, isAdmin)
                    .Include(s => s.Records)
                    .FirstOrDefaultAsync(s => s.Id == id);

               if (schedule == null)
               {
                    return "Schedule not found.";
               }

               // The FK is ClientSetNull, so the jobs raised from this schedule have to be
               // detached here rather than by the database.
               foreach (var record in schedule.Records)
               {
                    record.ScheduleId = null;
               }

               _context.MaintenanceSchedules.Remove(schedule);

               await _context.SaveChangesAsync();

               return null;
          }

          // ------------------------------------------------------------------ records

          public async Task<List<MaintenanceRecordDto>> GetRecords(
              int? generatorId,
              string? status,
              int? technicianUserId,
              int currentUserId,
              bool isAdmin)
          {
               var records = VisibleRecords(currentUserId, isAdmin);

               if (generatorId.HasValue)
               {
                    records = records.Where(r => r.GeneratorId == generatorId.Value);
               }

               if (!string.IsNullOrWhiteSpace(status))
               {
                    records = records.Where(r => r.Status == status);
               }

               if (technicianUserId.HasValue)
               {
                    records = records.Where(r => r.TechnicianUserId == technicianUserId.Value);
               }

               return await ToRecordDtos(records
                         .OrderByDescending(r => r.ScheduledDate)
                         .ThenByDescending(r => r.Id))
                    .ToListAsync();
          }

          public async Task<MaintenanceRecordDto?> GetRecordById(int id, int currentUserId, bool isAdmin)
          {
               return await ToRecordDtos(VisibleRecords(currentUserId, isAdmin).Where(r => r.Id == id))
                    .FirstOrDefaultAsync();
          }

          public async Task<(MaintenanceRecordDto? record, string? error)> CreateRecord(
              CreateMaintenanceRecordDto dto,
              int currentUserId,
              bool isAdmin)
          {
               var generator = await VisibleGenerators(currentUserId, isAdmin)
                    .Select(g => new { g.Id, g.OwnerId })
                    .FirstOrDefaultAsync(g => g.Id == dto.GeneratorId);

               if (generator == null)
               {
                    return (null, "Generator not found.");
               }

               if (dto.ScheduleId.HasValue &&
                   !await _context.MaintenanceSchedules.AnyAsync(s =>
                        s.Id == dto.ScheduleId.Value && s.GeneratorId == dto.GeneratorId))
               {
                    return (null, "The selected schedule does not belong to this generator.");
               }

               if (dto.FaultId.HasValue &&
                   !await _context.GeneratorFaults.AnyAsync(f =>
                        f.Id == dto.FaultId.Value && f.GeneratorId == dto.GeneratorId))
               {
                    return (null, "The selected fault does not belong to this generator.");
               }

               var technicianError = await ValidateTechnician(dto.TechnicianUserId, generator.OwnerId);

               if (technicianError != null)
               {
                    return (null, technicianError);
               }

               var scheduledDate = dto.ScheduledDate ?? DateTime.UtcNow;

               var record = new MaintenanceRecord
               {
                    GeneratorId = dto.GeneratorId,
                    ScheduleId = dto.ScheduleId,
                    FaultId = dto.FaultId,
                    Type = dto.Type,
                    Status = MaintenanceStatuses.Scheduled,
                    ScheduledDate = scheduledDate,
                    TechnicianUserId = dto.TechnicianUserId,
                    Description = dto.Description,
                    Notes = dto.Notes,
                    LaborCost = dto.LaborCost,
                    OtherCost = dto.OtherCost,
                    CreatedByUserId = currentUserId,
                    CreatedAt = DateTime.UtcNow
               };

               foreach (var part in dto.Parts)
               {
                    record.Parts.Add(new MaintenancePart
                    {
                         Category = part.Category,
                         Name = part.Name,
                         Quantity = part.Quantity,
                         UnitCost = part.UnitCost
                    });
               }

               _context.MaintenanceRecords.Add(record);

               await _context.SaveChangesAsync();

               return (await GetRecordById(record.Id, currentUserId, isAdmin), null);
          }

          public async Task<(MaintenanceRecordDto? record, string? error)> UpdateRecord(
              int id,
              UpdateMaintenanceRecordDto dto,
              int currentUserId,
              bool isAdmin)
          {
               var record = await VisibleRecords(currentUserId, isAdmin)
                    .Include(r => r.Parts)
                    .Include(r => r.Generator)
                    .FirstOrDefaultAsync(r => r.Id == id);

               if (record == null)
               {
                    return (null, "Maintenance job not found.");
               }

               if (dto.ScheduledDate > DateTime.UtcNow.AddYears(5))
               {
                    return (null, "The scheduled date is too far in the future.");
               }

               var technicianError = await ValidateTechnician(dto.TechnicianUserId, record.Generator!.OwnerId);

               if (technicianError != null)
               {
                    return (null, technicianError);
               }

               var wasCompleted = record.Status == MaintenanceStatuses.Completed;

               record.Type = dto.Type;
               record.Status = dto.Status;
               record.ScheduledDate = dto.ScheduledDate;
               record.TechnicianUserId = dto.TechnicianUserId;
               record.Description = dto.Description;
               record.Notes = dto.Notes;
               record.LaborCost = dto.LaborCost;
               record.OtherCost = dto.OtherCost;
               record.UpdatedAt = DateTime.UtcNow;

               if (dto.Status == MaintenanceStatuses.Completed && !wasCompleted)
               {
                    record.CompletedDate ??= DateTime.UtcNow;
               }
               else if (dto.Status != MaintenanceStatuses.Completed)
               {
                    record.CompletedDate = null;
               }

               _context.MaintenanceParts.RemoveRange(record.Parts);

               foreach (var part in dto.Parts)
               {
                    record.Parts.Add(new MaintenancePart
                    {
                         Category = part.Category,
                         Name = part.Name,
                         Quantity = part.Quantity,
                         UnitCost = part.UnitCost
                    });
               }

               await _context.SaveChangesAsync();

               return (await GetRecordById(record.Id, currentUserId, isAdmin), null);
          }

          public async Task<(MaintenanceRecordDto? record, string? error)> StartRecord(
              int id,
              int currentUserId,
              bool isAdmin)
          {
               var record = await VisibleRecords(currentUserId, isAdmin)
                    .FirstOrDefaultAsync(r => r.Id == id);

               if (record == null)
               {
                    return (null, "Maintenance job not found.");
               }

               if (record.Status != MaintenanceStatuses.Scheduled)
               {
                    return (null, "Only a scheduled job can be started.");
               }

               record.Status = MaintenanceStatuses.InProgress;
               record.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();

               return (await GetRecordById(record.Id, currentUserId, isAdmin), null);
          }

          public async Task<(MaintenanceRecordDto? record, string? error)> CompleteRecord(
              int id,
              CompleteMaintenanceRecordDto dto,
              int currentUserId,
              bool isAdmin)
          {
               var record = await VisibleRecords(currentUserId, isAdmin)
                    .Include(r => r.Schedule)
                    .Include(r => r.Fault)
                    .FirstOrDefaultAsync(r => r.Id == id);

               if (record == null)
               {
                    return (null, "Maintenance job not found.");
               }

               if (record.Status == MaintenanceStatuses.Completed)
               {
                    return (null, "This job is already completed.");
               }

               if (record.Status == MaintenanceStatuses.Cancelled)
               {
                    return (null, "A cancelled job can't be completed. Reopen it first.");
               }

               var completedDate = dto.CompletedDate ?? DateTime.UtcNow;

               if (completedDate > DateTime.UtcNow + FutureDateTolerance)
               {
                    return (null, "The completion date can't be in the future.");
               }

               var runHours = dto.RunHoursAtService ?? await CurrentRunHours(record.GeneratorId);

               record.Status = MaintenanceStatuses.Completed;
               record.CompletedDate = completedDate;
               record.RunHoursAtService = runHours;
               record.UpdatedAt = DateTime.UtcNow;

               if (!string.IsNullOrWhiteSpace(dto.Notes))
               {
                    record.Notes = dto.Notes;
               }

               if (record.Schedule != null)
               {
                    RollSchedule(record.Schedule, completedDate, runHours);
               }

               if (record.Fault != null && record.Fault.Status != FaultStatuses.Resolved)
               {
                    record.Fault.Status = FaultStatuses.Resolved;
                    record.Fault.ResolvedAt = completedDate;
               }

               await _context.SaveChangesAsync();

               return (await GetRecordById(record.Id, currentUserId, isAdmin), null);
          }

          public async Task<(MaintenanceRecordDto? record, string? error)> AssignTechnician(
              int id,
              int? technicianUserId,
              int currentUserId,
              bool isAdmin)
          {
               var record = await VisibleRecords(currentUserId, isAdmin)
                    .Include(r => r.Generator)
                    .FirstOrDefaultAsync(r => r.Id == id);

               if (record == null)
               {
                    return (null, "Maintenance job not found.");
               }

               var technicianError = await ValidateTechnician(technicianUserId, record.Generator!.OwnerId);

               if (technicianError != null)
               {
                    return (null, technicianError);
               }

               record.TechnicianUserId = technicianUserId;
               record.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();

               return (await GetRecordById(record.Id, currentUserId, isAdmin), null);
          }

          public async Task<string?> DeleteRecord(int id, int currentUserId, bool isAdmin)
          {
               var record = await VisibleRecords(currentUserId, isAdmin)
                    .Include(r => r.Documents)
                    .FirstOrDefaultAsync(r => r.Id == id);

               if (record == null)
               {
                    return "Maintenance job not found.";
               }

               if (record.Status == MaintenanceStatuses.Completed)
               {
                    return "A completed job can't be deleted. Cancel it instead so the history stays intact.";
               }

               foreach (var document in record.Documents)
               {
                    DeleteDocumentFile(document.FileUrl);
               }

               _context.MaintenanceRecords.Remove(record);

               await _context.SaveChangesAsync();

               return null;
          }

          // ---------------------------------------------------------------- documents

          public async Task<(MaintenanceDocumentDto? document, string? error)> AddDocument(
              int recordId,
              string documentType,
              IFormFile file,
              int currentUserId,
              bool isAdmin)
          {
               if (documentType != MaintenanceDocumentTypes.Invoice &&
                   documentType != MaintenanceDocumentTypes.ServiceReport &&
                   documentType != MaintenanceDocumentTypes.Photo)
               {
                    return (null, "Document type must be Invoice, ServiceReport, or Photo.");
               }

               if (file == null || file.Length == 0)
               {
                    return (null, "No file was uploaded.");
               }

               if (file.Length > MaintenanceThresholds.MaxDocumentBytes)
               {
                    return (null, "File must be 5MB or smaller.");
               }

               if (!await VisibleRecords(currentUserId, isAdmin).AnyAsync(r => r.Id == recordId))
               {
                    return (null, "Maintenance job not found.");
               }

               var detected = await DetectDocumentType(file);

               if (detected == null)
               {
                    return (null, "Only JPG, PNG, or PDF files are allowed.");
               }

               var (extension, contentType) = detected.Value;

               var recordDir = Path.Combine(_environment.WebRootPath, "maintenance", recordId.ToString());

               Directory.CreateDirectory(recordDir);

               var storedName = $"{Guid.NewGuid():N}{extension}";

               await using (var stream = new FileStream(Path.Combine(recordDir, storedName), FileMode.Create))
               {
                    await file.CopyToAsync(stream);
               }

               var document = new MaintenanceDocument
               {
                    MaintenanceRecordId = recordId,
                    DocumentType = documentType,
                    FileName = Path.GetFileName(file.FileName),
                    FileUrl = $"/maintenance/{recordId}/{storedName}",
                    ContentType = contentType,
                    SizeBytes = file.Length,
                    UploadedByUserId = currentUserId,
                    UploadedAt = DateTime.UtcNow
               };

               _context.MaintenanceDocuments.Add(document);

               await _context.SaveChangesAsync();

               return (await _context.MaintenanceDocuments
                    .Where(d => d.Id == document.Id)
                    .Select(d => new MaintenanceDocumentDto
                    {
                         Id = d.Id,
                         MaintenanceRecordId = d.MaintenanceRecordId,
                         DocumentType = d.DocumentType,
                         FileName = d.FileName,
                         FileUrl = d.FileUrl,
                         ContentType = d.ContentType,
                         SizeBytes = d.SizeBytes,
                         UploadedByUserId = d.UploadedByUserId,
                         UploadedByName = d.UploadedByUser != null ? d.UploadedByUser.FullName : null,
                         UploadedAt = d.UploadedAt
                    })
                    .FirstAsync(), null);
          }

          public async Task<string?> DeleteDocument(
              int recordId,
              int documentId,
              int currentUserId,
              bool isAdmin)
          {
               if (!await VisibleRecords(currentUserId, isAdmin).AnyAsync(r => r.Id == recordId))
               {
                    return "Maintenance job not found.";
               }

               var document = await _context.MaintenanceDocuments
                    .FirstOrDefaultAsync(d => d.Id == documentId && d.MaintenanceRecordId == recordId);

               if (document == null)
               {
                    return "Document not found.";
               }

               DeleteDocumentFile(document.FileUrl);

               _context.MaintenanceDocuments.Remove(document);

               await _context.SaveChangesAsync();

               return null;
          }

          // ------------------------------------------------------------------- faults

          public async Task<List<GeneratorFaultDto>> GetFaults(
              int? generatorId,
              string? status,
              int currentUserId,
              bool isAdmin)
          {
               var faults = VisibleFaults(currentUserId, isAdmin);

               if (generatorId.HasValue)
               {
                    faults = faults.Where(f => f.GeneratorId == generatorId.Value);
               }

               if (!string.IsNullOrWhiteSpace(status))
               {
                    faults = faults.Where(f => f.Status == status);
               }

               return await ToFaultDtos(faults
                         .OrderByDescending(f => f.DetectedAt)
                         .ThenByDescending(f => f.Id))
                    .ToListAsync();
          }

          public async Task<(GeneratorFaultDto? fault, string? error)> CreateFault(
              CreateGeneratorFaultDto dto,
              int currentUserId,
              bool isAdmin)
          {
               if (!await VisibleGenerators(currentUserId, isAdmin).AnyAsync(g => g.Id == dto.GeneratorId))
               {
                    return (null, "Generator not found.");
               }

               var detectedAt = dto.DetectedAt ?? DateTime.UtcNow;

               if (detectedAt > DateTime.UtcNow + FutureDateTolerance)
               {
                    return (null, "The detection time can't be in the future.");
               }

               var fault = new GeneratorFault
               {
                    GeneratorId = dto.GeneratorId,
                    Code = dto.Code,
                    Description = dto.Description,
                    Severity = dto.Severity,
                    Status = FaultStatuses.Open,
                    DetectedAt = detectedAt,
                    Notes = dto.Notes,
                    ReportedByUserId = currentUserId
               };

               _context.GeneratorFaults.Add(fault);

               await _context.SaveChangesAsync();

               return (await ToFaultDtos(_context.GeneratorFaults.Where(f => f.Id == fault.Id)).FirstAsync(), null);
          }

          public async Task<(GeneratorFaultDto? fault, string? error)> UpdateFaultStatus(
              int id,
              UpdateFaultStatusDto dto,
              int currentUserId,
              bool isAdmin)
          {
               var fault = await VisibleFaults(currentUserId, isAdmin).FirstOrDefaultAsync(f => f.Id == id);

               if (fault == null)
               {
                    return (null, "Fault not found.");
               }

               fault.Status = dto.Status;

               if (!string.IsNullOrWhiteSpace(dto.Notes))
               {
                    fault.Notes = dto.Notes;
               }

               fault.AcknowledgedAt = dto.Status == FaultStatuses.Open
                    ? null
                    : fault.AcknowledgedAt ?? DateTime.UtcNow;

               fault.ResolvedAt = dto.Status == FaultStatuses.Resolved
                    ? fault.ResolvedAt ?? DateTime.UtcNow
                    : null;

               await _context.SaveChangesAsync();

               return (await ToFaultDtos(_context.GeneratorFaults.Where(f => f.Id == fault.Id)).FirstAsync(), null);
          }

          public async Task<string?> DeleteFault(int id, int currentUserId, bool isAdmin)
          {
               var fault = await VisibleFaults(currentUserId, isAdmin)
                    .Include(f => f.Records)
                    .FirstOrDefaultAsync(f => f.Id == id);

               if (fault == null)
               {
                    return "Fault not found.";
               }

               // ClientSetNull again: detach the jobs raised from this fault before removing it.
               foreach (var record in fault.Records)
               {
                    record.FaultId = null;
               }

               _context.GeneratorFaults.Remove(fault);

               await _context.SaveChangesAsync();

               return null;
          }

          // -------------------------------------------------------------- technicians

          public async Task<List<TechnicianWorkloadDto>> GetTechnicians(int currentUserId, bool isAdmin)
          {
               var now = DateTime.UtcNow;
               var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

               var technicians = _context.Users.Where(u =>
                    u.Role!.Name == StaffRoles.Technician &&
                    (isAdmin || u.OwnerId == currentUserId));

               return await technicians
                    .OrderBy(u => u.FullName)
                    .Select(u => new TechnicianWorkloadDto
                    {
                         TechnicianUserId = u.Id,
                         FullName = u.FullName,
                         Email = u.Email,
                         IsActive = u.IsActive,

                         CurrentAssignments = _context.MaintenanceRecords.Count(r =>
                              r.TechnicianUserId == u.Id &&
                              (r.Status == MaintenanceStatuses.Scheduled ||
                               r.Status == MaintenanceStatuses.InProgress)),

                         OverdueAssignments = _context.MaintenanceRecords.Count(r =>
                              r.TechnicianUserId == u.Id &&
                              r.ScheduledDate < now &&
                              (r.Status == MaintenanceStatuses.Scheduled ||
                               r.Status == MaintenanceStatuses.InProgress)),

                         CompletedJobs = _context.MaintenanceRecords.Count(r =>
                              r.TechnicianUserId == u.Id &&
                              r.Status == MaintenanceStatuses.Completed),

                         CompletedThisMonth = _context.MaintenanceRecords.Count(r =>
                              r.TechnicianUserId == u.Id &&
                              r.Status == MaintenanceStatuses.Completed &&
                              r.CompletedDate >= monthStart),

                         LastCompletedDate = _context.MaintenanceRecords
                              .Where(r => r.TechnicianUserId == u.Id && r.Status == MaintenanceStatuses.Completed)
                              .OrderByDescending(r => r.CompletedDate)
                              .Select(r => r.CompletedDate)
                              .FirstOrDefault()
                    })
                    .ToListAsync();
          }

          // -------------------------------------------------------------------- costs

          public async Task<MaintenanceCostSummaryDto> GetCostSummary(
              int? generatorId,
              DateTime? from,
              DateTime? to,
              int currentUserId,
              bool isAdmin,
              int? ownerId = null)
          {
               var now = DateTime.UtcNow;

               var start = from ?? new DateTime(now.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
               var end = to ?? now;

               var records = VisibleRecords(currentUserId, isAdmin)
                    .Where(r =>
                         r.Status == MaintenanceStatuses.Completed &&
                         r.CompletedDate >= start &&
                         r.CompletedDate <= end);

               // Lets an admin narrow the cross-owner totals to one owner (the Reports drill-down).
               if (ownerId.HasValue)
               {
                    records = records.Where(r => r.Generator!.OwnerId == ownerId.Value);
               }

               if (generatorId.HasValue)
               {
                    records = records.Where(r => r.GeneratorId == generatorId.Value);
               }

               var rows = await records
                    .Select(r => new
                    {
                         r.Id,
                         r.Type,
                         r.LaborCost,
                         r.OtherCost,
                         PartsCost = r.Parts.Sum(p => p.Quantity * p.UnitCost)
                    })
                    .ToListAsync();

               var recordIds = rows.Select(r => r.Id).ToList();

               var partRows = await _context.MaintenanceParts
                    .Where(p => recordIds.Contains(p.MaintenanceRecordId))
                    .GroupBy(p => p.Category)
                    .Select(group => new MaintenanceCostByPartCategoryDto
                    {
                         Category = group.Key,
                         Quantity = group.Sum(p => p.Quantity),
                         TotalCost = group.Sum(p => p.Quantity * p.UnitCost)
                    })
                    .ToListAsync();

               return new MaintenanceCostSummaryDto
               {
                    GeneratorId = generatorId,
                    From = start,
                    To = end,
                    JobCount = rows.Count,
                    PartsCost = rows.Sum(r => r.PartsCost),
                    LaborCost = rows.Sum(r => r.LaborCost),
                    OtherCost = rows.Sum(r => r.OtherCost),

                    ByType = rows
                         .GroupBy(r => r.Type)
                         .Select(group => new MaintenanceCostByTypeDto
                         {
                              Type = group.Key,
                              JobCount = group.Count(),
                              TotalCost = group.Sum(r => r.PartsCost + r.LaborCost + r.OtherCost)
                         })
                         .OrderByDescending(t => t.TotalCost)
                         .ToList(),

                    ByPartCategory = partRows
                         .OrderByDescending(p => p.TotalCost)
                         .ToList()
               };
          }

          // ------------------------------------------------------------------ scoping

          // A Technician works on their Owner's generators. The controller decides which
          // actions a Technician may take; these only decide which rows they can reach.
          private IQueryable<Generator> VisibleGenerators(int currentUserId, bool isAdmin)
          {
               var employerIds = _context.TechnicianOwnerIds(currentUserId);

               return _context.Generators.Where(g =>
                    isAdmin || g.OwnerId == currentUserId || employerIds.Contains(g.OwnerId));
          }

          private IQueryable<MaintenanceSchedule> VisibleSchedules(int currentUserId, bool isAdmin)
          {
               var employerIds = _context.TechnicianOwnerIds(currentUserId);

               return _context.MaintenanceSchedules.Where(s =>
                    isAdmin ||
                    s.Generator!.OwnerId == currentUserId ||
                    employerIds.Contains(s.Generator!.OwnerId));
          }

          // A Technician sees only the jobs assigned to them, not every job on the fleet.
          private IQueryable<MaintenanceRecord> VisibleRecords(int currentUserId, bool isAdmin)
          {
               var employerIds = _context.TechnicianOwnerIds(currentUserId);

               return _context.MaintenanceRecords.Where(r =>
                    isAdmin ||
                    r.Generator!.OwnerId == currentUserId ||
                    (r.TechnicianUserId == currentUserId && employerIds.Contains(r.Generator!.OwnerId)));
          }

          private IQueryable<GeneratorFault> VisibleFaults(int currentUserId, bool isAdmin)
          {
               var employerIds = _context.TechnicianOwnerIds(currentUserId);

               return _context.GeneratorFaults.Where(f =>
                    isAdmin ||
                    f.Generator!.OwnerId == currentUserId ||
                    employerIds.Contains(f.Generator!.OwnerId));
          }

          // ------------------------------------------------------------------ helpers

          private async Task<decimal?> CurrentRunHours(int generatorId)
          {
               return await _context.ReadingLogs
                    .Where(r => r.GeneratorId == generatorId)
                    .OrderByDescending(r => r.Date)
                    .ThenByDescending(r => r.Id)
                    .Select(r => (decimal?)r.RunHours)
                    .FirstOrDefaultAsync();
          }

          private async Task<string?> ValidateTechnician(int? technicianUserId, int generatorOwnerId)
          {
               if (!technicianUserId.HasValue)
               {
                    return null;
               }

               var isValid = await _context.Users.AnyAsync(u =>
                    u.Id == technicianUserId.Value &&
                    u.IsActive &&
                    u.Role!.Name == StaffRoles.Technician &&
                    u.OwnerId == generatorOwnerId);

               return isValid
                    ? null
                    : "The selected technician is not an active technician for this generator's owner.";
          }

          private async Task<List<CompletedCost>> CompletedCosts(List<int> generatorIds)
          {
               return await _context.MaintenanceRecords
                    .Where(r => generatorIds.Contains(r.GeneratorId) && r.Status == MaintenanceStatuses.Completed)
                    .Select(r => new CompletedCost
                    {
                         GeneratorId = r.GeneratorId,
                         CompletedDate = r.CompletedDate,
                         Cost = r.LaborCost + r.OtherCost + r.Parts.Sum(p => p.Quantity * p.UnitCost)
                    })
                    .ToListAsync();
          }

          private async Task<MaintenanceScheduleDto?> LoadSchedule(int scheduleId, decimal? currentRunHours)
          {
               var schedule = await ScheduleDtos(null, activeOnly: false)
                    .FirstOrDefaultAsync(s => s.Id == scheduleId);

               if (schedule != null)
               {
                    ApplyDueState(schedule, currentRunHours, DateTime.UtcNow);
               }

               return schedule;
          }

          private IQueryable<MaintenanceScheduleDto> ScheduleDtos(List<int>? generatorIds, bool activeOnly)
          {
               var schedules = _context.MaintenanceSchedules.AsQueryable();

               if (generatorIds != null)
               {
                    schedules = schedules.Where(s => generatorIds.Contains(s.GeneratorId));
               }

               if (activeOnly)
               {
                    schedules = schedules.Where(s => s.IsActive);
               }

               return schedules
                    .OrderBy(s => s.GeneratorId)
                    .ThenBy(s => s.Type)
                    .Select(s => new MaintenanceScheduleDto
                    {
                         Id = s.Id,
                         GeneratorId = s.GeneratorId,
                         GeneratorName = s.Generator != null ? s.Generator.Name : null,
                         Type = s.Type,
                         Description = s.Description,
                         IntervalHours = s.IntervalHours,
                         IntervalDays = s.IntervalDays,
                         LastServiceDate = s.LastServiceDate,
                         LastServiceHours = s.LastServiceHours,
                         NextDueDate = s.NextDueDate,
                         NextDueHours = s.NextDueHours,
                         IsActive = s.IsActive
                    });
          }

          private static IQueryable<MaintenanceRecordDto> ToRecordDtos(IQueryable<MaintenanceRecord> records)
          {
               return records.Select(r => new MaintenanceRecordDto
               {
                    Id = r.Id,
                    GeneratorId = r.GeneratorId,
                    GeneratorName = r.Generator != null ? r.Generator.Name : null,
                    ScheduleId = r.ScheduleId,
                    FaultId = r.FaultId,
                    FaultCode = r.Fault != null ? r.Fault.Code : null,
                    Type = r.Type,
                    Status = r.Status,
                    ScheduledDate = r.ScheduledDate,
                    CompletedDate = r.CompletedDate,
                    TechnicianUserId = r.TechnicianUserId,
                    TechnicianName = r.TechnicianUser != null ? r.TechnicianUser.FullName : null,
                    Description = r.Description,
                    Notes = r.Notes,
                    RunHoursAtService = r.RunHoursAtService,
                    LaborCost = r.LaborCost,
                    OtherCost = r.OtherCost,
                    PartsCost = r.Parts.Sum(p => p.Quantity * p.UnitCost),
                    CreatedByUserId = r.CreatedByUserId,
                    CreatedByName = r.CreatedByUser != null ? r.CreatedByUser.FullName : null,
                    CreatedAt = r.CreatedAt,

                    Parts = r.Parts
                         .OrderBy(p => p.Id)
                         .Select(p => new MaintenancePartDto
                         {
                              Id = p.Id,
                              MaintenanceRecordId = p.MaintenanceRecordId,
                              Category = p.Category,
                              Name = p.Name,
                              Quantity = p.Quantity,
                              UnitCost = p.UnitCost
                         })
                         .ToList(),

                    Documents = r.Documents
                         .OrderByDescending(d => d.UploadedAt)
                         .Select(d => new MaintenanceDocumentDto
                         {
                              Id = d.Id,
                              MaintenanceRecordId = d.MaintenanceRecordId,
                              DocumentType = d.DocumentType,
                              FileName = d.FileName,
                              FileUrl = d.FileUrl,
                              ContentType = d.ContentType,
                              SizeBytes = d.SizeBytes,
                              UploadedByUserId = d.UploadedByUserId,
                              UploadedByName = d.UploadedByUser != null ? d.UploadedByUser.FullName : null,
                              UploadedAt = d.UploadedAt
                         })
                         .ToList()
               });
          }

          private static IQueryable<GeneratorFaultDto> ToFaultDtos(IQueryable<GeneratorFault> faults)
          {
               return faults.Select(f => new GeneratorFaultDto
               {
                    Id = f.Id,
                    GeneratorId = f.GeneratorId,
                    GeneratorName = f.Generator != null ? f.Generator.Name : null,
                    Code = f.Code,
                    Description = f.Description,
                    Severity = f.Severity,
                    Status = f.Status,
                    DetectedAt = f.DetectedAt,
                    AcknowledgedAt = f.AcknowledgedAt,
                    ResolvedAt = f.ResolvedAt,
                    Notes = f.Notes,
                    ReportedByUserId = f.ReportedByUserId,
                    ReportedByName = f.ReportedByUser != null ? f.ReportedByUser.FullName : null,
                    RecordCount = f.Records.Count()
               });
          }

          private static GeneratorMaintenanceSummaryDto BuildSummary(
              GeneratorFacts generator,
              List<MaintenanceScheduleDto> allSchedules,
              List<CompletedCost> allCosts,
              DateTime now)
          {
               var schedules = allSchedules.Where(s => s.GeneratorId == generator.Id).ToList();

               var summary = new GeneratorMaintenanceSummaryDto
               {
                    GeneratorId = generator.Id,
                    GeneratorName = generator.Name,
                    GeneratorStatus = generator.Status,
                    TotalRunHours = generator.LatestRunHours,
                    LastReadingDate = generator.LatestReadingDate,
                    LastServiceDate = generator.LastServiceDate,
                    LastServiceHours = generator.LastServiceHours,
                    OpenFaultCount = generator.OpenFaultCount,
                    OpenJobCount = generator.OpenJobCount,
                    CompletedJobCount = generator.CompletedJobCount,
                    TotalMaintenanceCost = allCosts.Where(c => c.GeneratorId == generator.Id).Sum(c => c.Cost),
                    OverdueScheduleCount = schedules.Count(s => s.DueState == MaintenanceDueStates.Overdue),
                    DueSoonScheduleCount = schedules.Count(s => s.DueState == MaintenanceDueStates.DueSoon)
               };

               if (generator.LatestRunHours.HasValue && generator.LastServiceHours.HasValue)
               {
                    summary.HoursSinceLastService =
                         generator.LatestRunHours.Value - generator.LastServiceHours.Value;
               }

               var dueDates = schedules.Where(s => s.NextDueDate.HasValue).Select(s => s.NextDueDate!.Value).ToList();

               if (dueDates.Count > 0)
               {
                    summary.NextServiceDate = dueDates.Min();
                    summary.DaysUntilNextService =
                         (int)Math.Floor((summary.NextServiceDate.Value.Date - now.Date).TotalDays);
               }

               var dueHours = schedules.Where(s => s.NextDueHours.HasValue).Select(s => s.NextDueHours!.Value).ToList();

               if (dueHours.Count > 0)
               {
                    summary.NextServiceHours = dueHours.Min();

                    if (generator.LatestRunHours.HasValue)
                    {
                         summary.HoursUntilNextService =
                              summary.NextServiceHours.Value - generator.LatestRunHours.Value;
                    }
               }

               summary.DueState =
                    summary.OverdueScheduleCount > 0 ? MaintenanceDueStates.Overdue :
                    summary.DueSoonScheduleCount > 0 ? MaintenanceDueStates.DueSoon :
                    MaintenanceDueStates.Ok;

               return summary;
          }

          /// <summary>Fills in the derived hour/day counters and the Ok / DueSoon / Overdue verdict.</summary>
          private static void ApplyDueState(
              MaintenanceScheduleDto schedule,
              decimal? currentRunHours,
              DateTime now)
          {
               schedule.CurrentRunHours = currentRunHours;

               if (currentRunHours.HasValue && schedule.LastServiceHours.HasValue)
               {
                    schedule.HoursSinceLastService = currentRunHours.Value - schedule.LastServiceHours.Value;
               }

               if (currentRunHours.HasValue && schedule.NextDueHours.HasValue)
               {
                    schedule.HoursUntilDue = schedule.NextDueHours.Value - currentRunHours.Value;
               }

               if (schedule.NextDueDate.HasValue)
               {
                    schedule.DaysUntilDue = (int)Math.Floor((schedule.NextDueDate.Value.Date - now.Date).TotalDays);
               }

               if (!schedule.IsActive)
               {
                    schedule.DueState = MaintenanceDueStates.Ok;
                    return;
               }

               var overdue =
                    (schedule.HoursUntilDue.HasValue && schedule.HoursUntilDue.Value <= 0) ||
                    (schedule.DaysUntilDue.HasValue && schedule.DaysUntilDue.Value < 0);

               var dueSoon =
                    (schedule.HoursUntilDue.HasValue &&
                     schedule.HoursUntilDue.Value <= MaintenanceThresholds.DueSoonHours) ||
                    (schedule.DaysUntilDue.HasValue &&
                     schedule.DaysUntilDue.Value <= MaintenanceThresholds.DueSoonDays);

               schedule.DueState =
                    overdue ? MaintenanceDueStates.Overdue :
                    dueSoon ? MaintenanceDueStates.DueSoon :
                    MaintenanceDueStates.Ok;
          }

          /// <summary>Recomputes NextDueDate / NextDueHours from the last service and the intervals.</summary>
          private static void SeedNextDue(MaintenanceSchedule schedule, decimal? currentRunHours, DateTime now)
          {
               var baseDate = schedule.LastServiceDate ?? now;

               schedule.NextDueDate = schedule.IntervalDays.HasValue
                    ? baseDate.AddDays(schedule.IntervalDays.Value)
                    : null;

               var baseHours = schedule.LastServiceHours ?? currentRunHours;

               schedule.NextDueHours = schedule.IntervalHours.HasValue && baseHours.HasValue
                    ? baseHours.Value + schedule.IntervalHours.Value
                    : null;
          }

          /// <summary>Moves a schedule on to its next service after a job against it is completed.</summary>
          private static void RollSchedule(
              MaintenanceSchedule schedule,
              DateTime completedDate,
              decimal? runHours)
          {
               schedule.LastServiceDate = completedDate;

               if (runHours.HasValue)
               {
                    schedule.LastServiceHours = runHours;
               }

               schedule.NextDueDate = schedule.IntervalDays.HasValue
                    ? completedDate.AddDays(schedule.IntervalDays.Value)
                    : null;

               schedule.NextDueHours = schedule.IntervalHours.HasValue && schedule.LastServiceHours.HasValue
                    ? schedule.LastServiceHours.Value + schedule.IntervalHours.Value
                    : null;

               schedule.UpdatedAt = DateTime.UtcNow;
          }

          private static async Task<(string Extension, string ContentType)?> DetectDocumentType(IFormFile file)
          {
               var buffer = new byte[8];

               await using var stream = file.OpenReadStream();

               var bytesRead = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length));

               foreach (var (extension, contentType, signature) in DocumentSignatures)
               {
                    if (bytesRead >= signature.Length &&
                        buffer.AsSpan(0, signature.Length).SequenceEqual(signature))
                    {
                         return (extension, contentType);
                    }
               }

               return null;
          }

          private void DeleteDocumentFile(string fileUrl)
          {
               if (string.IsNullOrWhiteSpace(fileUrl))
               {
                    return;
               }

               var relative = fileUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
               var path = Path.Combine(_environment.WebRootPath, relative);

               if (File.Exists(path))
               {
                    File.Delete(path);
               }
          }

          private class GeneratorFacts
          {
               public int Id { get; set; }

               public string Name { get; set; } = string.Empty;

               public string Status { get; set; } = string.Empty;

               public DateTime? LatestReadingDate { get; set; }

               public decimal? LatestRunHours { get; set; }

               public int OpenFaultCount { get; set; }

               public int OpenJobCount { get; set; }

               public int CompletedJobCount { get; set; }

               public DateTime? LastServiceDate { get; set; }

               public decimal? LastServiceHours { get; set; }
          }

          private class CompletedCost
          {
               public int GeneratorId { get; set; }

               public DateTime? CompletedDate { get; set; }

               public decimal Cost { get; set; }
          }
     }
}
