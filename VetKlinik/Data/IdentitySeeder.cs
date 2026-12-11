using Microsoft.AspNetCore.Identity;
using VetKlinik.Models;

namespace VetKlinik.Data;

/// <summary>Uygulama açılışında rolleri ve ödevde istenen admin hesabını oluşturur (varsa dokunmaz).</summary>
public static class IdentitySeeder
{
    // Ödevde verilen admin hesabı (CLAUDE.md'de parola kuralının istisnası olarak belirtilmiştir).
    private const string AdminEmail = "b221210557@sakarya.edu.tr";
    private const string AdminPassword = "sau";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var admin = await userManager.FindByEmailAsync(AdminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                EmailConfirmed = true,
                FullName = "Sistem Yöneticisi"
            };

            // "sau" parolası, üyeler için geçerli parola kurallarına uymaz. Bu yüzden CreateAsync(user, parola)
            // yerine parola özeti doğrudan atanır; üyelerin kayıt kuralları sıkı kalır.
            admin.PasswordHash = userManager.PasswordHasher.HashPassword(admin, AdminPassword);

            var created = await userManager.CreateAsync(admin);
            if (!created.Succeeded)
            {
                throw new InvalidOperationException(
                    "Admin hesabı oluşturulamadı: " + string.Join("; ", created.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(admin, AppRoles.Admin))
        {
            await userManager.AddToRoleAsync(admin, AppRoles.Admin);
        }
    }
}
