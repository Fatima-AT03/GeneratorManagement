namespace GeneratorManagement.API.Models
{
     /// <summary>A part or consumable used on a maintenance job.</summary>
     public class MaintenancePart
     {
          public int Id { get; set; }

          public int MaintenanceRecordId { get; set; }

          public MaintenanceRecord? MaintenanceRecord { get; set; }

          public string Category { get; set; } = Helpers.MaintenancePartCategories.Other;

          public string Name { get; set; } = string.Empty;

          public decimal Quantity { get; set; } = 1m;

          public decimal UnitCost { get; set; }
     }
}
