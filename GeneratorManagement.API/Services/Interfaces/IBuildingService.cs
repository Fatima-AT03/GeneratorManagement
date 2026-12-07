using GeneratorManagement.API.DTOs.Buildings;

namespace GeneratorManagement.API.Services.Interfaces
{
     public interface IBuildingService
     {
          Task<List<BuildingDto>> GetAll(int currentUserId, bool isAdmin);

          Task<BuildingDto?> GetById(int id, int currentUserId, bool isAdmin);

          Task<List<BuildingOptionDto>> GetOptions();

          Task<BuildingDto> Create(CreateBuildingDto dto, int currentUserId);

          Task<BuildingDto?> Update(int id, UpdateBuildingDto dto);

          Task<BuildingDto?> UpdateStatus(int id, bool isActive);

          Task<bool> Delete(int id);
     }
}
