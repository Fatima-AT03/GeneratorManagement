using GeneratorManagement.API.Models;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Data
{
     public class AppDbContext : DbContext
     {
          public AppDbContext(DbContextOptions<AppDbContext> options)
              : base(options)
          {
          }

          public DbSet<User> Users { get; set; }

          public DbSet<Role> Roles { get; set; }

          public DbSet<Subscriber> Subscribers { get; set; }

          public DbSet<SubscriberAccount> SubscriberAccounts { get; set; }

          public DbSet<AuthThrottle> AuthThrottles { get; set; }

          public DbSet<AuditLog> AuditLogs { get; set; }

          public DbSet<Building> Buildings { get; set; }

          public DbSet<Generator> Generators { get; set; }

          public DbSet<FuelLog> FuelLogs { get; set; }

          public DbSet<ReadingLog> ReadingLogs { get; set; }

          public DbSet<Invoice> Invoices { get; set; }

          public DbSet<Payment> Payments { get; set; }

          public DbSet<MaintenanceSchedule> MaintenanceSchedules { get; set; }

          public DbSet<MaintenanceRecord> MaintenanceRecords { get; set; }

          public DbSet<MaintenancePart> MaintenanceParts { get; set; }

          public DbSet<MaintenanceDocument> MaintenanceDocuments { get; set; }

          public DbSet<GeneratorFault> GeneratorFaults { get; set; }

          public DbSet<Notification> Notifications { get; set; }

          protected override void OnModelCreating(ModelBuilder modelBuilder)
          {
               base.OnModelCreating(modelBuilder);

               modelBuilder.Entity<User>()
                   .HasIndex(u => u.Email)
                   .IsUnique();

               modelBuilder.Entity<User>()
                   .Property(u => u.AvatarUrl)
                   .HasMaxLength(300);

               modelBuilder.Entity<User>()
                   .Property(u => u.Phone)
                   .HasMaxLength(20);

               // Technicians sign in to the mobile app with this number, so it has to name one
               // person. Filtered, because most staff never fill it in.
               modelBuilder.Entity<User>()
                   .HasIndex(u => u.Phone)
                   .IsUnique()
                   .HasFilter("[Phone] IS NOT NULL");

               modelBuilder.Entity<User>()
                   .HasOne(u => u.Role)
                   .WithMany(r => r.Users)
                   .HasForeignKey(u => u.RoleId)
                   .OnDelete(DeleteBehavior.Restrict);

               modelBuilder.Entity<User>()
                   .HasOne(u => u.Owner)
                   .WithMany()
                   .HasForeignKey(u => u.OwnerId)
                   .OnDelete(DeleteBehavior.Restrict);

               modelBuilder.Entity<Role>(entity =>
               {
                    entity.Property(r => r.Name).HasMaxLength(50);
                    entity.HasIndex(r => r.Name).IsUnique();

                    entity.HasData(
                         new { Id = 1, Name = "Admin" },
                         new { Id = 2, Name = "GeneratorOwner" });
               });

               modelBuilder.Entity<Subscriber>()
                .HasOne(s => s.Building)
                .WithMany(b => b.Subscribers)
                .HasForeignKey(s => s.BuildingId)
                .OnDelete(DeleteBehavior.SetNull);

               modelBuilder.Entity<Building>()
                .HasOne(b => b.CreatedByUser)
                .WithMany()
                .HasForeignKey(b => b.CreatedByUserId)
                .OnDelete(DeleteBehavior.SetNull);

               modelBuilder.Entity<Subscriber>()
                .HasOne(s => s.Owner)
                .WithMany()
                .HasForeignKey(s => s.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

               modelBuilder.Entity<SubscriberAccount>()
                .Property(a => a.Phone)
                .HasMaxLength(20);

               modelBuilder.Entity<SubscriberAccount>()
                .HasIndex(a => a.Phone)
                .IsUnique();

               modelBuilder.Entity<Subscriber>()
                .HasOne(s => s.Account)
                .WithMany(a => a.Subscriptions)
                .HasForeignKey(s => s.AccountId)
                .OnDelete(DeleteBehavior.Restrict);

               modelBuilder.Entity<AuthThrottle>()
                .Property(t => t.Scope)
                .HasMaxLength(30);

               modelBuilder.Entity<AuthThrottle>()
                .Property(t => t.ClientIp)
                .HasMaxLength(45);

               modelBuilder.Entity<AuthThrottle>()
                .HasIndex(t => new { t.Scope, t.AccountId, t.ClientIp })
                .IsUnique();

               modelBuilder.Entity<AuditLog>(entity =>
               {
                    entity.Property(a => a.Action).HasMaxLength(60);
                    entity.Property(a => a.ActorType).HasMaxLength(20);
                    entity.Property(a => a.ActorName).HasMaxLength(256);
                    entity.Property(a => a.TargetType).HasMaxLength(40);
                    entity.Property(a => a.Details).HasMaxLength(1000);
                    entity.Property(a => a.ClientIp).HasMaxLength(45);
                    entity.HasIndex(a => a.OccurredAt);
               });

               modelBuilder.Entity<Generator>(entity =>
               {
                    entity.Property(g => g.Name).HasMaxLength(100);
                    entity.Property(g => g.BrandModel).HasMaxLength(100);
                    entity.Property(g => g.ControllerModel).HasMaxLength(100);
                    entity.Property(g => g.PhaseType).HasMaxLength(20);
                    entity.Property(g => g.Status).HasMaxLength(20);
                    entity.Property(g => g.CapacityKva).HasPrecision(10, 2);
                    entity.Property(g => g.TotalAmpsAvailable).HasPrecision(10, 2);
                    entity.Property(g => g.PricePerAmpMonthly).HasPrecision(10, 2);

                    entity.HasOne(g => g.Building)
                         .WithMany(b => b.Generators)
                         .HasForeignKey(g => g.BuildingId)
                         .OnDelete(DeleteBehavior.SetNull);

                    entity.HasOne(g => g.Owner)
                         .WithMany()
                         .HasForeignKey(g => g.OwnerId)
                         .OnDelete(DeleteBehavior.Restrict);
               });

               modelBuilder.Entity<Subscriber>()
                .Property(s => s.AmpereAllocation)
                .HasPrecision(10, 2);

               modelBuilder.Entity<Subscriber>()
                .HasOne(s => s.Generator)
                .WithMany(g => g.Subscribers)
                .HasForeignKey(s => s.GeneratorId)
                .OnDelete(DeleteBehavior.ClientSetNull);

               modelBuilder.Entity<FuelLog>(entity =>
               {
                    entity.Property(f => f.LitersAdded).HasPrecision(10, 2);
                    entity.Property(f => f.Cost).HasPrecision(18, 2);
                    entity.Property(f => f.Notes).HasMaxLength(500);

                    entity.HasIndex(f => new { f.GeneratorId, f.Date });

                    entity.HasOne(f => f.Generator)
                         .WithMany(g => g.FuelLogs)
                         .HasForeignKey(f => f.GeneratorId)
                         .OnDelete(DeleteBehavior.Cascade);

                    entity.HasOne(f => f.RecordedByUser)
                         .WithMany()
                         .HasForeignKey(f => f.RecordedByUserId)
                         .OnDelete(DeleteBehavior.Restrict);
               });

               modelBuilder.Entity<ReadingLog>(entity =>
               {
                    entity.Property(r => r.RunHours).HasPrecision(10, 1);
                    entity.Property(r => r.OilStatus).HasMaxLength(20);
                    entity.Property(r => r.TempC).HasPrecision(5, 1);

                    entity.HasIndex(r => new { r.GeneratorId, r.Date });

                    entity.HasOne(r => r.Generator)
                         .WithMany(g => g.ReadingLogs)
                         .HasForeignKey(r => r.GeneratorId)
                         .OnDelete(DeleteBehavior.Cascade);

                    entity.HasOne(r => r.RecordedByUser)
                         .WithMany()
                         .HasForeignKey(r => r.RecordedByUserId)
                         .OnDelete(DeleteBehavior.Restrict);
               });

               modelBuilder.Entity<Invoice>(entity =>
               {
                    entity.Property(i => i.AmpereAllocation).HasPrecision(10, 2);
                    entity.Property(i => i.RatePerAmp).HasPrecision(10, 2);
                    entity.Property(i => i.Amount).HasPrecision(18, 2);
                    entity.Property(i => i.Status).HasMaxLength(20);
                    entity.Property(i => i.Notes).HasMaxLength(500);

                    entity.HasIndex(i => new { i.SubscriberId, i.PeriodStart }).IsUnique();

                    entity.HasOne(i => i.Subscriber)
                         .WithMany()
                         .HasForeignKey(i => i.SubscriberId)
                         .OnDelete(DeleteBehavior.Restrict);

                    entity.HasOne(i => i.Generator)
                         .WithMany()
                         .HasForeignKey(i => i.GeneratorId)
                         .OnDelete(DeleteBehavior.Restrict);
               });

               modelBuilder.Entity<Payment>(entity =>
               {
                    entity.Property(p => p.Amount).HasPrecision(18, 2);
                    entity.Property(p => p.Method).HasMaxLength(20);
                    entity.Property(p => p.Notes).HasMaxLength(500);

                    entity.HasOne(p => p.Invoice)
                         .WithMany(i => i.Payments)
                         .HasForeignKey(p => p.InvoiceId)
                         .OnDelete(DeleteBehavior.Cascade);

                    entity.HasOne(p => p.RecordedByUser)
                         .WithMany()
                         .HasForeignKey(p => p.RecordedByUserId)
                         .OnDelete(DeleteBehavior.Restrict);
               });

               modelBuilder.Entity<MaintenanceSchedule>(entity =>
               {
                    entity.Property(s => s.Type).HasMaxLength(30);
                    entity.Property(s => s.Description).HasMaxLength(500);
                    entity.Property(s => s.IntervalHours).HasPrecision(10, 1);
                    entity.Property(s => s.LastServiceHours).HasPrecision(10, 1);
                    entity.Property(s => s.NextDueHours).HasPrecision(10, 1);

                    entity.HasIndex(s => new { s.GeneratorId, s.IsActive });

                    entity.HasOne(s => s.Generator)
                         .WithMany(g => g.MaintenanceSchedules)
                         .HasForeignKey(s => s.GeneratorId)
                         .OnDelete(DeleteBehavior.Cascade);
               });

               modelBuilder.Entity<MaintenanceRecord>(entity =>
               {
                    entity.Property(r => r.Type).HasMaxLength(30);
                    entity.Property(r => r.Status).HasMaxLength(20);
                    entity.Property(r => r.Description).HasMaxLength(500);
                    entity.Property(r => r.Notes).HasMaxLength(1000);
                    entity.Property(r => r.RunHoursAtService).HasPrecision(10, 1);
                    entity.Property(r => r.LaborCost).HasPrecision(18, 2);
                    entity.Property(r => r.OtherCost).HasPrecision(18, 2);

                    entity.HasIndex(r => new { r.GeneratorId, r.ScheduledDate });
                    entity.HasIndex(r => new { r.TechnicianUserId, r.Status });

                    entity.HasOne(r => r.Generator)
                         .WithMany(g => g.MaintenanceRecords)
                         .HasForeignKey(r => r.GeneratorId)
                         .OnDelete(DeleteBehavior.Cascade);

                    // ClientSetNull on both optional links: a generator already cascades to
                    // schedules, faults and records, and SQL Server rejects the second path.
                    entity.HasOne(r => r.Schedule)
                         .WithMany(s => s.Records)
                         .HasForeignKey(r => r.ScheduleId)
                         .OnDelete(DeleteBehavior.ClientSetNull);

                    entity.HasOne(r => r.Fault)
                         .WithMany(f => f.Records)
                         .HasForeignKey(r => r.FaultId)
                         .OnDelete(DeleteBehavior.ClientSetNull);

                    entity.HasOne(r => r.TechnicianUser)
                         .WithMany()
                         .HasForeignKey(r => r.TechnicianUserId)
                         .OnDelete(DeleteBehavior.Restrict);

                    entity.HasOne(r => r.CreatedByUser)
                         .WithMany()
                         .HasForeignKey(r => r.CreatedByUserId)
                         .OnDelete(DeleteBehavior.Restrict);
               });

               modelBuilder.Entity<MaintenancePart>(entity =>
               {
                    entity.Property(p => p.Category).HasMaxLength(20);
                    entity.Property(p => p.Name).HasMaxLength(120);
                    entity.Property(p => p.Quantity).HasPrecision(10, 2);
                    entity.Property(p => p.UnitCost).HasPrecision(18, 2);

                    entity.HasOne(p => p.MaintenanceRecord)
                         .WithMany(r => r.Parts)
                         .HasForeignKey(p => p.MaintenanceRecordId)
                         .OnDelete(DeleteBehavior.Cascade);
               });

               modelBuilder.Entity<MaintenanceDocument>(entity =>
               {
                    entity.Property(d => d.DocumentType).HasMaxLength(20);
                    entity.Property(d => d.FileName).HasMaxLength(255);
                    entity.Property(d => d.FileUrl).HasMaxLength(300);
                    entity.Property(d => d.ContentType).HasMaxLength(100);

                    entity.HasOne(d => d.MaintenanceRecord)
                         .WithMany(r => r.Documents)
                         .HasForeignKey(d => d.MaintenanceRecordId)
                         .OnDelete(DeleteBehavior.Cascade);

                    entity.HasOne(d => d.UploadedByUser)
                         .WithMany()
                         .HasForeignKey(d => d.UploadedByUserId)
                         .OnDelete(DeleteBehavior.Restrict);
               });

               modelBuilder.Entity<GeneratorFault>(entity =>
               {
                    entity.Property(f => f.Code).HasMaxLength(40);
                    entity.Property(f => f.Description).HasMaxLength(500);
                    entity.Property(f => f.Severity).HasMaxLength(20);
                    entity.Property(f => f.Status).HasMaxLength(20);
                    entity.Property(f => f.Notes).HasMaxLength(1000);

                    entity.HasIndex(f => new { f.GeneratorId, f.Status });
                    entity.HasIndex(f => f.DetectedAt);

                    entity.HasOne(f => f.Generator)
                         .WithMany(g => g.Faults)
                         .HasForeignKey(f => f.GeneratorId)
                         .OnDelete(DeleteBehavior.Cascade);

                    entity.HasOne(f => f.ReportedByUser)
                         .WithMany()
                         .HasForeignKey(f => f.ReportedByUserId)
                         .OnDelete(DeleteBehavior.Restrict);
               });

               modelBuilder.Entity<Notification>(entity =>
               {
                    entity.Property(n => n.Type).HasMaxLength(60);
                    entity.Property(n => n.Severity).HasMaxLength(20);
                    entity.Property(n => n.TargetType).HasMaxLength(40);
                    entity.Property(n => n.DedupeKey).HasMaxLength(120);

                    entity.HasIndex(n => new { n.RecipientUserId, n.ReadAt });

                    // DedupeKey leads so the sweep's key-only lookups can seek on it.
                    entity.HasIndex(n => new { n.DedupeKey, n.RecipientUserId })
                         .IsUnique()
                         .HasFilter("[DedupeKey] IS NOT NULL");

                    entity.HasOne(n => n.RecipientUser)
                         .WithMany()
                         .HasForeignKey(n => n.RecipientUserId)
                         .OnDelete(DeleteBehavior.Cascade);
               });
          }
     }
}
