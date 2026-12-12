using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Areas.Member.Controllers;

/// <summary>Üyenin kendi hayvanlarının aşı takvimi (salt okunur; aşı kaydını hekim/admin girer).</summary>
public class VaccinationsController : MemberControllerBase
{
    private readonly IVaccinationService _vaccinations;

    public VaccinationsController(IVaccinationService vaccinations)
    {
        _vaccinations = vaccinations;
    }

    public async Task<IActionResult> Index() => View(await _vaccinations.GetForOwnerAsync(CurrentUserId));
}
