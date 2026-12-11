using VetKlinik.Models;

namespace VetKlinik.Services;

/// <summary>Kliniklerin sunduğu hizmetlerin (muayene, aşı vb.) yönetimi ve ilgili iş kuralları.</summary>
public interface IServiceCatalogService
{
    Task<List<Service>> GetAllAsync();
    Task<Service?> GetByIdAsync(int id);
    Task<List<Clinic>> GetClinicsAsync();
    Task<OperationResult> CreateAsync(Service service);
    Task<OperationResult> UpdateAsync(Service service);
    Task<OperationResult> DeleteAsync(int id);
}
