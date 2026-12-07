namespace GeneratorManagement.API.DTOs.Maintenance
{
     public class MaintenanceCostSummaryDto
     {
          public int? GeneratorId { get; set; }

          public DateTime From { get; set; }

          public DateTime To { get; set; }

          public int JobCount { get; set; }

          public decimal PartsCost { get; set; }

          public decimal LaborCost { get; set; }

          public decimal OtherCost { get; set; }

          public decimal TotalCost => PartsCost + LaborCost + OtherCost;

          public List<MaintenanceCostByTypeDto> ByType { get; set; } = new();

          public List<MaintenanceCostByPartCategoryDto> ByPartCategory { get; set; } = new();
     }

     public class MaintenanceCostByTypeDto
     {
          public string Type { get; set; } = string.Empty;

          public int JobCount { get; set; }

          public decimal TotalCost { get; set; }
     }

     public class MaintenanceCostByPartCategoryDto
     {
          public string Category { get; set; } = string.Empty;

          public decimal Quantity { get; set; }

          public decimal TotalCost { get; set; }
     }
}
