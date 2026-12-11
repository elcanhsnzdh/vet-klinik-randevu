using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class ClinicService : IClinicService
{
    private readonly ApplicationDbContext _db;

    public ClinicService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<Clinic>> GetAllAsync() =>
        _db.Clinics
            .AsNoTracking()
            .Include(c => c.WorkingHours)
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .OrderBy(c => c.Name)
            .ToListAsync();

    public Task<Clinic?> GetByIdAsync(int id) =>
        _db.Clinics.Include(c => c.WorkingHours).FirstOrDefaultAsync(c => c.Id == id);

    public async Task<OperationResult> CreateAsync(Clinic clinic)
    {
        var check = await ValidateAsync(clinic);
        if (!check.Succeeded)
        {
            return check;
        }

        clinic.Name = clinic.Name.Trim();
        _db.Clinics.Add(clinic);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(Clinic clinic)
    {
        var existing = await _db.Clinics.Include(c => c.WorkingHours).FirstOrDefaultAsync(c => c.Id == clinic.Id);
        if (existing is null)
        {
            return OperationResult.Fail("Klinik bulunamadı.");
        }

        var check = await ValidateAsync(clinic);
        if (!check.Succeeded)
        {
            return check;
        }

        existing.Name = clinic.Name.Trim();
        existing.Address = clinic.Address;
        existing.Phone = clinic.Phone;

        foreach (var incoming in clinic.WorkingHours)
        {
            var row = existing.WorkingHours.FirstOrDefault(w => w.DayOfWeek == incoming.DayOfWeek);
            if (row is null)
            {
                existing.WorkingHours.Add(new ClinicWorkingHour
                {
                    DayOfWeek = incoming.DayOfWeek,
                    IsClosed = incoming.IsClosed,
                    OpenTime = incoming.OpenTime,
                    CloseTime = incoming.CloseTime
                });
            }
            else
            {
                row.IsClosed = incoming.IsClosed;
                row.OpenTime = incoming.OpenTime;
                row.CloseTime = incoming.CloseTime;
            }
        }

        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int id)
    {
        var clinic = await _db.Clinics.FirstOrDefaultAsync(c => c.Id == id);
        if (clinic is null)
        {
            return OperationResult.Fail("Klinik bulunamadı.");
        }

        if (await _db.Services.AnyAsync(s => s.ClinicId == id) || await _db.Veterinarians.AnyAsync(v => v.ClinicId == id))
        {
            return OperationResult.Fail("Bu kliniğe bağlı hizmet veya hekim var, silinemez.");
        }

        _db.Clinics.Remove(clinic);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    // Ad benzersiz olmalı; her gün en fazla bir kez girilmeli; açık günlerde kapanış açılıştan sonra olmalı.
    private async Task<OperationResult> ValidateAsync(Clinic clinic)
    {
        var name = clinic.Name.Trim().ToLower();
        if (await _db.Clinics.AnyAsync(c => c.Id != clinic.Id && c.Name.ToLower() == name))
        {
            return OperationResult.Fail("Bu adda bir klinik zaten var.");
        }

        if (clinic.WorkingHours.GroupBy(w => w.DayOfWeek).Any(g => g.Count() > 1))
        {
            return OperationResult.Fail("Aynı gün için birden fazla çalışma saati girilemez.");
        }

        foreach (var hour in clinic.WorkingHours)
        {
            // Kuralın kendisi ClinicWorkingHour.Validate içinde; burada tekrar yazılmaz.
            var error = hour.Validate(new System.ComponentModel.DataAnnotations.ValidationContext(hour)).FirstOrDefault();
            if (error is not null)
            {
                return OperationResult.Fail($"{TurkishDays.Name(hour.DayOfWeek)}: {error.ErrorMessage}");
            }
        }

        return OperationResult.Ok();
    }
}
