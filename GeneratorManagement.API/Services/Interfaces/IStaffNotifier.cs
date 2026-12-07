namespace GeneratorManagement.API.Services.Interfaces
{
     /// <summary>Writes in-app notifications for staff. Never throws: a failed notification must not fail the request.</summary>
     public interface IStaffNotifier
     {
          Task NotifyUserAsync(
               int recipientUserId,
               string type,
               string severity,
               object? data = null,
               string? targetType = null,
               int? targetId = null,
               string? dedupeKey = null);

          /// <summary>Notifies every active admin except <paramref name="exceptUserId"/> (normally the admin who acted).</summary>
          Task NotifyAdminsAsync(
               string type,
               string severity,
               object? data = null,
               string? targetType = null,
               int? targetId = null,
               int? exceptUserId = null,
               string? dedupeKey = null);
     }
}
