using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.ViewModels;

/// <summary>Üyenin randevu alma formu. Sahip bilgisi yoktur; hayvanın üyeye ait olması serviste doğrulanır.</summary>
public class AppointmentCreateViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Hayvan seçiniz.")]
    [Display(Name = "Hayvan")]
    public int PetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hekim seçiniz.")]
    [Display(Name = "Hekim")]
    public int VeterinarianId { get; set; }

    // Nullable: boş bırakılırsa "zorunludur" mesajı çıksın.
    [Required(ErrorMessage = "Tarih seçiniz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Saat seçiniz.")]
    [Display(Name = "Saat")]
    public TimeOnly? StartTime { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla {1} karakter olabilir.")]
    [Display(Name = "Notunuz")]
    public string? OwnerNote { get; set; }

    public List<SelectListItem> Pets { get; set; } = new();
    public List<SelectListItem> Services { get; set; } = new();
}
