using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class PetService : IPetService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public PetService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public Task<List<Pet>> GetAllAsync() =>
        _db.Pets.AsNoTracking().Include(p => p.Owner).OrderBy(p => p.Owner!.FullName).ThenBy(p => p.Name).ToListAsync();

    public Task<Pet?> GetByIdAsync(int id) =>
        _db.Pets.Include(p => p.Owner).FirstOrDefaultAsync(p => p.Id == id);

    public async Task<List<ApplicationUser>> GetOwnersAsync() =>
        (await _userManager.GetUsersInRoleAsync(AppRoles.Member)).OrderBy(u => u.FullName).ToList();

    public async Task<OperationResult> CreateAsync(Pet pet)
    {
        var check = await ValidateAsync(pet);
        if (!check.Succeeded)
        {
            return check;
        }

        pet.Name = pet.Name.Trim();
        pet.Species = pet.Species.Trim();
        _db.Pets.Add(pet);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(Pet pet)
    {
        var existing = await _db.Pets.FirstOrDefaultAsync(p => p.Id == pet.Id);
        if (existing is null)
        {
            return OperationResult.Fail("Hayvan bulunamadı.");
        }

        var check = await ValidateAsync(pet);
        if (!check.Succeeded)
        {
            return check;
        }

        existing.Name = pet.Name.Trim();
        existing.Species = pet.Species.Trim();
        existing.Breed = pet.Breed;
        existing.BirthDate = pet.BirthDate;
        existing.WeightKg = pet.WeightKg;
        existing.OwnerId = pet.OwnerId;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int id)
    {
        var pet = await _db.Pets.FirstOrDefaultAsync(p => p.Id == id);
        if (pet is null)
        {
            return OperationResult.Fail("Hayvan bulunamadı.");
        }

        if (await _db.Appointments.AnyAsync(a => a.PetId == id) || await _db.Vaccinations.AnyAsync(v => v.PetId == id))
        {
            return OperationResult.Fail("Randevusu veya aşı kaydı olan hayvan silinemez.");
        }

        _db.Pets.Remove(pet);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public Task<List<Pet>> GetForOwnerAsync(string ownerId) =>
        _db.Pets.AsNoTracking().Where(p => p.OwnerId == ownerId).OrderBy(p => p.Name).ToListAsync();

    public Task<Pet?> GetOwnedByIdAsync(int id, string ownerId) =>
        _db.Pets.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);

    public Task<OperationResult> CreateForOwnerAsync(Pet pet, string ownerId)
    {
        pet.OwnerId = ownerId; // formdan gelen değer ne olursa olsun oturumdaki kullanıcı yazılır
        return CreateAsync(pet);
    }

    public async Task<OperationResult> UpdateForOwnerAsync(Pet pet, string ownerId)
    {
        if (await GetOwnedByIdAsync(pet.Id, ownerId) is null)
        {
            return OperationResult.Fail("Hayvan bulunamadı.");
        }

        pet.OwnerId = ownerId;
        return await UpdateAsync(pet);
    }

    public async Task<OperationResult> DeleteForOwnerAsync(int id, string ownerId)
    {
        if (await GetOwnedByIdAsync(id, ownerId) is null)
        {
            return OperationResult.Fail("Hayvan bulunamadı.");
        }

        return await DeleteAsync(id);
    }

    // Sahip var olmalı ve Üye rolünde olmalı; doğum tarihi gelecekte olamaz.
    private async Task<OperationResult> ValidateAsync(Pet pet)
    {
        var owner = await _userManager.FindByIdAsync(pet.OwnerId);
        if (owner is null || !await _userManager.IsInRoleAsync(owner, AppRoles.Member))
        {
            return OperationResult.Fail("Seçilen sahip bulunamadı.");
        }

        if (pet.BirthDate is { } birth && birth > DateOnly.FromDateTime(DateTime.Today))
        {
            return OperationResult.Fail("Doğum tarihi gelecekte olamaz.");
        }

        return OperationResult.Ok();
    }
}
