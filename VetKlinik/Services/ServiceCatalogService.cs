using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class ServiceCatalogService : IServiceCatalogService
{
    private readonly ApplicationDbContext _db;

    public ServiceCatalogService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<Service>> GetAllAsync() =>
        _db.Services
            .AsNoTracking()
            .Include(s => s.Clinic)
            .OrderBy(s => s.Clinic!.Name)
            .ThenBy(s => s.Name)
            .ToListAsync();

    public Task<Service?> GetByIdAsync(int id) =>
        _db.Services.Include(s => s.Clinic).FirstOrDefaultAsync(s => s.Id == id);

    public Task<List<Clinic>> GetClinicsAsync() =>
        _db.Clinics.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    public async Task<OperationResult> CreateAsync(Service service)
    {
        var check = await ValidateAsync(service);
        if (!check.Succeeded)
        {
            return check;
        }

        service.Name = service.Name.Trim();
        _db.Services.Add(service);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(Service service)
    {
        var existing = await _db.Services.FirstOrDefaultAsync(s => s.Id == service.Id);
        if (existing is null)
        {
            return OperationResult.Fail("Hizmet bulunamadı.");
        }

        var check = await ValidateAsync(service);
        if (!check.Succeeded)
        {
            return check;
        }

        existing.ClinicId = service.ClinicId;
        existing.Name = service.Name.Trim();
        existing.Description = service.Description;
        existing.DurationMinutes = service.DurationMinutes;
        existing.Price = service.Price;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int id)
    {
        var service = await _db.Services.FirstOrDefaultAsync(s => s.Id == id);
        if (service is null)
        {
            return OperationResult.Fail("Hizmet bulunamadı.");
        }

        // Geçmiş randevular ve hekim atamaları bozulmasın diye kullanımdaki hizmet silinemez.
        var inUse = await _db.Appointments.AnyAsync(a => a.ServiceId == id)
                    || await _db.VeterinarianServices.AnyAsync(vs => vs.ServiceId == id);
        if (inUse)
        {
            return OperationResult.Fail("Bu hizmet hekimlere atanmış veya randevularda kullanılıyor, silinemez.");
        }

        _db.Services.Remove(service);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    // Klinik var olmalı ve aynı klinikte aynı adlı ikinci hizmet olmamalı.
    private async Task<OperationResult> ValidateAsync(Service service)
    {
        if (!await _db.Clinics.AnyAsync(c => c.Id == service.ClinicId))
        {
            return OperationResult.Fail("Seçilen klinik bulunamadı.");
        }

        var name = service.Name.Trim().ToLower();
        var duplicate = await _db.Services.AnyAsync(s =>
            s.ClinicId == service.ClinicId && s.Id != service.Id && s.Name.ToLower() == name);
        return duplicate
            ? OperationResult.Fail("Bu klinikte aynı adlı bir hizmet zaten var.")
            : OperationResult.Ok();
    }
}
