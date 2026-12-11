using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class WorkingHourRowViewModel
{
    public DayOfWeek Day { get; set; }
    public bool IsClosed { get; set; }
    public TimeOnly? OpenTime { get; set; }
    public TimeOnly? CloseTime { get; set; }
}

public class ClinicFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Klinik adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Klinik Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(250, ErrorMessage = "Adres en fazla {1} karakter olabilir.")]
    [Display(Name = "Adres")]
    public string? Address { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla {1} karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    /// <summary>Pazartesi'den Pazar'a 7 satır.</summary>
    public List<WorkingHourRowViewModel> Hours { get; set; } = DefaultRows();

    public static List<WorkingHourRowViewModel> DefaultRows() =>
        TurkishDays.Ordered
            .Select(d => new WorkingHourRowViewModel
            {
                Day = d,
                IsClosed = d == DayOfWeek.Sunday,
                OpenTime = new TimeOnly(9, 0),
                CloseTime = new TimeOnly(18, 0)
            })
            .ToList();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        for (var i = 0; i < Hours.Count; i++)
        {
            var row = Hours[i];
            if (row.IsClosed)
            {
                continue;
            }

            if (row.OpenTime is null)
            {
                yield return new ValidationResult("Açılış saatini giriniz.", new[] { $"Hours[{i}].OpenTime" });
            }

            if (row.CloseTime is null)
            {
                yield return new ValidationResult("Kapanış saatini giriniz.", new[] { $"Hours[{i}].CloseTime" });
            }
        }
    }
}
