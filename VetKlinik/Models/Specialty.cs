using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Specialty
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Uzmanlık adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Uzmanlık")]
    public string Name { get; set; } = string.Empty;

    public ICollection<VeterinarianSpecialty> VeterinarianSpecialties { get; set; } = new List<VeterinarianSpecialty>();
}
