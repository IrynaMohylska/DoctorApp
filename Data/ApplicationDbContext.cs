using DoctorApp.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DoctorApp.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Doctor> Doctors { get; set; }

        public DbSet<Schedule> Schedules { get; set; }

        public DbSet<WorkSchedule> WorkSchedules { get; set; }

        public DbSet<ServiceCategory> ServiceCategories { get; set; }

        public DbSet<MedicalService> MedicalServices { get; set; }

        public DbSet<CallbackRequest> CallbackRequests { get; set; }

        public DbSet<Appointment> Appointments { get; set; }

        public DbSet<AppointmentFile> AppointmentFiles { get; set; }

        public DbSet<SiteContent> SiteContents { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Ignore(u => u.EmailConfirmed);
                entity.Ignore(u => u.PhoneNumberConfirmed);
                entity.Ignore(u => u.TwoFactorEnabled);
                entity.Ignore(u => u.LockoutEnd);
                entity.Ignore(u => u.LockoutEnabled);
                entity.Ignore(u => u.AccessFailedCount);
            });

            builder.Entity<ServiceCategory>()
                .HasMany(c => c.Doctors)
                .WithOne(d => d.ServiceCategory)
                .HasForeignKey(d => d.ServiceCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Doctor>()
                .HasMany(d => d.Schedules)
                .WithOne(s => s.Doctor)
                .HasForeignKey(s => s.DoctorId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Doctor>()
                .HasMany(d => d.WorkSchedules)
                .WithOne(w => w.Doctor)
                .HasForeignKey(w => w.DoctorId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<WorkSchedule>()
                .HasMany(w => w.Slots)
                .WithOne(s => s.WorkSchedule)
                .HasForeignKey(s => s.WorkScheduleId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Doctor>()
                .HasMany(d => d.Appointments)
                .WithOne(a => a.Doctor)
                .HasForeignKey(a => a.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Schedule>()
                .HasOne(s => s.Appointment)
                .WithOne(a => a.Schedule)
                .HasForeignKey<Appointment>(a => a.ScheduleId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasOne(a => a.Patient)
                .WithMany()
                .HasForeignKey(a => a.PatientId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasOne(a => a.MedicalService)
                .WithMany(ms => ms.Appointments)
                .HasForeignKey(a => a.MedicalServiceId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<ServiceCategory>()
                .HasMany(c => c.Services)
                .WithOne(s => s.ServiceCategory)
                .HasForeignKey(s => s.ServiceCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<MedicalService>()
                .Property(ms => ms.Price)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Schedule>()
                .Property(s => s.IsAvailable)
                .HasDefaultValue(true);

            builder.Entity<Appointment>()
                .Property(a => a.Status)
                .HasDefaultValue("Заплановано");

            builder.Entity<Appointment>()
                .Property(a => a.CreatedAt)
                .HasDefaultValueSql("GETDATE()");

            builder.Entity<Appointment>()
                .HasMany(a => a.Files)
                .WithOne(f => f.Appointment)
                .HasForeignKey(f => f.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<AppointmentFile>()
                .Property(f => f.UploadedAt)
                .HasDefaultValueSql("GETDATE()");

            builder.Entity<CallbackRequest>()
                .Property(c => c.CreatedAt)
                .HasDefaultValueSql("GETDATE()");

            builder.Entity<SiteContent>()
                .HasIndex(c => c.Key)
                .IsUnique();
        }
    }
}
