using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/pets")]
[Authorize(Roles = AppRoles.Member + "," + AppRoles.Admin)]
public class PetsApiController : ControllerBase
{
    private readonly IPetService _pets;
    private readonly IVaccinationService _vaccinations;

    public PetsApiController(IPetService pets, IVaccinationService vaccinations)
    {
        _pets = pets;
        _vaccinations = vaccinations;
    }

    // GET /api/pets/1/vaccinations  (üye yalnızca kendi hayvanını görür, başkasınınki 404)
    [HttpGet("{petId:int}/vaccinations")]
    public async Task<ActionResult<PetVaccinationsDto>> GetVaccinations(int petId)
    {
        var pet = User.IsInRole(AppRoles.Admin)
            ? await _pets.GetByIdAsync(petId)
            : await _pets.GetOwnedByIdAsync(petId, User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (pet is null)
        {
            return NotFound();
        }

        var history = await _vaccinations.GetForPetAsync(petId);
        var today = DateOnly.FromDateTime(DateTime.Today);
        return new PetVaccinationsDto(
            pet.Id,
            pet.Name,
            history.Select(v => new VaccinationDto(v.VaccineName, v.AdministeredDate, v.NextDoseDate)).ToList(),
            _vaccinations.GetUpcoming(history)
                .Select(v => new UpcomingVaccinationDto(v.VaccineName, v.NextDoseDate!.Value, v.NextDoseDate < today))
                .ToList());
    }
}
