using System.ComponentModel.DataAnnotations;
using GeneratorManagement.API.Helpers;

namespace GeneratorManagement.API.DTOs.Maintenance
{
     public class UpdateMaintenanceScheduleDto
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

          [MaxLength(500)]
          public string? Description { get; set; }

          [Range(1.0, 100000.0)]
          public decimal? IntervalHours { get; set; }

          [Range(1, 3650)]
          public int? IntervalDays { get; set; }

          public DateTime? LastServiceDate { get; set; }

          [Range(0.0, 1000000.0)]
          public decimal? LastServiceHours { get; set; }

          public bool IsActive { get; set; } = true;
     }
}
