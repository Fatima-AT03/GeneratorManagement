namespace GeneratorManagement.API.Services.Interfaces
{
     public interface ILoginThrottle
     {
          Task<bool> IsBlockedAsync(string scope, int accountId);

          Task RegisterFailureAsync(string scope, int accountId);

          Task ResetAsync(string scope, int accountId);

          Task ClearAsync(string scope, int accountId);
     }
}
