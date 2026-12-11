using VetKlinik.Models;

namespace VetKlinik.Services;

/// <summary>Klinik ve çalışma saatlerinin yönetimi.</summary>
public interface IClinicService
{
    Task<List<Clinic>> GetAllAsync();
    Task<Clinic?> GetByIdAsync(int id);
    Task<OperationResult> CreateAsync(Clinic clinic);
    Task<OperationResult> UpdateAsync(Clinic clinic);
    Task<OperationResult> DeleteAsync(int id);
}
