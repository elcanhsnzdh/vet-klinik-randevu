using VetKlinik.Models;

namespace VetKlinik.Services;

/// <summary>Hekim kaydı oluşturmak/güncellemek için gereken bilgiler.</summary>
public record VeterinarianInput(
    string FullName,
    int ClinicId,
    IReadOnlyCollection<int> SpecialtyIds,
    IReadOnlyCollection<int> ServiceIds,
    IReadOnlyList<AvailabilitySlot> Slots,
    string? AccountEmail,
    string? AccountPassword);

/// <summary>Formdaki seçim listeleri için kullanılan veriler.</summary>
public record VeterinarianFormOptions(List<Clinic> Clinics, List<Specialty> Specialties, List<Service> Services);

/// <summary>Hekimlerin, uzmanlıklarının, verdikleri hizmetlerin, müsaitliklerinin ve giriş hesaplarının yönetimi.</summary>
public interface IVeterinarianService
{
    Task<List<Veterinarian>> GetAllAsync();
    Task<Veterinarian?> GetByIdAsync(int id);
    /// <summary>Uzmanlık ve/veya hizmete göre filtrelenmiş hekim listesi.</summary>
    Task<List<Veterinarian>> SearchAsync(int? specialtyId, int? serviceId);
    Task<VeterinarianFormOptions> GetFormOptionsAsync();
    Task<OperationResult> CreateAsync(VeterinarianInput input);
    Task<OperationResult> UpdateAsync(int id, VeterinarianInput input);
    Task<OperationResult> DeleteAsync(int id);
}
