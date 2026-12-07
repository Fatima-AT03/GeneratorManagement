using System.ComponentModel.DataAnnotations;
using GeneratorManagement.API.Helpers;

namespace GeneratorManagement.API.DTOs.Generators
{
     public class CreateGeneratorDto
     {
          [Required]
          [MaxLength(100)]
          public string Name { get; set; } = string.Empty;

          public int? BuildingId { get; set; }

          [MaxLength(100)]
          public string? BrandModel { get; set; }

          [MaxLength(100)]
          public string? ControllerModel { get; set; }

          [Range(0.1, 100000.0)]
          public decimal CapacityKva { get; set; }

          [Required]
          [AllowedValues(PhaseTypes.SinglePhase, PhaseTypes.ThreePhase)]
          public string PhaseType { get; set; } = string.Empty;

          [Range(0.1, 100000.0)]
          public decimal TotalAmpsAvailable { get; set; }

          [Range(0.0, 100000.0)]
          public decimal PricePerAmpMonthly { get; set; }

          [Required]
          [AllowedValues(
               GeneratorStatuses.Running,
               GeneratorStatuses.Standby,
               GeneratorStatuses.Maintenance,
               GeneratorStatuses.OutOfService)]
          public string Status { get; set; } = GeneratorStatuses.Running;

          public int? OwnerId { get; set; }
     }
}
