using GeneratorManagement.API.DTOs.Subscribers;

namespace GeneratorManagement.API.Services.Interfaces
{
     public interface ISubscriberService
     {
          Task<List<SubscriberDto>> GetAll(int currentUserId, bool isAdmin, int? ownerId);

          Task<SubscriberDto?> GetById(int id, int currentUserId, bool isAdmin);

          Task<(SubscriberDto? subscriber, string? error)> Create(CreateSubscriberDto dto, int currentUserId, bool isAdmin);

          Task<(SubscriberDto? subscriber, string? error)> Update(int id, UpdateSubscriberDto dto, int currentUserId, bool isAdmin);

          Task<(SubscriberDto? subscriber, string? error)> UpdateStatus(int id, bool isActive, int currentUserId, bool isAdmin);

          Task<string?> Delete(int id, int currentUserId, bool isAdmin);

          Task<(ActivationCodeDto? result, string? error)> RegenerateActivationCode(int id, int currentUserId, bool isAdmin);

          Task<(ActivationCodeDto? result, string? error)> ResetAccount(int id, int currentUserId);
     }
}
