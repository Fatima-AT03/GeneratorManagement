namespace GeneratorManagement.API.DTOs.Subscribers
{
     public class ActivationCodeDto
     {
          public string ActivationCode { get; set; } = string.Empty;

          public DateTime ExpiresAt { get; set; }
     }
}
