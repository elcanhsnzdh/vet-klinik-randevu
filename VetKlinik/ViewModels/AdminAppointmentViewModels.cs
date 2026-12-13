using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.ViewModels;

/// <summary>Admin'in bir üye adına randevu oluşturma formu: üyenin randevu formuna ek olarak sahip seçimi vardır.</summary>
public class AdminAppointmentCreateViewModel : AppointmentCreateViewModel
{
    [Required(ErrorMessage = "Üye seçiniz.")]
    [Display(Name = "Üye")]
    public string? OwnerId { get; set; }

    public List<SelectListItem> Owners { get; set; } = new();
}

/// <summary>Bekleyen randevunun düzenlenmesi: yalnızca hekim, tarih ve saat değişir.
/// Hayvan, üye ve hizmet salt okunurdur (yalnızca gösterim için doldurulur, formdan alınmaz).</summary>
public class AppointmentEditViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hekim seçiniz.")]
    [Display(Name = "Hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Tarih seçiniz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Saat seçiniz.")]
    [Display(Name = "Saat")]
    public TimeOnly? StartTime { get; set; }

    // Gösterim alanları
    public int PetId { get; set; }
    public int ServiceId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }

    public List<SelectListItem> Veterinarians { get; set; } = new();
}
