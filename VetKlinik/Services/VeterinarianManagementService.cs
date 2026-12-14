using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class VeterinarianManagementService : IVeterinarianService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinarianManagementService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public Task<List<Veterinarian>> GetAllAsync() =>
        _db.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.VeterinarianSpecialties).ThenInclude(vs => vs.Specialty)
            .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.Service)
            .Include(v => v.AvailabilitySlots)
            .OrderBy(v => v.FullName)
            .ToListAsync();

    public Task<List<Veterinarian>> SearchAsync(int? specialtyId, int? serviceId) =>
        _db.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianSpecialties).ThenInclude(vs => vs.Specialty)
            .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.Service)
            .Where(v => specialtyId == null || v.VeterinarianSpecialties.Any(s => s.SpecialtyId == specialtyId))
            .Where(v => serviceId == null || v.VeterinarianServices.Any(s => s.ServiceId == serviceId))
            .OrderBy(v => v.FullName)
            .ToListAsync();

    public Task<Veterinarian?> GetByIdAsync(int id) =>
        _db.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.VeterinarianSpecialties).ThenInclude(vs => vs.Specialty)
            .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.Service)
            .Include(v => v.AvailabilitySlots)
            .FirstOrDefaultAsync(v => v.Id == id);

    public async Task<VeterinarianFormOptions> GetFormOptionsAsync() => new(
        await _db.Clinics.AsNoTracking().OrderBy(c => c.Name).ToListAsync(),
        await _db.Specialties.AsNoTracking().OrderBy(s => s.Name).ToListAsync(),
        await _db.Services.AsNoTracking().Include(s => s.Clinic).OrderBy(s => s.Clinic!.Name).ThenBy(s => s.Name).ToListAsync());

    public async Task<OperationResult> CreateAsync(VeterinarianInput input)
    {
        var check = await ValidateAsync(input);
        if (!check.Succeeded)
        {
            return check;
        }

        // Hesap ve hekim kaydı birlikte kaydedilir; biri başarısız olursa ikisi de geri alınır.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var account = await CreateAccountAsync(input);
        if (!account.Result.Succeeded)
        {
            return account.Result;
        }

        var vet = new Veterinarian
        {
            FullName = input.FullName.Trim(),
            ClinicId = input.ClinicId,
            UserId = account.UserId
        };
        foreach (var id in input.SpecialtyIds.Distinct())
        {
            vet.VeterinarianSpecialties.Add(new VeterinarianSpecialty { SpecialtyId = id });
        }
        foreach (var id in input.ServiceIds.Distinct())
        {
            vet.VeterinarianServices.Add(new VeterinarianService { ServiceId = id });
        }
        foreach (var slot in input.Slots)
        {
            vet.AvailabilitySlots.Add(CopySlot(slot));
        }

        _db.Veterinarians.Add(vet);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(int id, VeterinarianInput input)
    {
        var vet = await _db.Veterinarians
            .Include(v => v.VeterinarianSpecialties)
            .Include(v => v.VeterinarianServices)
            .Include(v => v.AvailabilitySlots)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null)
        {
            return OperationResult.Fail("Hekim bulunamadı.");
        }

        if (vet.ClinicId != input.ClinicId && await _db.Appointments.AnyAsync(a => a.VeterinarianId == id))
        {
            return OperationResult.Fail("Randevusu olan hekimin kliniği değiştirilemez.");
        }

        var check = await ValidateAsync(input);
        if (!check.Succeeded)
        {
            return check;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Hesap yalnızca henüz hesabı olmayan hekime burada açılır.
        if (vet.UserId is null)
        {
            var account = await CreateAccountAsync(input);
            if (!account.Result.Succeeded)
            {
                return account.Result;
            }
            vet.UserId = account.UserId;
        }

        vet.FullName = input.FullName.Trim();
        vet.ClinicId = input.ClinicId;

        // Çoka-çok satırlarında yalnızca farklar silinir/eklenir (aynı anahtarlı satır silinip yeniden eklenmesin).
        var wantedSpecialties = input.SpecialtyIds.Distinct().ToHashSet();
        _db.VeterinarianSpecialties.RemoveRange(vet.VeterinarianSpecialties.Where(vs => !wantedSpecialties.Contains(vs.SpecialtyId)));
        foreach (var specialtyId in wantedSpecialties.Where(s => vet.VeterinarianSpecialties.All(vs => vs.SpecialtyId != s)))
        {
            vet.VeterinarianSpecialties.Add(new VeterinarianSpecialty { SpecialtyId = specialtyId });
        }

        var wantedServices = input.ServiceIds.Distinct().ToHashSet();
        _db.VeterinarianServices.RemoveRange(vet.VeterinarianServices.Where(vs => !wantedServices.Contains(vs.ServiceId)));
        foreach (var serviceId in wantedServices.Where(s => vet.VeterinarianServices.All(vs => vs.ServiceId != s)))
        {
            vet.VeterinarianServices.Add(new VeterinarianService { ServiceId = serviceId });
        }

        // Müsaitlik satırlarının Id'si dışarıdan kullanılmıyor; hepsi yeniden yazılır.
        _db.AvailabilitySlots.RemoveRange(vet.AvailabilitySlots);
        foreach (var slot in input.Slots)
        {
            vet.AvailabilitySlots.Add(CopySlot(slot));
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int id)
    {
        var vet = await _db.Veterinarians.FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null)
        {
            return OperationResult.Fail("Hekim bulunamadı.");
        }

        if (await _db.Appointments.AnyAsync(a => a.VeterinarianId == id))
        {
            return OperationResult.Fail("Randevusu olan hekim silinemez.");
        }

        // Uzmanlık, hizmet ve müsaitlik satırları veritabanında birlikte silinir (Cascade); giriş hesabı silinmez.
        _db.Veterinarians.Remove(vet);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    // Klinik/uzmanlık/hizmet geçerli mi, hizmetler hekimin kliniğine mi ait, müsaitlik klinik saatlerine sığıyor mu.
    private async Task<OperationResult> ValidateAsync(VeterinarianInput input)
    {
        if (!await _db.Clinics.AnyAsync(c => c.Id == input.ClinicId))
        {
            return OperationResult.Fail("Seçilen klinik bulunamadı.");
        }

        var specialtyIds = input.SpecialtyIds.Distinct().ToList();
        if (await _db.Specialties.CountAsync(s => specialtyIds.Contains(s.Id)) != specialtyIds.Count)
        {
            return OperationResult.Fail("Seçilen uzmanlıklardan biri bulunamadı.");
        }

        var serviceIds = input.ServiceIds.Distinct().ToList();
        var services = await _db.Services.Where(s => serviceIds.Contains(s.Id)).ToListAsync();
        if (services.Count != serviceIds.Count)
        {
            return OperationResult.Fail("Seçilen hizmetlerden biri bulunamadı.");
        }
        if (services.Any(s => s.ClinicId != input.ClinicId))
        {
            return OperationResult.Fail("Hekim yalnızca kendi kliniğinin hizmetlerini verebilir.");
        }

        var clinicHours = await _db.ClinicWorkingHours.Where(w => w.ClinicId == input.ClinicId).ToListAsync();
        foreach (var slot in input.Slots)
        {
            var day = TurkishDays.Name(slot.DayOfWeek);

            // Bitişin başlangıçtan sonra olması kuralı AvailabilitySlot.Validate içinde; burada tekrar yazılmaz.
            var error = slot.Validate(new System.ComponentModel.DataAnnotations.ValidationContext(slot)).FirstOrDefault();
            if (error is not null)
            {
                return OperationResult.Fail($"{day}: {error.ErrorMessage}");
            }

            var hour = clinicHours.FirstOrDefault(h => h.DayOfWeek == slot.DayOfWeek);
            if (hour is null || hour.IsClosed)
            {
                return OperationResult.Fail($"{day}: klinik kapalı olduğu için müsaitlik girilemez.");
            }
            if (slot.StartTime < hour.OpenTime || slot.EndTime > hour.CloseTime)
            {
                return OperationResult.Fail(
                    $"{day}: müsaitlik, klinik çalışma saatleri ({hour.OpenTime:HH\\:mm}-{hour.CloseTime:HH\\:mm}) içinde olmalıdır.");
            }
        }

        var overlap = input.Slots.GroupBy(s => s.DayOfWeek).FirstOrDefault(g =>
            g.Any(a => g.Any(b => !ReferenceEquals(a, b) && a.StartTime < b.EndTime && a.EndTime > b.StartTime)));
        if (overlap is not null)
        {
            return OperationResult.Fail($"{TurkishDays.Name(overlap.Key)}: müsaitlik aralıkları çakışıyor.");
        }

        return OperationResult.Ok();
    }

    private async Task<(OperationResult Result, string? UserId)> CreateAccountAsync(VeterinarianInput input)
    {
        if (string.IsNullOrWhiteSpace(input.AccountEmail))
        {
            return (OperationResult.Ok(), null);
        }

        if (string.IsNullOrEmpty(input.AccountPassword))
        {
            return (OperationResult.Fail("Giriş hesabı için parola giriniz."), null);
        }

        var user = new ApplicationUser
        {
            UserName = input.AccountEmail.Trim(),
            Email = input.AccountEmail.Trim(),
            FullName = input.FullName.Trim()
        };

        var created = await _userManager.CreateAsync(user, input.AccountPassword);
        if (!created.Succeeded)
        {
            return (OperationResult.Fail(string.Join(" ", created.Errors.Select(e => e.Description))), null);
        }

        await _userManager.AddToRoleAsync(user, AppRoles.Veterinarian);
        return (OperationResult.Ok(), user.Id);
    }

    private static AvailabilitySlot CopySlot(AvailabilitySlot slot) => new()
    {
        DayOfWeek = slot.DayOfWeek,
        StartTime = slot.StartTime,
        EndTime = slot.EndTime
    };
}
