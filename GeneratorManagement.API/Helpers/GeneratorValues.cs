namespace GeneratorManagement.API.Helpers
{
     public static class GeneratorStatuses
     {
          public const string Running = "Running";
          public const string Standby = "Standby";
          public const string Maintenance = "Maintenance";
          public const string OutOfService = "OutOfService";
     }

     public static class PhaseTypes
     {
          public const string SinglePhase = "SinglePhase";
          public const string ThreePhase = "ThreePhase";
     }

     public static class OilStatuses
     {
          public const string Good = "Good";
          public const string Low = "Low";
          public const string ChangeDue = "ChangeDue";
     }
}
