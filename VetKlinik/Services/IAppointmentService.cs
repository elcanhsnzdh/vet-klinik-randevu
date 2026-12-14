using VetKlinik.Models;

namespace VetKlinik.Services;

/// <summary>Randevu alma, uygun saatler, onay/red/iptal/tamamlama ve kişiye özel sorgular.
/// Bütün randevu iş kuralları burada durur; controller, API ve MCP aynı servisi çağırır.
/// Kimlik her zaman oturumdan gelir (Actor); başkasının kaydı için NotFound/null döner.</summary>
public interface IAppointmentService
{
    // Kişiye özel sorgular
    Task<List<Appointment>> GetForOwnerAsync(string ownerId);
    Task<Appointment?> GetForOwnerByIdAsync(int id, string ownerId);
    Task<List<Appointment>> GetForVeterinarianUserAsync(string userId);
    Task<Appointment?> GetForVeterinarianUserByIdAsync(int id, string userId);

    // Randevu alma ekranı için seçenekler
    Task<List<Service>> GetBookableServicesAsync();
    Task<List<VeterinarianOption>> GetVeterinariansForServiceAsync(int serviceId);

    /// <summary>Seçilen hekim, hizmet ve gün için boş başlangıç saatleri (tüm kurallar uygulanır).
    /// petId verilirse o hayvanın aynı günkü Bekliyor/Onaylı randevularıyla çakışan saatler de elenir.
    /// Hayvanın çağıran kullanıcıya ait olduğunu doğrulamak çağıranın işidir.</summary>
    /// <summary>excludeAppointmentId verilirse (düzenleme) o randevu çakışma hesabından hariç tutulur ve süre olarak o randevunun süresi kullanılır.</summary>
    Task<List<AvailableSlot>> GetAvailableSlotsAsync(int veterinarianId, int serviceId, DateOnly date, int? petId = null, int? excludeAppointmentId = null);

    /// <summary>Verilen gün ve hizmet için boş saati olan hekimler.</summary>
    Task<List<VeterinarianAvailability>> GetAvailableVeterinariansAsync(int serviceId, DateOnly date);

    /// <summary>Üyenin kendi hayvanı için randevu oluşturur (durum: Bekliyor).</summary>
    Task<OperationResult> CreateAsync(string ownerId, BookingRequest request);

    // Durum değişiklikleri: Admin her randevuyu, hekim yalnızca kendi randevusunu yönetir.
    Task<OperationResult> ApproveAsync(int id, Actor actor);
    Task<OperationResult> RejectAsync(int id, Actor actor);
    Task<OperationResult> CompleteAsync(int id, Actor actor, ExaminationNoteInput note);

    /// <summary>Bekleyen randevunun hekim/tarih/saatini değiştirir. Aynı kurallar uygulanır; randevunun kendisi çakışmadan hariç tutulur.</summary>
    Task<OperationResult> RescheduleAsync(int id, Actor actor, RescheduleRequest request);

    /// <summary>Üyenin kendi randevusunu iptal etmesi.</summary>
    Task<OperationResult> CancelByOwnerAsync(int id, string ownerId);
}

/// <summary>İşlemi yapan kişi: oturumdaki kullanıcı Id'si ve admin olup olmadığı.</summary>
public record Actor(string UserId, bool IsAdmin);

public record VeterinarianOption(int Id, string Name);

public record AvailableSlot(TimeOnly Start, TimeOnly End);

public record VeterinarianAvailability(VeterinarianOption Veterinarian, List<AvailableSlot> Slots);

public record BookingRequest(int PetId, int VeterinarianId, int ServiceId, DateOnly Date, TimeOnly StartTime, string? OwnerNote);

public record RescheduleRequest(int VeterinarianId, DateOnly Date, TimeOnly StartTime);

public record ExaminationNoteInput(string Diagnosis, string? Treatment, string? Notes);
