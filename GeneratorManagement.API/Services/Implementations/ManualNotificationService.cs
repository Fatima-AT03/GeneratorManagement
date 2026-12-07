using GeneratorManagement.API.Services.Interfaces;

namespace GeneratorManagement.API.Services.Implementations
{
     /// <summary>No SMS/WhatsApp provider yet: nothing is sent, so every code is reported as undelivered.</summary>
     public class ManualNotificationService : INotificationService
     {
          public Task<bool> SendActivationCode(string phoneNumber, string code)
          {
               return Task.FromResult(false);
          }
     }
}
