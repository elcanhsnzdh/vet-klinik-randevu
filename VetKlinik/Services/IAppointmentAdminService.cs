using VetKlinik.Models;

namespace VetKlinik.Services;

/// <summary>Randevuların yönetim tarafı: listeleme, detay, iptal ve silme.
/// Randevu oluşturma ve durum değiştirme (onay/red) kuralları Gün 6'da ayrı serviste yazılacak.</summary>
public interface IAppointmentAdminService
{
    Task<List<Appointment>> GetAllAsync(AppointmentStatus? status = null);
    Task<Appointment?> GetByIdAsync(int id);
    Task<OperationResult> CancelAsync(int id);
    Task<OperationResult> DeleteAsync(int id);
}
