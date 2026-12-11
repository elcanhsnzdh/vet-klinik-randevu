using VetKlinik.Models;

namespace VetKlinik.Services;

/// <summary>Hekim uzmanlık alanlarının (cerrahi, dermatoloji vb.) yönetimi.</summary>
public interface ISpecialtyService
{
    Task<List<Specialty>> GetAllAsync();
    Task<Specialty?> GetByIdAsync(int id);
    Task<OperationResult> CreateAsync(Specialty specialty);
    Task<OperationResult> UpdateAsync(Specialty specialty);
    Task<OperationResult> DeleteAsync(int id);
}
