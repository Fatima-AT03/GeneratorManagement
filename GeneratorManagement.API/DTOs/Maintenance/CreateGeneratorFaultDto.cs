using System.ComponentModel.DataAnnotations;
using GeneratorManagement.API.Helpers;

namespace GeneratorManagement.API.DTOs.Maintenance
{
     public class CreateGeneratorFaultDto
     {
          [Range(1, int.MaxValue)]
          public int GeneratorId { get; set; }

          /// <summary>Controller fault code, e.g. a DSE 7320 alarm reference.</summary>
          [MaxLength(40)]
          public string? Code { get; set; }

          [Required]
          [MaxLength(500)]
          public string Description { get; set; } = string.Empty;

          [Required]
          [AllowedValues(
               FaultSeverities.Warning,
               FaultSeverities.Alarm,
               FaultSeverities.Shutdown)]
          public string Severity { get; set; } = FaultSeverities.Warning;

          public DateTime? DetectedAt { get; set; }

          [MaxLength(1000)]
          public string? Notes { get; set; }
     }
}
