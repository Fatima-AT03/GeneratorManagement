namespace GeneratorManagement.API.Helpers
{
     public static class InvoiceStatuses
     {
          public const string Unpaid = "Unpaid";
          public const string PartiallyPaid = "PartiallyPaid";
          public const string Paid = "Paid";
          public const string Void = "Void";
     }

     public static class PaymentMethods
     {
          public const string Cash = "Cash";
          public const string Bank = "Bank";
          public const string Other = "Other";
     }
}
