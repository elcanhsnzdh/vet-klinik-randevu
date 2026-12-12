using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.ViewModels;

public class VaccinationFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hayvan seçiniz.")]
    [Display(Name = "Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    // Nullable: boş bırakılırsa "zorunludur" mesajı çıksın (DateOnly boşken 01.01.0001 olurdu).
    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly? AdministeredDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? NextDoseDate { get; set; }

    public List<SelectListItem> Pets { get; set; } = new();
}
