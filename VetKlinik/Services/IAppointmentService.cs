using VetKlinik.Models;

namespace VetKlinik.Services;

/// <summary>Üye ve hekimin kendi randevularını görmesi. Randevu alma, onay ve red kuralları Gün 6'da buraya eklenecek.
/// Kimlik her zaman oturumdan gelir; başkasının randevusu "bulunamadı" (null) döner.</summary>
public interface IAppointmentService
{
    Task<List<Appointment>> GetForOwnerAsync(string ownerId);
    Task<Appointment?> GetForOwnerByIdAsync(int id, string ownerId);
    Task<List<Appointment>> GetForVeterinarianUserAsync(string userId);
    Task<Appointment?> GetForVeterinarianUserByIdAsync(int id, string userId);
}
