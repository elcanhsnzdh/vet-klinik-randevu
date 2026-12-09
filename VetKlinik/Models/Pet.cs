using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Pet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Hayvan adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla {1} karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Irk en fazla {1} karakter olabilir.")]
    [Display(Name = "Irk")]
    public string? Breed { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Range(typeof(decimal), "0.01", "1000", ErrorMessage = "Kilo {1} ile {2} kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? WeightKg { get; set; }

    /// <summary>Sahibinin Identity kullanıcı Id'si. Her zaman oturumdan atanır, formdan alınmaz.</summary>
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }

    public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
