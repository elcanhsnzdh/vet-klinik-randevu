using Microsoft.EntityFrameworkCore;

namespace VetKlinik.Models;

/// <summary>Hekim–hizmet çoka-çok ilişkisi: hekimin verebildiği hizmetler.</summary>
[PrimaryKey(nameof(VeterinarianId), nameof(ServiceId))]
public class VeterinarianService
{
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public int ServiceId { get; set; }
    public Service? Service { get; set; }
}
