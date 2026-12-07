using GeneratorManagement.API.DTOs.SubscriberAuth;

namespace GeneratorManagement.API.Services.Interfaces
{
     public interface ISubscriberAuthService
     {
          /// <summary>
          /// Verifies a subscriber's phone and password. Returns the error message to show on a
          /// 401 when it fails, so the caller never has to guess why.
          /// </summary>
          Task<(SubscriberLoginResultDto? result, string? error)> Login(SubscriberLoginDto dto);
     }
}
