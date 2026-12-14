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

    /// <summary>Bir hayvanın aşı geçmişi. Yetki (sahip/admin) kontrolü çağıranındır.</summary>
    Task<List<Vaccination>> GetForPetAsync(int petId);

    /// <summary>Sıradaki dozlar: her aşının yalnızca en son kaydındaki sonraki doz tarihi (gecikmişler dahil).</summary>
    List<Vaccination> GetUpcoming(IEnumerable<Vaccination> history);
}
