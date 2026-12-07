using GeneratorManagement.API.DTOs.Reports;

namespace GeneratorManagement.API.Services.Interfaces
{
     public interface IReportService
     {
          /// <summary>
          /// Builds the report for whole months <paramref name="from"/>..<paramref name="to"/>.
          /// An owner always gets their own data; an admin gets every owner, or just
          /// <paramref name="ownerId"/> when given.
          /// </summary>
          Task<(ReportDto? report, string? error)> Build(
               DateTime? from,
               DateTime? to,
               int? ownerId,
               int currentUserId,
               bool isAdmin);
     }
}
