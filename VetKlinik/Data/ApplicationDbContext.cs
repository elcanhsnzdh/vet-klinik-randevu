using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ClinicWorkingHour> ClinicWorkingHours => Set<ClinicWorkingHour>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianSpecialty> VeterinarianSpecialties => Set<VeterinarianSpecialty>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<AvailabilitySlot> AvailabilitySlots => Set<AvailabilitySlot>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<Vaccination> Vaccinations => Set<Vaccination>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ExaminationNote> ExaminationNotes => Set<ExaminationNote>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity tablolarının yapılandırması için önce base çağrılmalı.
        base.OnModelCreating(builder);

        // Klinik ve çalışma saatleri
        builder.Entity<ClinicWorkingHour>(e =>
        {
            e.HasOne(w => w.Clinic)
                .WithMany(c => c.WorkingHours)
                .HasForeignKey(w => w.ClinicId)
                .OnDelete(DeleteBehavior.Cascade); // klinikten bağımsız anlamı yok

            e.HasIndex(w => new { w.ClinicId, w.DayOfWeek }).IsUnique();
        });

        // Hizmet
        builder.Entity<Service>(e =>
        {
            e.Property(s => s.Price).HasPrecision(10, 2);

            e.HasOne(s => s.Clinic)
                .WithMany(c => c.Services)
                .HasForeignKey(s => s.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Hekim
        builder.Entity<Veterinarian>(e =>
        {
            e.HasOne(v => v.Clinic)
                .WithMany(c => c.Veterinarians)
                .HasForeignKey(v => v.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(v => v.User)
                .WithMany()
                .HasForeignKey(v => v.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(v => v.UserId);
        });

        builder.Entity<Specialty>(e =>
        {
            e.HasIndex(s => s.Name).IsUnique();
        });

        // Hekim <-> Uzmanlık (çoka-çok, açık ara tablo)
        builder.Entity<VeterinarianSpecialty>(e =>
        {
            e.HasOne(vs => vs.Veterinarian)
                .WithMany(v => v.VeterinarianSpecialties)
                .HasForeignKey(vs => vs.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade); // yalnızca bağlantı satırı silinir

            e.HasOne(vs => vs.Specialty)
                .WithMany(s => s.VeterinarianSpecialties)
                .HasForeignKey(vs => vs.SpecialtyId)
                .OnDelete(DeleteBehavior.Restrict); // kullanımdaki uzmanlık silinemez
        });

        // Hekim <-> Hizmet (çoka-çok, açık ara tablo)
        builder.Entity<VeterinarianService>(e =>
        {
            e.HasOne(vs => vs.Veterinarian)
                .WithMany(v => v.VeterinarianServices)
                .HasForeignKey(vs => vs.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade); // yalnızca bağlantı satırı silinir

            e.HasOne(vs => vs.Service)
                .WithMany(s => s.VeterinarianServices)
                .HasForeignKey(vs => vs.ServiceId)
                .OnDelete(DeleteBehavior.Restrict); // hekimlere atanmış hizmet silinemez
        });

        // Müsaitlik
        builder.Entity<AvailabilitySlot>(e =>
        {
            e.HasOne(a => a.Veterinarian)
                .WithMany(v => v.AvailabilitySlots)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade); // hekimden bağımsız anlamı yok

            e.HasIndex(a => new { a.VeterinarianId, a.DayOfWeek });
        });

        // Hayvan ve sahibi
        builder.Entity<Pet>(e =>
        {
            e.Property(p => p.WeightKg).HasPrecision(6, 2);

            e.HasOne(p => p.Owner)
                .WithMany(u => u.Pets)
                .HasForeignKey(p => p.OwnerId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(p => p.OwnerId);
        });

        // Aşı
        builder.Entity<Vaccination>(e =>
        {
            e.HasOne(v => v.Pet)
                .WithMany(p => p.Vaccinations)
                .HasForeignKey(v => v.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(v => v.NextDoseDate);
        });

        // Randevu
        builder.Entity<Appointment>(e =>
        {
            e.Property(a => a.Price).HasPrecision(10, 2);

            e.HasOne(a => a.Pet)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(a => a.Veterinarian)
                .WithMany(v => v.Appointments)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(a => a.Service)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            // Çakışma ve uygun saat sorguları hekim + gün üzerinden yapılır.
            e.HasIndex(a => new { a.VeterinarianId, a.Date });
        });

        // Muayene notu (randevu başına en fazla bir)
        builder.Entity<ExaminationNote>(e =>
        {
            e.HasOne(n => n.Appointment)
                .WithOne(a => a.ExaminationNote)
                .HasForeignKey<ExaminationNote>(n => n.AppointmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
