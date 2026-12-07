using GeneratorManagement.API.Data;

namespace GeneratorManagement.API.Helpers
{
     public static class StaffScopeQueries
     {
          /// <summary>
          /// The Owner a Technician works for, as a subquery to compose into a scoping filter.
          /// Empty for anyone who is not a Technician, so it never widens an Admin's or
          /// Owner's view.
          /// </summary>
          public static IQueryable<int> TechnicianOwnerIds(this AppDbContext context, int userId)
          {
               return context.Users
                    .Where(u =>
                         u.Id == userId &&
                         u.Role!.Name == StaffRoles.Technician &&
                         u.OwnerId != null)
                    .Select(u => u.OwnerId!.Value);
          }

          /// <summary>
          /// The Owner a Cashier works for, as a subquery to compose into a scoping filter.
          /// Empty for anyone who is not a Cashier, so it never widens an Admin's or Owner's view.
          /// </summary>
          public static IQueryable<int> CashierOwnerIds(this AppDbContext context, int userId)
          {
               return context.Users
                    .Where(u =>
                         u.Id == userId &&
                         u.Role!.Name == StaffRoles.Cashier &&
                         u.OwnerId != null)
                    .Select(u => u.OwnerId!.Value);
          }
     }
}
