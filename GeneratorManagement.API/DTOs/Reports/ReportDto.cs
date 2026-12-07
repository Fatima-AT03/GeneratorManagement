using GeneratorManagement.API.DTOs.Maintenance;

namespace GeneratorManagement.API.DTOs.Reports
{
     /// <summary>
     /// Everything the Reports page shows, for one owner (or every owner, for an admin) over a
     /// range of whole months. "Period" figures cover [From, To]; balances and counts described
     /// as current ignore the range.
     /// </summary>
     public class ReportDto
     {
          /// <summary>First day of the first month in the range.</summary>
          public DateTime From { get; set; }

          /// <summary>First day of the last month in the range (inclusive).</summary>
          public DateTime To { get; set; }

          /// <summary>The owner the report is narrowed to; null when an admin looks across all owners.</summary>
          public int? OwnerId { get; set; }

          public string? OwnerName { get; set; }

          public ReportKpisDto Kpis { get; set; } = new();

          public List<RevenueMonthDto> RevenueTrend { get; set; } = new();

          public List<RevenueByGeneratorDto> RevenueByGenerator { get; set; } = new();

          public List<OverdueInvoiceDto> Overdue { get; set; } = new();

          /// <summary>All currently overdue invoices; <see cref="Overdue"/> is capped.</summary>
          public int OverdueTotalCount { get; set; }

          public MaintenanceCostSummaryDto MaintenanceCost { get; set; } = new();

          public List<JobsByGeneratorDto> JobsByGenerator { get; set; } = new();

          /// <summary>Owner view only; admins don't manage technicians.</summary>
          public List<TechnicianWorkloadDto>? Technicians { get; set; }

          public List<FuelByGeneratorDto> Fuel { get; set; } = new();

          public List<GeneratorHealthDto> Health { get; set; } = new();

          public List<GeneratorCapacityDto> Capacity { get; set; } = new();

          public List<SubscriberGrowthDto> SubscriberGrowth { get; set; } = new();

          public List<BuildingSubscribersDto> Buildings { get; set; } = new();

          /// <summary>Admin view across all owners only.</summary>
          public List<OwnerComparisonDto>? Owners { get; set; }
     }

     public class ReportKpisDto
     {
          public decimal TotalBilled { get; set; }

          public decimal TotalCollected { get; set; }

          /// <summary>Current unpaid balance across all non-void invoices.</summary>
          public decimal Outstanding { get; set; }

          public int OverdueInvoices { get; set; }

          public decimal MaintenanceCost { get; set; }

          public int OpenFaults { get; set; }

          public int OverdueSchedules { get; set; }

          public int DueSoonSchedules { get; set; }

          public int ActiveSubscribers { get; set; }

          public int TotalSubscribers { get; set; }

          /// <summary>Amps held by active subscribers on active generators.</summary>
          public decimal AllocatedAmps { get; set; }

          /// <summary>Total amps of active generators.</summary>
          public decimal CapacityAmps { get; set; }
     }

     public class RevenueMonthDto
     {
          /// <summary>yyyy-MM.</summary>
          public string Month { get; set; } = string.Empty;

          /// <summary>Invoices issued for this billing month.</summary>
          public decimal Billed { get; set; }

          /// <summary>Payments received during this calendar month.</summary>
          public decimal Collected { get; set; }
     }

     public class RevenueByGeneratorDto
     {
          /// <summary>Null for manual invoices not tied to a generator.</summary>
          public int? GeneratorId { get; set; }

          public string? GeneratorName { get; set; }

          public string? OwnerName { get; set; }

          public decimal Billed { get; set; }

          public decimal Collected { get; set; }

          public decimal Outstanding { get; set; }
     }

     public class OverdueInvoiceDto
     {
          public int InvoiceId { get; set; }

          public int SubscriberId { get; set; }

          public string SubscriberName { get; set; } = string.Empty;

          public string? OwnerName { get; set; }

          public string Period { get; set; } = string.Empty;

          public string DueDate { get; set; } = string.Empty;

          public int DaysOverdue { get; set; }

          public decimal Amount { get; set; }

          public decimal AmountPaid { get; set; }

          public decimal Remaining { get; set; }
     }

     public class JobsByGeneratorDto
     {
          public int GeneratorId { get; set; }

          public string GeneratorName { get; set; } = string.Empty;

          public string? OwnerName { get; set; }

          /// <summary>Completed within the period.</summary>
          public int Completed { get; set; }

          /// <summary>Scheduled or in progress right now.</summary>
          public int Scheduled { get; set; }

          /// <summary>Open jobs whose scheduled date has passed.</summary>
          public int Overdue { get; set; }
     }

     public class FuelByGeneratorDto
     {
          public int GeneratorId { get; set; }

          public string GeneratorName { get; set; } = string.Empty;

          public string? OwnerName { get; set; }

          /// <summary>Liters refueled in the period (fuel logs record additions, not burn).</summary>
          public decimal LitersAdded { get; set; }

          public decimal FuelCost { get; set; }

          /// <summary>Run hours accumulated in the period, from the readings' counter deltas. Null without readings.</summary>
          public decimal? RunHours { get; set; }

          public decimal? CostPerRunHour { get; set; }
     }

     public class GeneratorHealthDto
     {
          public int GeneratorId { get; set; }

          public string GeneratorName { get; set; } = string.Empty;

          public string? OwnerName { get; set; }

          public string Status { get; set; } = string.Empty;

          public DateTime? LastReadingDate { get; set; }

          public decimal? RunHours { get; set; }

          public string? OilStatus { get; set; }

          public decimal? TempC { get; set; }

          public int OpenFaults { get; set; }

          /// <summary>OilLow, OilChangeDue, HighTemp, StaleReading, NoReadings, OpenFaults.</summary>
          public List<string> Flags { get; set; } = new();
     }

     public class GeneratorCapacityDto
     {
          public int GeneratorId { get; set; }

          public string GeneratorName { get; set; } = string.Empty;

          public string? OwnerName { get; set; }

          public bool IsActive { get; set; }

          public decimal TotalAmps { get; set; }

          public decimal AllocatedAmps { get; set; }

          public int ActiveSubscribers { get; set; }
     }

     public class SubscriberGrowthDto
     {
          /// <summary>yyyy-MM.</summary>
          public string Month { get; set; } = string.Empty;

          public int NewSubscribers { get; set; }
     }

     public class BuildingSubscribersDto
     {
          /// <summary>Null groups subscribers with no building.</summary>
          public int? BuildingId { get; set; }

          public string? BuildingName { get; set; }

          public int Active { get; set; }

          public int Inactive { get; set; }
     }

     public class OwnerComparisonDto
     {
          public int OwnerId { get; set; }

          public string OwnerName { get; set; } = string.Empty;

          public bool IsActive { get; set; }

          public decimal Collected { get; set; }

          public decimal Outstanding { get; set; }

          public decimal MaintenanceCost { get; set; }

          public int ActiveSubscribers { get; set; }

          public int ActiveGenerators { get; set; }
     }
}
