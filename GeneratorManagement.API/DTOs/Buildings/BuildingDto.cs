namespace GeneratorManagement.API.DTOs.Buildings
{
     public class BuildingDto
     {
          public int Id { get; set; }

          public string Name { get; set; } = string.Empty;

          public string? Address { get; set; }

          public string? Area { get; set; }

          public string? Notes { get; set; }

          public bool IsActive { get; set; }

          public DateTime CreatedAt { get; set; }

          public int SubscriberCount { get; set; }

          public int ActiveSubscriberCount { get; set; }
     }
}