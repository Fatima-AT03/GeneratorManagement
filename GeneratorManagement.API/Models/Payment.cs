namespace GeneratorManagement.API.Models
{
     public class Payment
     {
          public int Id { get; set; }

          public int InvoiceId { get; set; }

          public Invoice? Invoice { get; set; }

          public decimal Amount { get; set; }

          public DateTime PaidAt { get; set; }

          public string Method { get; set; } = Helpers.PaymentMethods.Cash;

          public int RecordedByUserId { get; set; }

          public User? RecordedByUser { get; set; }

          public string? Notes { get; set; }
     }
}
