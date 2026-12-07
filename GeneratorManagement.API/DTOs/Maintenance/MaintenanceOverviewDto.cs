namespace GeneratorManagement.API.DTOs.Maintenance
{
     /// <summary>Headline figures for the maintenance page, plus a row per generator.</summary>
     public class MaintenanceOverviewDto
     {
          public int OverdueCount { get; set; }

          public int DueSoonCount { get; set; }

          public int OpenFaultCount { get; set; }

          public int ScheduledJobCount { get; set; }

          public int InProgressJobCount { get; set; }

          public int CompletedThisMonthCount { get; set; }

          public decimal CostThisMonth { get; set; }

          public decimal CostYearToDate { get; set; }

          public List<GeneratorMaintenanceSummaryDto> Generators { get; set; } = new();
     }
}
