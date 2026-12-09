using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>Hekimin haftalık tekrarlanan müsaitlik aralığı.</summary>
public class AvailabilitySlot : IValidatableObject
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hekim seçiniz.")]
    [Display(Name = "Hekim")]
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [EnumDataType(typeof(DayOfWeek), ErrorMessage = "Geçerli bir gün seçiniz.")]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndTime <= StartTime)
        {
            yield return new ValidationResult(
                "Bitiş saati başlangıç saatinden sonra olmalıdır.",
                new[] { nameof(EndTime) });
        }
    }
}
