using System.ComponentModel.DataAnnotations;
using GeneratorManagement.API.Helpers;

namespace GeneratorManagement.API.DTOs.Maintenance
{
     public class CreateMaintenanceRecordDto
     {
          [Range(1, int.MaxValue)]
          public int GeneratorId { get; set; }

          /// <summary>Links the job to a recurring schedule; completing it rolls that schedule forward.</summary>
          public int? ScheduleId { get; set; }

          /// <summary>Raises the job against a controller fault; completing it resolves that fault.</summary>
          public int? FaultId { get; set; }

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

          public DateTime? ScheduledDate { get; set; }

          public int? TechnicianUserId { get; set; }

          [MaxLength(500)]
          public string? Description { get; set; }

          [MaxLength(1000)]
          public string? Notes { get; set; }

          [Range(0.0, 1000000.0)]
          public decimal LaborCost { get; set; }

          [Range(0.0, 1000000.0)]
          public decimal OtherCost { get; set; }

          [MaxLength(50)]
          public List<CreateMaintenancePartDto> Parts { get; set; } = new();
     }
}
