using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Appointment
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hayvan seçiniz.")]
    [Display(Name = "Hayvan")]
    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hekim seçiniz.")]
    [Display(Name = "Hekim")]
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateOnly Date { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; }

    /// <summary>StartTime + DurationMinutes. Servis katmanı hesaplar; çakışma kontrolünde kullanılır.</summary>
    [DataType(DataType.Time)]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; }

    /// <summary>Randevu anındaki hizmet süresinin kopyası.</summary>
    [Range(5, 480, ErrorMessage = "Süre {1} ile {2} dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int DurationMinutes { get; set; }

    /// <summary>Randevu anındaki hizmet ücretinin kopyası.</summary>
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Ücret {1} ile {2} arasında olmalıdır.")]
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret")]
    public decimal Price { get; set; }

    [EnumDataType(typeof(AppointmentStatus), ErrorMessage = "Geçerli bir durum seçiniz.")]
    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [StringLength(500, ErrorMessage = "Not en fazla {1} karakter olabilir.")]
    [Display(Name = "Not")]
    public string? OwnerNote { get; set; }

    [Display(Name = "Oluşturulma Zamanı")]
    public DateTime CreatedAt { get; set; }

    public ExaminationNote? ExaminationNote { get; set; }
}
