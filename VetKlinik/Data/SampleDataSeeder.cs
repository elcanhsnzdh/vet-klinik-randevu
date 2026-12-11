using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

/// <summary>
/// Demo ve test için örnek klinik verisi ekler. Veritabanında hiç klinik yoksa çalışır,
/// varsa hiçbir şeye dokunmaz. Hekimlerin giriş hesabı yoktur (UserId boş); parola kodda tutulmaz,
/// hesaplar admin panelinden bağlanır.
/// </summary>
public static class SampleDataSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db)
    {
        if (await db.Clinics.AnyAsync())
        {
            return;
        }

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
    }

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
