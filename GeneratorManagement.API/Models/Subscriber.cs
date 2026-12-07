namespace GeneratorManagement.API.Models
{
     public class Subscriber
     {
          public int Id { get; set; }

          public string FullName { get; set; } = string.Empty;

          public string? Email { get; set; } = string.Empty;

          public string? Address { get; set; }

          public int? BuildingId { get; set; }

          public Building? Building { get; set; }

          public int OwnerId { get; set; }

          public User? Owner { get; set; }

          public int? GeneratorId { get; set; }

          public Generator? Generator { get; set; }

          public decimal AmpereAllocation { get; set; }

          public int AccountId { get; set; }

          public SubscriberAccount? Account { get; set; }

          public bool IsActive { get; set; } = true;

          public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

          public DateTime? UpdatedAt { get; set; }
     }
}
