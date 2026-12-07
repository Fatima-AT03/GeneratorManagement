using System.ComponentModel.DataAnnotations;

namespace GeneratorManagement.API.DTOs.Maintenance
{
     public class CompleteMaintenanceRecordDto
     {
          public DateTime? CompletedDate { get; set; }

          /// <summary>Generator run hours at service. Defaults to the latest reading when omitted.</summary>
          [Range(0.0, 1000000.0)]
          public decimal? RunHoursAtService { get; set; }

          [MaxLength(1000)]
          public string? Notes { get; set; }
     }
}
