using System.ComponentModel.DataAnnotations;
using GeneratorManagement.API.Helpers;

namespace GeneratorManagement.API.DTOs.Maintenance
{
     public class UpdateFaultStatusDto
     {
          [Required]
          [AllowedValues(
               FaultStatuses.Open,
               FaultStatuses.Acknowledged,
               FaultStatuses.Resolved)]
          public string Status { get; set; } = FaultStatuses.Acknowledged;

          [MaxLength(1000)]
          public string? Notes { get; set; }
     }
}
