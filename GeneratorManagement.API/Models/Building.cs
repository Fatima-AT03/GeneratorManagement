namespace GeneratorManagement.API.Models
{
     public class Building
     {
          public int Id { get; set; }

          public string Name { get; set; } = string.Empty;

          public string? Address { get; set; }

          public string? Area { get; set; }

          public string? Notes { get; set; }

          public bool IsActive { get; set; } = true;

          public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

          public DateTime? UpdatedAt { get; set; }

          /// <summary>
          /// Who added this building. Lets its own GeneratorOwner see it before any subscriber
          /// is attached, since the usual visibility rule is derived from subscriber ownership.
          /// </summary>
          public int? CreatedByUserId { get; set; }

          public User? CreatedByUser { get; set; }

          public ICollection<Subscriber> Subscribers { get; set; }
              = new List<Subscriber>();

          public ICollection<Generator> Generators { get; set; }
              = new List<Generator>();
     }
}