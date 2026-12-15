using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Dtos;

/// <summary>Entity/servis sonuçlarını DTO'ya çevirir. REST API ve MCP araçları aynı eşlemeyi kullanır.</summary>
public static class ApiMapping
{
    public static AppointmentDto ToDto(Appointment a) => new(
        a.Id, a.Date, a.StartTime.ToString("HH:mm"), a.EndTime.ToString("HH:mm"), a.Status.ToString(),
        a.Pet!.Name, a.Veterinarian!.FullName, a.Service!.Name, a.Price);

    public static AvailableVeterinarianDto ToDto(VeterinarianAvailability v) => new(
        v.Veterinarian.Id,
        v.Veterinarian.Name,
        v.Slots.Select(s => new TimeSlotDto(s.Start.ToString("HH:mm"), s.End.ToString("HH:mm"))).ToList());

    /// <param name="history">Aşı geçmişi (en yeni başta).</param>
    /// <param name="upcoming">Her aşının sıradaki dozu.</param>
    public static PetVaccinationsDto ToDto(Pet pet, IEnumerable<Vaccination> history, IEnumerable<Vaccination> upcoming)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return new PetVaccinationsDto(
            pet.Id,
            pet.Name,
            history.Select(v => new VaccinationDto(v.VaccineName, v.AdministeredDate, v.NextDoseDate)).ToList(),
            upcoming.Select(v => new UpcomingVaccinationDto(v.VaccineName, v.NextDoseDate!.Value, v.NextDoseDate < today)).ToList());
    }
}
