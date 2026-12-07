namespace GeneratorManagement.API.Helpers
{
     public static class MaintenanceTypes
     {
          public const string OilChange = "OilChange";
          public const string FilterChange = "FilterChange";
          public const string CoolantChange = "CoolantChange";
          public const string GeneralService = "GeneralService";
          public const string Inspection = "Inspection";
          public const string Repair = "Repair";
          public const string Other = "Other";

          public static readonly string[] All =
          {
               OilChange, FilterChange, CoolantChange, GeneralService, Inspection, Repair, Other
          };
     }

     public static class MaintenanceStatuses
     {
          public const string Scheduled = "Scheduled";
          public const string InProgress = "InProgress";
          public const string Completed = "Completed";
          public const string Cancelled = "Cancelled";
     }

     public static class MaintenancePartCategories
     {
          public const string Oil = "Oil";
          public const string Filter = "Filter";
          public const string Coolant = "Coolant";
          public const string Other = "Other";
     }

     public static class MaintenanceDocumentTypes
     {
          public const string Invoice = "Invoice";
          public const string ServiceReport = "ServiceReport";
          public const string Photo = "Photo";
     }

     public static class FaultSeverities
     {
          public const string Warning = "Warning";
          public const string Alarm = "Alarm";
          public const string Shutdown = "Shutdown";
     }

     public static class FaultStatuses
     {
          public const string Open = "Open";
          public const string Acknowledged = "Acknowledged";
          public const string Resolved = "Resolved";
     }

     /// <summary>Where a schedule sits relative to its next service, by date or by run hours.</summary>
     public static class MaintenanceDueStates
     {
          public const string Ok = "Ok";
          public const string DueSoon = "DueSoon";
          public const string Overdue = "Overdue";
     }

     public static class MaintenanceThresholds
     {
          /// <summary>A date-based schedule counts as due soon this many days before its next service.</summary>
          public const int DueSoonDays = 14;

          /// <summary>An hour-based schedule counts as due soon this many run hours before its next service.</summary>
          public const decimal DueSoonHours = 25m;

          public const long MaxDocumentBytes = 5 * 1024 * 1024;
     }
}
