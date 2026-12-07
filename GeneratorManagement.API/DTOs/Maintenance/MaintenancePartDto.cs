namespace GeneratorManagement.API.DTOs.Maintenance
{
     public class MaintenancePartDto
     {
          public int Id { get; set; }

          public int MaintenanceRecordId { get; set; }

          public string Category { get; set; } = string.Empty;

          public string Name { get; set; } = string.Empty;

          public decimal Quantity { get; set; }

          public decimal UnitCost { get; set; }

          public decimal LineCost => Quantity * UnitCost;
     }
}
