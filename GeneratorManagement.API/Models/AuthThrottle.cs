namespace GeneratorManagement.API.Models
{
     public class AuthThrottle
     {
          public int Id { get; set; }

          public string Scope { get; set; } = string.Empty;

          public int AccountId { get; set; }

          public string ClientIp { get; set; } = string.Empty;

          public int FailedAttempts { get; set; }

          public DateTime WindowStartedAt { get; set; }

          public DateTime? LockedUntil { get; set; }
     }
}
