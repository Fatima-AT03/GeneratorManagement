using GeneratorManagement.API.DTOs.Maintenance;

namespace GeneratorManagement.API.Services.Interfaces
{
     public interface IMaintenanceService
     {
          Task<MaintenanceOverviewDto> GetOverview(int currentUserId, bool isAdmin);

          Task<GeneratorMaintenanceSummaryDto?> GetGeneratorSummary(int generatorId, int currentUserId, bool isAdmin);

          Task<List<MaintenanceRecordDto>?> GetGeneratorHistory(int generatorId, int currentUserId, bool isAdmin);

          Task<List<MaintenanceScheduleDto>> GetSchedules(int? generatorId, int currentUserId, bool isAdmin);

          Task<(MaintenanceScheduleDto? schedule, string? error)> CreateSchedule(CreateMaintenanceScheduleDto dto, int currentUserId, bool isAdmin);

          Task<(MaintenanceScheduleDto? schedule, string? error)> UpdateSchedule(int id, UpdateMaintenanceScheduleDto dto, int currentUserId, bool isAdmin);

          Task<string?> DeleteSchedule(int id, int currentUserId, bool isAdmin);

          Task<List<MaintenanceRecordDto>> GetRecords(int? generatorId, string? status, int? technicianUserId, int currentUserId, bool isAdmin);

          Task<MaintenanceRecordDto?> GetRecordById(int id, int currentUserId, bool isAdmin);

          Task<(MaintenanceRecordDto? record, string? error)> CreateRecord(CreateMaintenanceRecordDto dto, int currentUserId, bool isAdmin);

          Task<(MaintenanceRecordDto? record, string? error)> UpdateRecord(int id, UpdateMaintenanceRecordDto dto, int currentUserId, bool isAdmin);

          Task<(MaintenanceRecordDto? record, string? error)> StartRecord(int id, int currentUserId, bool isAdmin);

          Task<(MaintenanceRecordDto? record, string? error)> CompleteRecord(int id, CompleteMaintenanceRecordDto dto, int currentUserId, bool isAdmin);

          Task<(MaintenanceRecordDto? record, string? error)> AssignTechnician(int id, int? technicianUserId, int currentUserId, bool isAdmin);

          Task<string?> DeleteRecord(int id, int currentUserId, bool isAdmin);

          Task<(MaintenanceDocumentDto? document, string? error)> AddDocument(int recordId, string documentType, IFormFile file, int currentUserId, bool isAdmin);

          Task<string?> DeleteDocument(int recordId, int documentId, int currentUserId, bool isAdmin);

          Task<List<GeneratorFaultDto>> GetFaults(int? generatorId, string? status, int currentUserId, bool isAdmin);

          Task<(GeneratorFaultDto? fault, string? error)> CreateFault(CreateGeneratorFaultDto dto, int currentUserId, bool isAdmin);

          Task<(GeneratorFaultDto? fault, string? error)> UpdateFaultStatus(int id, UpdateFaultStatusDto dto, int currentUserId, bool isAdmin);

          Task<string?> DeleteFault(int id, int currentUserId, bool isAdmin);

          Task<List<TechnicianWorkloadDto>> GetTechnicians(int currentUserId, bool isAdmin);

          Task<MaintenanceCostSummaryDto> GetCostSummary(int? generatorId, DateTime? from, DateTime? to, int currentUserId, bool isAdmin, int? ownerId = null);
     }
}
