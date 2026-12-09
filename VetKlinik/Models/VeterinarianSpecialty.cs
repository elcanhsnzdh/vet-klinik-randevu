using Microsoft.EntityFrameworkCore;

namespace VetKlinik.Models;

/// <summary>Hekim–uzmanlık çoka-çok ilişkisi.</summary>
[PrimaryKey(nameof(VeterinarianId), nameof(SpecialtyId))]
public class VeterinarianSpecialty
{
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public int SpecialtyId { get; set; }
    public Specialty? Specialty { get; set; }
}
