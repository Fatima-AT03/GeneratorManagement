using System.ComponentModel.DataAnnotations;
using GeneratorManagement.API.Helpers;

namespace GeneratorManagement.API.DTOs.Maintenance
{
     public class CreateMaintenanceScheduleDto
     {
          [Range(1, int.MaxValue)]
          public int GeneratorId { get; set; }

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

          /// <summary>At least one of IntervalHours or IntervalDays must be set.</summary>
          [Range(1.0, 100000.0)]
          public decimal? IntervalHours { get; set; }

          [Range(1, 3650)]
          public int? IntervalDays { get; set; }

          public DateTime? LastServiceDate { get; set; }

          [Range(0.0, 1000000.0)]
          public decimal? LastServiceHours { get; set; }
     }
}
