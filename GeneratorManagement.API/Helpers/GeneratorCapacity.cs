using GeneratorManagement.API.Data;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Helpers
{
     public static class GeneratorCapacity
     {
          public static async Task LockGeneratorAsync(this AppDbContext context, int generatorId)
          {
               await context.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT Id FROM Generators WITH (UPDLOCK, HOLDLOCK) WHERE Id = {generatorId}");
          }

          public static Task<decimal> AmpsAllocatedAsync(
               this AppDbContext context,
               int generatorId,
               int? excludingSubscriberId = null)
          {
               return context.Subscribers
                    .Where(s => s.GeneratorId == generatorId && s.IsActive)
                    .Where(s => excludingSubscriberId == null || s.Id != excludingSubscriberId)
                    .SumAsync(s => s.AmpereAllocation);
          }
     }
}
