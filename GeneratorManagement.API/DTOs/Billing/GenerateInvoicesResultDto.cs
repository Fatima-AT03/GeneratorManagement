namespace GeneratorManagement.API.DTOs.Billing
{
     public class GenerateInvoicesResultDto
     {
          public int Created { get; set; }

          /// <summary>Billable subscribers that already had an invoice for the period.</summary>
          public int Skipped { get; set; }

          /// <summary>Active subscribers left out because they have no generator or no amps allocated.</summary>
          public List<UnbillableSubscriberDto> Unbillable { get; set; } = new();

          public List<InvoiceDto> Invoices { get; set; } = new();
     }

     public class UnbillableSubscriberDto
     {
          public const string NoGenerator = "NoGenerator";
          public const string NoAmps = "NoAmps";

          public int Id { get; set; }

          public string FullName { get; set; } = string.Empty;

          public string Reason { get; set; } = string.Empty;
     }
}
