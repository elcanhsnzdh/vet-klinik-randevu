using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class AvailabilityRowViewModel
{
    public DayOfWeek Day { get; set; }
    public bool Enabled { get; set; }
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
}

public class VeterinarianFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    public List<int> SelectedSpecialtyIds { get; set; } = new();
    public List<int> SelectedServiceIds { get; set; } = new();

    /// <summary>Pazartesi'den Pazar'a 7 satır; her gün için en fazla bir müsaitlik aralığı.</summary>
    public List<AvailabilityRowViewModel> Availability { get; set; } = DefaultRows();

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "Giriş E-postası")]
    public string? AccountEmail { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string? AccountPassword { get; set; }

    /// <summary>Hekim zaten bir hesaba bağlıysa e-postası (sadece gösterim için, formdan alınmaz).</summary>
    public string? LinkedEmail { get; set; }

    public List<SelectListItem> Clinics { get; set; } = new();
    public List<SelectListItem> Specialties { get; set; } = new();
    public List<SelectListItem> Services { get; set; } = new();

    public static List<AvailabilityRowViewModel> DefaultRows() =>
        TurkishDays.Ordered.Select(d => new AvailabilityRowViewModel { Day = d }).ToList();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        for (var i = 0; i < Availability.Count; i++)
        {
            var row = Availability[i];
            if (!row.Enabled)
            {
                continue;
            }

            if (row.StartTime is null)
            {
                yield return new ValidationResult("Başlangıç saatini giriniz.", new[] { $"Availability[{i}].StartTime" });
            }

            if (row.EndTime is null)
            {
                yield return new ValidationResult("Bitiş saatini giriniz.", new[] { $"Availability[{i}].EndTime" });
            }
        }

        if (!string.IsNullOrWhiteSpace(AccountEmail) && string.IsNullOrEmpty(AccountPassword))
        {
            yield return new ValidationResult("Giriş hesabı için parola giriniz.", new[] { nameof(AccountPassword) });
        }
    }
}
