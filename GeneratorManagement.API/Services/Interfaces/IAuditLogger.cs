namespace GeneratorManagement.API.Services.Interfaces
{
     public interface IAuditLogger
     {
          Task LogAsync(
               string action,
               bool succeeded = true,
               string? targetType = null,
               int? targetId = null,
               string? details = null,
               string? actorType = null,
               int? actorId = null,
               string? actorName = null);
     }
}
