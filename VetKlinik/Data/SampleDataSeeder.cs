using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

/// <summary>
/// Demo ve test için örnek veri ekler. Veritabanında hiç klinik yoksa (boş veritabanı) çalışır,
/// varsa hiçbir şeye dokunmaz; böylece tekrar çalışınca veri çoğalmaz.
/// Hekimlerin giriş hesabı yoktur (UserId boş); hesaplar admin panelinden bağlanır.
/// Demo üye hesabı yalnızca bu örnek veri içindir, gerçek bir kişiye veya hesaba ait değildir.
/// </summary>
public static class SampleDataSeeder
{
    // README'de de yazılacak herkese açık demo hesabı (".test" alan adı gerçek bir posta adresi olamaz).
    public const string DemoMemberEmail = "demo.uye@vetklinik.test";
    public const string DemoMemberPassword = "Demo123";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        if (await db.Clinics.AnyAsync())
        {
            return;
        }

        // Hepsi ya da hiçbiri: yarıda hata olursa sonraki açılışta baştan denenebilsin.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var clinic = new Clinic
        {
            Name = "Pati Veteriner Kliniği",
            Address = "Serdivan, Sakarya",
            Phone = "0264 000 00 00"
        };

        // Pazartesi-Cumartesi 09:00-18:00, Pazar kapalı.
        foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                                    DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday })
        {
            clinic.WorkingHours.Add(new ClinicWorkingHour
            {
                DayOfWeek = day,
                OpenTime = new TimeOnly(9, 0),
                CloseTime = new TimeOnly(18, 0)
            });
        }
        clinic.WorkingHours.Add(new ClinicWorkingHour
        {
            DayOfWeek = DayOfWeek.Sunday,
            OpenTime = new TimeOnly(0, 0),
            CloseTime = new TimeOnly(0, 0),
            IsClosed = true
        });

        var examination = NewService(clinic, "Muayene", "Genel sağlık muayenesi", 30, 500m);
        var vaccine = NewService(clinic, "Aşı", "Karma ve kuduz aşısı uygulaması", 20, 300m);
        var neutering = NewService(clinic, "Kısırlaştırma", "Ameliyat ve ameliyat sonrası kontrol", 90, 3000m);
        var dental = NewService(clinic, "Diş Temizliği", "Diş taşı temizliği", 60, 1500m);
        var grooming = NewService(clinic, "Tıraş ve Bakım", "Tıraş, banyo ve tırnak bakımı", 45, 600m);

        var smallAnimal = new Specialty { Name = "Küçük Hayvan" };
        var exotic = new Specialty { Name = "Egzotik Hayvan" };
        var surgery = new Specialty { Name = "Cerrahi" };
        var dermatology = new Specialty { Name = "Dermatoloji" };

        var vet1 = NewVeterinarian(clinic, "Dr. Ayşe Yılmaz",
            new[] { smallAnimal, dermatology },
            new[] { examination, vaccine, grooming },
            new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday },
            new TimeOnly(9, 0), new TimeOnly(13, 0));

        var vet2 = NewVeterinarian(clinic, "Dr. Mehmet Kaya",
            new[] { surgery, smallAnimal },
            new[] { examination, neutering, dental },
            new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday, DayOfWeek.Saturday },
            new TimeOnly(10, 0), new TimeOnly(17, 0));

        var vet3 = NewVeterinarian(clinic, "Dr. Elif Demir",
            new[] { exotic },
            new[] { examination, vaccine },
            new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Saturday },
            new TimeOnly(13, 0), new TimeOnly(18, 0));

        db.Clinics.Add(clinic);
        db.Veterinarians.AddRange(vet1, vet2, vet3);
        await db.SaveChangesAsync();

        var member = await CreateDemoMemberAsync(services.GetRequiredService<UserManager<ApplicationUser>>());
        AddDemoPetsAndHistory(db, member.Id, vet1, examination);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static async Task<ApplicationUser> CreateDemoMemberAsync(UserManager<ApplicationUser> userManager)
    {
        var member = await userManager.FindByEmailAsync(DemoMemberEmail);
        if (member is not null)
        {
            return member;
        }

        member = new ApplicationUser { UserName = DemoMemberEmail, Email = DemoMemberEmail, FullName = "Demo Üye" };
        var result = await userManager.CreateAsync(member, DemoMemberPassword);
        if (result.Succeeded)
        {
            result = await userManager.AddToRoleAsync(member, AppRoles.Member);
        }

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "Demo üye oluşturulamadı: " + string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        return member;
    }

    // İki hayvan, biri onaylı biri tamamlanmış iki geçmiş randevu ve üç aşı kaydı.
    // Tarihler bugüne göre hesaplanır; geçmiş randevu servis kurallarıyla oluşturulamayacağı için doğrudan eklenir.
    private static void AddDemoPetsAndHistory(ApplicationDbContext db, string ownerId, Veterinarian vet, Service service)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var cat = new Pet
        {
            Name = "Boncuk", Species = "Kedi", Breed = "Tekir",
            BirthDate = today.AddYears(-3), WeightKg = 4.2m, OwnerId = ownerId
        };
        var dog = new Pet
        {
            Name = "Karabaş", Species = "Köpek", Breed = "Kangal",
            BirthDate = today.AddYears(-5), WeightKg = 38m, OwnerId = ownerId
        };

        // Hekim hafta içi 09:00-13:00 çalışıyor: bugünden önceki son hafta içi gün ve ondan bir hafta öncesi.
        var lastWorkday = today.AddDays(-1);
        while (lastWorkday.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            lastWorkday = lastWorkday.AddDays(-1);
        }

        // Onaylı ve saati geçmiş: hekim "Muayeneyi Tamamla"yı deneyebilsin.
        var approved = NewAppointment(cat, vet, service, lastWorkday, new TimeOnly(10, 0),
            AppointmentStatus.Approved, "İştahı azaldı.");

        var completed = NewAppointment(dog, vet, service, lastWorkday.AddDays(-7), new TimeOnly(11, 0),
            AppointmentStatus.Completed, "Yıllık kontrol.");
        completed.ExaminationNote = new ExaminationNote
        {
            Diagnosis = "Genel durumu iyi, hafif diş taşı.",
            Treatment = "Diş temizliği önerildi.",
            Notes = "Bir yıl sonra kontrol.",
            CreatedAt = completed.Date.ToDateTime(completed.EndTime)
        };

        db.Pets.AddRange(cat, dog);
        db.Appointments.AddRange(approved, completed);
        db.Vaccinations.AddRange(
            // yaklaşan doz (30 günden az kaldı)
            new Vaccination { Pet = cat, VaccineName = "Karma Aşı", AdministeredDate = today.AddDays(-355), NextDoseDate = today.AddDays(10) },
            // gecikmiş doz
            new Vaccination { Pet = dog, VaccineName = "Kuduz", AdministeredDate = today.AddDays(-400), NextDoseDate = today.AddDays(-35) },
            // zamanı gelmemiş doz
            new Vaccination { Pet = cat, VaccineName = "Kuduz", AdministeredDate = today.AddDays(-60), NextDoseDate = today.AddDays(305) });
    }

    private static Appointment NewAppointment(
        Pet pet, Veterinarian vet, Service service, DateOnly date, TimeOnly start, AppointmentStatus status, string note) =>
        new()
        {
            Pet = pet,
            Veterinarian = vet,
            Service = service,
            Date = date,
            StartTime = start,
            EndTime = start.AddMinutes(service.DurationMinutes),
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = status,
            OwnerNote = note,
            CreatedAt = date.AddDays(-3).ToDateTime(new TimeOnly(9, 0))
        };

    private static Service NewService(Clinic clinic, string name, string description, int minutes, decimal price)
    {
        var service = new Service
        {
            Name = name,
            Description = description,
            DurationMinutes = minutes,
            Price = price,
            Clinic = clinic
        };
        clinic.Services.Add(service);
        return service;
    }

    private static Veterinarian NewVeterinarian(
        Clinic clinic,
        string fullName,
        IEnumerable<Specialty> specialties,
        IEnumerable<Service> services,
        IEnumerable<DayOfWeek> days,
        TimeOnly start,
        TimeOnly end)
    {
        var vet = new Veterinarian { FullName = fullName, Clinic = clinic };

        foreach (var specialty in specialties)
        {
            vet.VeterinarianSpecialties.Add(new VeterinarianSpecialty { Specialty = specialty });
        }

        foreach (var service in services)
        {
            vet.VeterinarianServices.Add(new VeterinarianService { Service = service });
        }

        foreach (var day in days)
        {
            vet.AvailabilitySlots.Add(new AvailabilitySlot { DayOfWeek = day, StartTime = start, EndTime = end });
        }

        return vet;
    }
}
