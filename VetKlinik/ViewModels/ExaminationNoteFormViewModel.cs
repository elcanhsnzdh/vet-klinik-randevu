using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

/// <summary>Randevuyu tamamlarken girilen muayene notu.</summary>
public class ExaminationNoteFormViewModel
{
    public int AppointmentId { get; set; }

    [Required(ErrorMessage = "Tanı zorunludur.")]
    [StringLength(1000, ErrorMessage = "Tanı en fazla {1} karakter olabilir.")]
    [Display(Name = "Tanı")]
    public string Diagnosis { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Tedavi en fazla {1} karakter olabilir.")]
    [Display(Name = "Tedavi")]
    public string? Treatment { get; set; }

    [StringLength(2000, ErrorMessage = "Notlar en fazla {1} karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }
}
