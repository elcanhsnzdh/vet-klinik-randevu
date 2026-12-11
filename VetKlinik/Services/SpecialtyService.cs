using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class SpecialtyService : ISpecialtyService
{
    private readonly ApplicationDbContext _db;

    public SpecialtyService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<Specialty>> GetAllAsync() =>
        _db.Specialties.AsNoTracking().Include(s => s.VeterinarianSpecialties).OrderBy(s => s.Name).ToListAsync();

    public Task<Specialty?> GetByIdAsync(int id) =>
        _db.Specialties.FirstOrDefaultAsync(s => s.Id == id);

    public async Task<OperationResult> CreateAsync(Specialty specialty)
    {
        var check = await ValidateAsync(specialty);
        if (!check.Succeeded)
        {
            return check;
        }

        specialty.Name = specialty.Name.Trim();
        _db.Specialties.Add(specialty);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(Specialty specialty)
    {
        var existing = await _db.Specialties.FirstOrDefaultAsync(s => s.Id == specialty.Id);
        if (existing is null)
        {
            return OperationResult.Fail("Uzmanlık bulunamadı.");
        }

        var check = await ValidateAsync(specialty);
        if (!check.Succeeded)
        {
            return check;
        }

        existing.Name = specialty.Name.Trim();
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int id)
    {
        var specialty = await _db.Specialties.FirstOrDefaultAsync(s => s.Id == id);
        if (specialty is null)
        {
            return OperationResult.Fail("Uzmanlık bulunamadı.");
        }

        if (await _db.VeterinarianSpecialties.AnyAsync(vs => vs.SpecialtyId == id))
        {
            return OperationResult.Fail("Bu uzmanlık hekimlere atanmış, silinemez.");
        }

        _db.Specialties.Remove(specialty);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    private async Task<OperationResult> ValidateAsync(Specialty specialty)
    {
        var name = specialty.Name.Trim().ToLower();
        var duplicate = await _db.Specialties.AnyAsync(s => s.Id != specialty.Id && s.Name.ToLower() == name);
        return duplicate ? OperationResult.Fail("Bu adda bir uzmanlık zaten var.") : OperationResult.Ok();
    }
}
