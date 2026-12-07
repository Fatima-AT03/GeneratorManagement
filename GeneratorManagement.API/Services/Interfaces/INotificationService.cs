namespace GeneratorManagement.API.Services.Interfaces
{
     public interface INotificationService
     {
          /// <summary>Sends the code by SMS/WhatsApp. Returns false when it wasn't delivered and someone must relay it by hand.</summary>
          Task<bool> SendActivationCode(string phoneNumber, string code);
     }
}
