using GeneratorManagement.API.DTOs.Generators;

namespace GeneratorManagement.API.Services.Interfaces
{
     public interface IGeneratorService
     {
          Task<List<GeneratorDto>> GetAll(int currentUserId, bool isAdmin);

          Task<GeneratorDto?> GetById(int id, int currentUserId, bool isAdmin);

          Task<List<GeneratorOptionDto>> GetOptions(int currentUserId, bool isAdmin);

          Task<(GeneratorDto? generator, string? error)> Create(CreateGeneratorDto dto, int currentUserId, bool isAdmin);

          Task<(GeneratorDto? generator, string? error)> Update(int id, UpdateGeneratorDto dto, int currentUserId, bool isAdmin);

          Task<GeneratorDto?> UpdateStatus(int id, bool isActive, int currentUserId, bool isAdmin);

          Task<string?> Delete(int id, int currentUserId, bool isAdmin);

          Task<CapacitySummaryDto?> GetCapacitySummary(int generatorId, int currentUserId, bool isAdmin);

          Task<(FuelLogDto? log, string? error)> AddFuelLog(int generatorId, CreateFuelLogDto dto, int currentUserId, bool isAdmin);

          Task<List<FuelLogDto>?> GetFuelLogs(int generatorId, int currentUserId, bool isAdmin);

          Task<(ReadingLogDto? log, string? error)> AddReadingLog(int generatorId, CreateReadingLogDto dto, int currentUserId, bool isAdmin);

          Task<List<ReadingLogDto>?> GetReadingLogs(int generatorId, int currentUserId, bool isAdmin);
     }
}
