using VetKlinik.Models;

namespace VetKlinik.Services;

/// <summary>Aşı kayıtlarının yönetimi.</summary>
public interface IVaccinationService
{
    Task<List<Vaccination>> GetAllAsync();
    Task<Vaccination?> GetByIdAsync(int id);
    Task<List<Pet>> GetPetsAsync();
    Task<OperationResult> CreateAsync(Vaccination vaccination);
    Task<OperationResult> UpdateAsync(Vaccination vaccination);
    Task<OperationResult> DeleteAsync(int id);

    /// <summary>Üyenin kendi hayvanlarının aşı kayıtları (başkasının kaydı dönmez).</summary>
    Task<List<Vaccination>> GetForOwnerAsync(string ownerId);
}
