namespace GeneratorManagement.API.Models
{
     public class SubscriberAccount
     {
          public int Id { get; set; }

          public string Phone { get; set; } = string.Empty;

          public string? PasswordHash { get; set; }

          public bool IsActivated { get; set; }

          public string? ActivationCodeHash { get; set; }

          public DateTime? ActivationCodeExpiresAt { get; set; }

          public int TokenVersion { get; set; }

          public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

          public DateTime? UpdatedAt { get; set; }

          public ICollection<Subscriber> Subscriptions { get; set; } = new List<Subscriber>();
     }
}
