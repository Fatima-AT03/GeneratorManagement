using System.ComponentModel.DataAnnotations;
using GeneratorManagement.API.Helpers;

namespace GeneratorManagement.API.DTOs.Maintenance
{
     public class CreateMaintenancePartDto
     {
          [Required]
          [AllowedValues(
               MaintenancePartCategories.Oil,
               MaintenancePartCategories.Filter,
               MaintenancePartCategories.Coolant,
               MaintenancePartCategories.Other)]
          public string Category { get; set; } = MaintenancePartCategories.Other;

          [Required]
          [MaxLength(120)]
          public string Name { get; set; } = string.Empty;

          [Range(0.01, 100000.0)]
          public decimal Quantity { get; set; } = 1m;

          [Range(0.0, 1000000.0)]
          public decimal UnitCost { get; set; }
     }
}
