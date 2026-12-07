namespace GeneratorManagement.API.DTOs.Billing
{
     public class PaymentDto
     {
          public int Id { get; set; }

          public int InvoiceId { get; set; }

          public decimal Amount { get; set; }

          public DateTime PaidAt { get; set; }

          public string Method { get; set; } = string.Empty;

          public int RecordedByUserId { get; set; }

          public string? RecordedByName { get; set; }

          public string? Notes { get; set; }
     }
}
