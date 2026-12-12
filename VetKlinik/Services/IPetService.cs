using VetKlinik.Models;

namespace VetKlinik.Services;

/// <summary>Hayvan kayıtlarının yönetimi. Sahip bilgisi çağıran tarafından (oturumdan veya admin seçiminden) verilir.</summary>
public interface IPetService
{
    Task<List<Pet>> GetAllAsync();
    Task<Pet?> GetByIdAsync(int id);
    Task<List<ApplicationUser>> GetOwnersAsync();
    Task<OperationResult> CreateAsync(Pet pet);
    Task<OperationResult> UpdateAsync(Pet pet);
    Task<OperationResult> DeleteAsync(int id);

    // Üyenin kendi hayvanları: sahip bilgisi HER ZAMAN oturumdan gelir, başkasının hayvanı "bulunamadı" sayılır.
    Task<List<Pet>> GetForOwnerAsync(string ownerId);
    Task<Pet?> GetOwnedByIdAsync(int id, string ownerId);
    Task<OperationResult> CreateForOwnerAsync(Pet pet, string ownerId);
    Task<OperationResult> UpdateForOwnerAsync(Pet pet, string ownerId);
    Task<OperationResult> DeleteForOwnerAsync(int id, string ownerId);
}
