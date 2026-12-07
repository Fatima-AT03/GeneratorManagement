namespace GeneratorManagement.API.DTOs.Maintenance
{
     public class MaintenanceRecordDto
     {
          public int Id { get; set; }

          public int GeneratorId { get; set; }

          public string? GeneratorName { get; set; }

          public int? ScheduleId { get; set; }

          public int? FaultId { get; set; }

          public string? FaultCode { get; set; }

          public string Type { get; set; } = string.Empty;

          public string Status { get; set; } = string.Empty;

          public DateTime ScheduledDate { get; set; }

          public DateTime? CompletedDate { get; set; }

          public int? TechnicianUserId { get; set; }

          public string? TechnicianName { get; set; }

          public string? Description { get; set; }

          public string? Notes { get; set; }

          public decimal? RunHoursAtService { get; set; }

          public decimal LaborCost { get; set; }

          public decimal OtherCost { get; set; }

          public decimal PartsCost { get; set; }

          public decimal TotalCost => PartsCost + LaborCost + OtherCost;

          public int CreatedByUserId { get; set; }

          public string? CreatedByName { get; set; }

          public DateTime CreatedAt { get; set; }

          public List<MaintenancePartDto> Parts { get; set; } = new();

          public List<MaintenanceDocumentDto> Documents { get; set; } = new();
     }
}
