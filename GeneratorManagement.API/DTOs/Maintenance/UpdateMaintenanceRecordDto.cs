using System.ComponentModel.DataAnnotations;
using GeneratorManagement.API.Helpers;

namespace GeneratorManagement.API.DTOs.Maintenance
{
     public class UpdateMaintenanceRecordDto
     {
          [Required]
          [AllowedValues(
               MaintenanceTypes.OilChange,
               MaintenanceTypes.FilterChange,
               MaintenanceTypes.CoolantChange,
               MaintenanceTypes.GeneralService,
               MaintenanceTypes.Inspection,
               MaintenanceTypes.Repair,
               MaintenanceTypes.Other)]
          public string Type { get; set; } = MaintenanceTypes.GeneralService;

          [Required]
          [AllowedValues(
               MaintenanceStatuses.Scheduled,
               MaintenanceStatuses.InProgress,
               MaintenanceStatuses.Completed,
               MaintenanceStatuses.Cancelled)]
          public string Status { get; set; } = MaintenanceStatuses.Scheduled;

          public DateTime ScheduledDate { get; set; }

          public int? TechnicianUserId { get; set; }

          [MaxLength(500)]
          public string? Description { get; set; }

          [MaxLength(1000)]
          public string? Notes { get; set; }

          [Range(0.0, 1000000.0)]
          public decimal LaborCost { get; set; }

          [Range(0.0, 1000000.0)]
          public decimal OtherCost { get; set; }

          /// <summary>Replaces the whole parts list for this job.</summary>
          [MaxLength(50)]
          public List<CreateMaintenancePartDto> Parts { get; set; } = new();
     }
}
