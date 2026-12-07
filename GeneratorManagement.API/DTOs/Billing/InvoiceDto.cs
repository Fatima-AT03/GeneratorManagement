namespace GeneratorManagement.API.DTOs.Billing
{
     public class InvoiceDto
     {
          public int Id { get; set; }

          public int SubscriberId { get; set; }

          public string SubscriberName { get; set; } = string.Empty;

          public int OwnerId { get; set; }

          public int? GeneratorId { get; set; }

          public string? GeneratorName { get; set; }

          public DateTime PeriodStart { get; set; }

          public decimal? AmpereAllocation { get; set; }

          public decimal? RatePerAmp { get; set; }

          public decimal Amount { get; set; }

          public string Status { get; set; } = string.Empty;

          public DateTime IssuedAt { get; set; }

          public DateTime? DueDate { get; set; }

          public string? Notes { get; set; }

          public List<PaymentDto> Payments { get; set; } = new();

          public decimal AmountPaid => Payments.Sum(p => p.Amount);

          public decimal AmountDue => Amount - AmountPaid;
     }
}
