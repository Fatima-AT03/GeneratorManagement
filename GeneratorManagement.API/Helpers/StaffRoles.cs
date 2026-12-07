namespace GeneratorManagement.API.Helpers
{
     public static class StaffRoles
     {
          public const string Admin = "Admin";
          public const string GeneratorOwner = "GeneratorOwner";
          public const string Technician = "Technician";
          public const string Cashier = "Cashier";

          /// <summary>[Authorize(Roles = ...)] value for endpoints only Admins and Owners may use.</summary>
          public const string Managers = Admin + "," + GeneratorOwner;

          /// <summary>
          /// [Authorize(Roles = ...)] value for the field-work slice a Technician shares with
          /// Managers. The services scope a Technician to their Owner's generators.
          /// </summary>
          public const string FieldStaff = Managers + "," + Technician;

          /// <summary>
          /// [Authorize(Roles = ...)] value for billing, shared with a Cashier. The services
          /// scope a Cashier to their Owner's invoices.
          /// </summary>
          public const string Billing = Managers + "," + Cashier;

          /// <summary>Roles an Admin may assign when creating or editing a User.</summary>
          public static readonly string[] AdminAssignable = { Admin, GeneratorOwner };

          /// <summary>Roles a GeneratorOwner may assign to their own staff.</summary>
          public static readonly string[] OwnerAssignable = { Technician, Cashier };
     }
}
