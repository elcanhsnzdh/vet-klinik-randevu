using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos;

// API yalnızca bu DTO'ları döndürür; entity'ler (ve parola hash'i gibi alanlar) dışarı çıkmaz.

public record VeterinarianDto(int Id, string FullName, string Clinic, List<string> Specialties, List<string> Services);

public record TimeSlotDto(string Start, string End);

public record AvailableVeterinarianDto(int VeterinarianId, string FullName, List<TimeSlotDto> Slots);

public record VaccinationDto(string VaccineName, DateOnly AdministeredDate, DateOnly? NextDoseDate);

public record UpcomingVaccinationDto(string VaccineName, DateOnly DueDate, bool IsOverdue);

public record PetVaccinationsDto(int PetId, string PetName, List<VaccinationDto> History, List<UpcomingVaccinationDto> Upcoming);

public record AppointmentDto(
    int Id, DateOnly Date, string Start, string End, string Status,
    string Pet, string Veterinarian, string Service, decimal Price);

public class CreateAppointmentDto
{
    [Required] public int? PetId { get; set; }
    [Required] public int? VeterinarianId { get; set; }
    [Required] public int? ServiceId { get; set; }
    [Required] public DateOnly? Date { get; set; }
    [Required] public TimeOnly? StartTime { get; set; }
    [StringLength(500)] public string? Note { get; set; }
}

public class LoginDto
{
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}
