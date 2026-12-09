using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class ExaminationNote
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Randevu seçiniz.")]
    [Display(Name = "Randevu")]
    public int AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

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

    [Display(Name = "Oluşturulma Zamanı")]
    public DateTime CreatedAt { get; set; }
}
