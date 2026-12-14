using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class VaccinationService : IVaccinationService
{
    private readonly ApplicationDbContext _db;

    public VaccinationService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<Vaccination>> GetAllAsync() =>
        _db.Vaccinations
            .AsNoTracking()
            .Include(v => v.Pet).ThenInclude(p => p!.Owner)
            .OrderByDescending(v => v.AdministeredDate)
            .ToListAsync();

    public Task<List<Vaccination>> GetForOwnerAsync(string ownerId) =>
        _db.Vaccinations
            .AsNoTracking()
            .Include(v => v.Pet)
            .Where(v => v.Pet!.OwnerId == ownerId)
            .OrderBy(v => v.Pet!.Name).ThenByDescending(v => v.AdministeredDate)
            .ToListAsync();

    public Task<List<Vaccination>> GetForPetAsync(int petId) =>
        _db.Vaccinations.AsNoTracking()
            .Where(v => v.PetId == petId)
            .OrderByDescending(v => v.AdministeredDate)
            .ToListAsync();

    public List<Vaccination> GetUpcoming(IEnumerable<Vaccination> history) =>
        history
            .GroupBy(v => v.VaccineName.ToLower())
            .Select(g => g.OrderByDescending(v => v.AdministeredDate).First())
            .Where(v => v.NextDoseDate != null)
            .OrderBy(v => v.NextDoseDate)
            .ToList();

    public Task<Vaccination?> GetByIdAsync(int id) =>
        _db.Vaccinations.Include(v => v.Pet).ThenInclude(p => p!.Owner).FirstOrDefaultAsync(v => v.Id == id);

    public Task<List<Pet>> GetPetsAsync() =>
        _db.Pets.AsNoTracking().Include(p => p.Owner).OrderBy(p => p.Owner!.FullName).ThenBy(p => p.Name).ToListAsync();

    public async Task<OperationResult> CreateAsync(Vaccination vaccination)
    {
        var check = await ValidateAsync(vaccination);
        if (!check.Succeeded)
        {
            return check;
        }

        vaccination.VaccineName = vaccination.VaccineName.Trim();
        _db.Vaccinations.Add(vaccination);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(Vaccination vaccination)
    {
        var existing = await _db.Vaccinations.FirstOrDefaultAsync(v => v.Id == vaccination.Id);
        if (existing is null)
        {
            return OperationResult.Fail("Aşı kaydı bulunamadı.");
        }

        var check = await ValidateAsync(vaccination);
        if (!check.Succeeded)
        {
            return check;
        }

        existing.PetId = vaccination.PetId;
        existing.VaccineName = vaccination.VaccineName.Trim();
        existing.AdministeredDate = vaccination.AdministeredDate;
        existing.NextDoseDate = vaccination.NextDoseDate;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int id)
    {
        var vaccination = await _db.Vaccinations.FirstOrDefaultAsync(v => v.Id == id);
        if (vaccination is null)
        {
            return OperationResult.Fail("Aşı kaydı bulunamadı.");
        }

        _db.Vaccinations.Remove(vaccination);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    // Hayvan var olmalı; yapıldığı tarih gelecekte olamaz; sonraki doz yapıldığı tarihten sonra olmalı.
    private async Task<OperationResult> ValidateAsync(Vaccination vaccination)
    {
        if (!await _db.Pets.AnyAsync(p => p.Id == vaccination.PetId))
        {
            return OperationResult.Fail("Seçilen hayvan bulunamadı.");
        }

        if (vaccination.AdministeredDate > DateOnly.FromDateTime(DateTime.Today))
        {
            return OperationResult.Fail("Aşının yapıldığı tarih gelecekte olamaz.");
        }

        if (vaccination.NextDoseDate is { } next && next <= vaccination.AdministeredDate)
        {
            return OperationResult.Fail("Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.");
        }

        return OperationResult.Ok();
    }
}
