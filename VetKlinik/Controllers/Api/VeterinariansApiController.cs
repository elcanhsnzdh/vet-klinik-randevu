using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

/// <summary>Herkese açık hekim sorguları.</summary>
[ApiController]
[Route("api/veterinarians")]
public class VeterinariansApiController : ControllerBase
{
    private readonly IVeterinarianService _veterinarians;
    private readonly IAppointmentService _appointments;

    public VeterinariansApiController(IVeterinarianService veterinarians, IAppointmentService appointments)
    {
        _veterinarians = veterinarians;
        _appointments = appointments;
    }

    // GET /api/veterinarians?specialtyId=1&serviceId=2
    [HttpGet]
    public async Task<ActionResult<List<VeterinarianDto>>> GetAll(int? specialtyId, int? serviceId)
    {
        var vets = await _veterinarians.SearchAsync(specialtyId, serviceId);
        return vets.Select(v => new VeterinarianDto(
            v.Id,
            v.FullName,
            v.Clinic!.Name,
            v.VeterinarianSpecialties.Select(s => s.Specialty!.Name).Order().ToList(),
            v.VeterinarianServices.Select(s => s.Service!.Name).Order().ToList())).ToList();
    }

    // GET /api/veterinarians/available?serviceId=1&date=2026-12-21
    [HttpGet("available")]
    public async Task<ActionResult<List<AvailableVeterinarianDto>>> GetAvailable(int serviceId, DateOnly date)
    {
        if (serviceId <= 0 || date == default)
        {
            return Problem("serviceId ve date (yyyy-MM-dd) zorunludur.", statusCode: StatusCodes.Status400BadRequest);
        }

        if ((await _appointments.GetBookableServicesAsync()).All(s => s.Id != serviceId))
        {
            return Problem("Hizmet bulunamadı.", statusCode: StatusCodes.Status404NotFound);
        }

        var vets = await _appointments.GetAvailableVeterinariansAsync(serviceId, date);
        return vets.Select(v => new AvailableVeterinarianDto(
            v.Veterinarian.Id,
            v.Veterinarian.Name,
            v.Slots.Select(s => new TimeSlotDto(s.Start.ToString("HH:mm"), s.End.ToString("HH:mm"))).ToList())).ToList();
    }
}
