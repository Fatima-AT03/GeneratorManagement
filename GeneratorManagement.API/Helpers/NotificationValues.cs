namespace GeneratorManagement.API.Helpers
{
     public static class NotificationSeverities
     {
          public const string Info = "Info";
          public const string Success = "Success";
          public const string Warning = "Warning";
          public const string Critical = "Critical";
     }

     /// <summary>
     /// Notification types. The segment before the first dot is the category the page filters on;
     /// the web app keys its localized text off the full type.
     /// </summary>
     public static class NotificationTypes
     {
          // Owner
          public const string PaymentReceived = "billing.payment_received";
          public const string InvoiceOverdue = "billing.invoice_overdue";
          public const string InvoicesGenerated = "billing.generation_completed";
          public const string SubscriberAdded = "subscribers.added";
          public const string SubscriberAllocationChanged = "subscribers.allocation_changed";
          public const string MaintenanceDueSoon = "maintenance.due_soon";
          public const string MaintenanceOverdue = "maintenance.overdue";

          // Admin
          public const string InvoiceGenerationFailed = "billing.generation_failed";
          public const string AccountLockout = "security.lockout";
          public const string ActivationDeliveryFailed = "security.activation_delivery_failed";
          public const string PasswordChangePending = "users.password_change_pending";
          public const string PasswordResetRequested = "security.password_reset_requested";
          public const string UserPasswordReset = "users.password_reset";
          public const string UserCreated = "users.created";
          public const string UserRoleChanged = "users.role_changed";
          public const string UserStatusChanged = "users.status_changed";
          public const string UserDeleted = "users.deleted";
          public const string BuildingCreated = "buildings.created";
          public const string BuildingUpdated = "buildings.updated";
          public const string BuildingStatusChanged = "buildings.status_changed";
          public const string BuildingDeleted = "buildings.deleted";
     }

     public static class NotificationThresholds
     {
          /// <summary>How long an admin-created account may sit on its temporary password before admins are told.</summary>
          public static readonly TimeSpan PasswordChangeGrace = TimeSpan.FromHours(48);

          /// <summary>Read notifications older than this are purged by the sweep.</summary>
          public static readonly TimeSpan ReadRetention = TimeSpan.FromDays(90);

          public static readonly TimeSpan SweepInterval = TimeSpan.FromHours(1);

          /// <summary>Cap on the names listed in a generation summary, so one notification stays small.</summary>
          public const int MaxListedSubscribers = 50;
     }
}
