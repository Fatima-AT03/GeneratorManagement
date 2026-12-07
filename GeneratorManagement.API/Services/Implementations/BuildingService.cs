using GeneratorManagement.API.Data;
using GeneratorManagement.API.DTOs.Buildings;
using GeneratorManagement.API.Models;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Services.Implementations
{
     public class BuildingService : IBuildingService
     {
          private readonly AppDbContext _context;

          public BuildingService(AppDbContext context)
          {
               _context = context;
          }

          public async Task<List<BuildingDto>> GetAll(int currentUserId, bool isAdmin)
          {
               return await _context.Buildings
                   .Where(b => isAdmin ||
                        b.CreatedByUserId == currentUserId ||
                        b.Subscribers.Any(s => s.OwnerId == currentUserId))
                   .OrderBy(b => b.Name)
                   .Select(b => new BuildingDto
                   {
                        Id = b.Id,
                        Name = b.Name,
                        Address = b.Address,
                        Area = b.Area,
                        Notes = b.Notes,
                        IsActive = b.IsActive,
                        CreatedAt = b.CreatedAt,

                        SubscriberCount = isAdmin
                           ? b.Subscribers.Count()
                           : b.Subscribers.Count(s => s.OwnerId == currentUserId),

                        ActiveSubscriberCount = isAdmin
                           ? b.Subscribers.Count(s => s.IsActive)
                           : b.Subscribers.Count(s => s.OwnerId == currentUserId && s.IsActive)
                   })
                   .ToListAsync();
          }

          public async Task<BuildingDto?> GetById(int id, int currentUserId, bool isAdmin)
          {
               return await _context.Buildings
                   .Where(b => b.Id == id)
                   .Where(b => isAdmin ||
                        b.CreatedByUserId == currentUserId ||
                        b.Subscribers.Any(s => s.OwnerId == currentUserId))
                   .Select(b => new BuildingDto
                   {
                        Id = b.Id,
                        Name = b.Name,
                        Address = b.Address,
                        Area = b.Area,
                        Notes = b.Notes,
                        IsActive = b.IsActive,
                        CreatedAt = b.CreatedAt,

                        SubscriberCount = isAdmin
                           ? b.Subscribers.Count()
                           : b.Subscribers.Count(s => s.OwnerId == currentUserId),

                        ActiveSubscriberCount = isAdmin
                           ? b.Subscribers.Count(s => s.IsActive)
                           : b.Subscribers.Count(s => s.OwnerId == currentUserId && s.IsActive)
                   })
                   .FirstOrDefaultAsync();
          }

          public async Task<List<BuildingOptionDto>> GetOptions()
          {
               return await _context.Buildings
                   .Where(b => b.IsActive)
                   .OrderBy(b => b.Name)
                   .Select(b => new BuildingOptionDto
                   {
                        Id = b.Id,
                        Name = b.Name,
                        Area = b.Area
                   })
                   .ToListAsync();
          }

          public async Task<BuildingDto> Create(CreateBuildingDto dto, int currentUserId)
          {
               var building = new Building
               {
                    Name = dto.Name,
                    Address = dto.Address,
                    Area = dto.Area,
                    Notes = dto.Notes,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedByUserId = currentUserId
               };

               _context.Buildings.Add(building);

               await _context.SaveChangesAsync();

               return await GetById(building.Id, currentUserId: 0, isAdmin: true)
                   ?? throw new Exception("Failed to create building.");
          }

          public async Task<BuildingDto?> Update(
              int id,
              UpdateBuildingDto dto)
          {
               var building = await _context.Buildings
                   .FindAsync(id);

               if (building == null)
               {
                    return null;
               }

               building.Name = dto.Name;
               building.Address = dto.Address;
               building.Area = dto.Area;
               building.Notes = dto.Notes;
               building.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();

               return await GetById(id, currentUserId: 0, isAdmin: true);
          }

          public async Task<BuildingDto?> UpdateStatus(
              int id,
              bool isActive)
          {
               var building = await _context.Buildings
                   .FindAsync(id);

               if (building == null)
               {
                    return null;
               }

               building.IsActive = isActive;
               building.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();

               return await GetById(id, currentUserId: 0, isAdmin: true);
          }

          public async Task<bool> Delete(int id)
          {
               var building = await _context.Buildings
                   .Include(b => b.Subscribers)
                   .FirstOrDefaultAsync(b => b.Id == id);

               if (building == null)
               {
                    return false;
               }

               foreach (var subscriber in building.Subscribers)
               {
                    subscriber.BuildingId = null;
               }

               _context.Buildings.Remove(building);

               await _context.SaveChangesAsync();

               return true;
          }
     }
}