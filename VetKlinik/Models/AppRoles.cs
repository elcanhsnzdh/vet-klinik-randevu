namespace VetKlinik.Models;

/// <summary>Sistemdeki rol adları. Ekranda Türkçe karşılıkları gösterilir.</summary>
public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Veterinarian = "Veterinarian";
    public const string Member = "Member";

    public static readonly string[] All = { Admin, Veterinarian, Member };
}
