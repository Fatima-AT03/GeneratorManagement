using System.ComponentModel.DataAnnotations;

namespace GeneratorManagement.API.DTOs.Buildings
{
     public class UpdateBuildingDto
     {
          [Required]
          [MaxLength(100)]
          public string Name { get; set; } = string.Empty;

          [MaxLength(250)]
          public string? Address { get; set; }

          [MaxLength(100)]
          public string? Area { get; set; }

          [MaxLength(1000)]
          public string? Notes { get; set; }
     }
}
