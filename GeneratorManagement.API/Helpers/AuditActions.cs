namespace GeneratorManagement.API.Helpers
{
     public static class AuditActions
     {
          public const string StaffLoginSucceeded = "staff.login.succeeded";
          public const string StaffLoginFailed = "staff.login.failed";
          public const string StaffLogout = "staff.logout";
          public const string StaffPasswordChanged = "staff.password.changed";
          public const string StaffPasswordChangeFailed = "staff.password.change_failed";
          public const string StaffPasswordResetRequested = "staff.password.reset_requested";
          public const string StaffProfileUpdated = "staff.profile.updated";
          public const string StaffAvatarUpdated = "staff.avatar.updated";

          public const string SecurityLockout = "security.lockout";

          public const string UserCreated = "user.created";
          public const string UserUpdated = "user.updated";
          public const string UserStatusChanged = "user.status_changed";
          public const string UserDeleted = "user.deleted";
          public const string UserPasswordReset = "user.password_reset";

          public const string SubscriberCreated = "subscriber.created";
          public const string SubscriberUpdated = "subscriber.updated";
          public const string SubscriberStatusChanged = "subscriber.status_changed";
          public const string SubscriberDeleted = "subscriber.deleted";
          public const string SubscriberActivationCodeIssued = "subscriber.activation_code_issued";
          public const string SubscriberAccountReset = "subscriber.account_reset";
          public const string SubscriberActivationSucceeded = "subscriber.activation.succeeded";
          public const string SubscriberActivationFailed = "subscriber.activation.failed";
          public const string SubscriberLoginSucceeded = "subscriber.login.succeeded";
          public const string SubscriberLoginFailed = "subscriber.login.failed";
          public const string SubscriberLogout = "subscriber.logout";

          public const string BuildingCreated = "building.created";
          public const string BuildingUpdated = "building.updated";
          public const string BuildingStatusChanged = "building.status_changed";
          public const string BuildingDeleted = "building.deleted";

          public const string GeneratorCreated = "generator.created";
          public const string GeneratorUpdated = "generator.updated";
          public const string GeneratorStatusChanged = "generator.status_changed";
          public const string GeneratorDeleted = "generator.deleted";
          public const string GeneratorFuelLogged = "generator.fuel_logged";
          public const string GeneratorReadingLogged = "generator.reading_logged";

          public const string InvoiceCreated = "invoice.created";
          public const string InvoicesGenerated = "invoice.generated";
          public const string InvoiceUpdated = "invoice.updated";
          public const string InvoiceVoided = "invoice.voided";
          public const string InvoiceDeleted = "invoice.deleted";
          public const string InvoicePaymentRecorded = "invoice.payment_recorded";
          public const string InvoicePaymentRemoved = "invoice.payment_removed";

          public const string MaintenanceScheduleCreated = "maintenance.schedule.created";
          public const string MaintenanceScheduleUpdated = "maintenance.schedule.updated";
          public const string MaintenanceScheduleDeleted = "maintenance.schedule.deleted";

          public const string MaintenanceJobCreated = "maintenance.job.created";
          public const string MaintenanceJobUpdated = "maintenance.job.updated";
          public const string MaintenanceJobStarted = "maintenance.job.started";
          public const string MaintenanceJobCompleted = "maintenance.job.completed";
          public const string MaintenanceJobAssigned = "maintenance.job.assigned";
          public const string MaintenanceJobDeleted = "maintenance.job.deleted";

          public const string MaintenanceDocumentUploaded = "maintenance.document.uploaded";
          public const string MaintenanceDocumentDeleted = "maintenance.document.deleted";

          public const string MaintenanceFaultReported = "maintenance.fault.reported";
          public const string MaintenanceFaultStatusChanged = "maintenance.fault.status_changed";
          public const string MaintenanceFaultDeleted = "maintenance.fault.deleted";
     }
}
