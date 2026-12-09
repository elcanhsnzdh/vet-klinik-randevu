using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>Kliniğin haftanın bir günü için çalışma saati.</summary>
public class ClinicWorkingHour : IValidatableObject
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    [EnumDataType(typeof(DayOfWeek), ErrorMessage = "Geçerli bir gün seçiniz.")]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Açılış Saati")]
    public TimeOnly OpenTime { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Kapanış Saati")]
    public TimeOnly CloseTime { get; set; }

    [Display(Name = "Kapalı")]
    public bool IsClosed { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!IsClosed && CloseTime <= OpenTime)
        {
            yield return new ValidationResult(
                "Kapanış saati açılış saatinden sonra olmalıdır.",
                new[] { nameof(CloseTime) });
        }
    }
}
