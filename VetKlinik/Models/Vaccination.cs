using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Vaccination
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hayvan seçiniz.")]
    [Display(Name = "Hayvan")]
    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly AdministeredDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? NextDoseDate { get; set; }
}
