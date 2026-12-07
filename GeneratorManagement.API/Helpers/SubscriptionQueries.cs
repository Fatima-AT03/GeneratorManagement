using GeneratorManagement.API.Data;
using GeneratorManagement.API.DTOs.Subscribers;

namespace GeneratorManagement.API.Helpers
{
     public static class SubscriptionQueries
     {
          public static IQueryable<SubscriptionSummaryDto> ActiveSubscriptionsFor(
               this AppDbContext context,
               int accountId)
          {
               return context.Subscribers
                    .Where(s => s.AccountId == accountId && s.IsActive)
                    .OrderBy(s => s.CreatedAt)
                    .Select(s => new SubscriptionSummaryDto
                    {
                         Id = s.Id,
                         FullName = s.FullName,
                         Address = s.Address,
                         BuildingName = s.Building != null ? s.Building.Name : null,
                         OwnerName = s.Owner != null ? s.Owner.FullName : null
                    });
          }
     }
}
