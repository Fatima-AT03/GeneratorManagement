namespace GeneratorManagement.API.DTOs.Billing
{
     public class BillingSummaryDto
     {
          public decimal TotalOutstanding { get; set; }

          public decimal CollectedThisMonth { get; set; }

          public int UnpaidCount { get; set; }

          public int OverdueCount { get; set; }
     }
}
