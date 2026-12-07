namespace GeneratorManagement.API.Models
{
     public class Invoice
     {
          public int Id { get; set; }

          public int SubscriberId { get; set; }

          public Subscriber? Subscriber { get; set; }

          public int? GeneratorId { get; set; }

          public Generator? Generator { get; set; }

          public DateTime PeriodStart { get; set; }

          public decimal? AmpereAllocation { get; set; }

          public decimal? RatePerAmp { get; set; }

          public decimal Amount { get; set; }

          public string Status { get; set; } = Helpers.InvoiceStatuses.Unpaid;

          public DateTime IssuedAt { get; set; } = DateTime.UtcNow;

          public DateTime? DueDate { get; set; }

          public string? Notes { get; set; }

          public DateTime? UpdatedAt { get; set; }

          public ICollection<Payment> Payments { get; set; }
              = new List<Payment>();
     }
}
