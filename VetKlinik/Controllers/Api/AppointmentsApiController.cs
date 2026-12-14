using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

/// <summary>Üyenin kendi randevuları. Kurallar MVC ekranlarıyla aynı serviste (AppointmentService).
/// Çerezle kimlik doğrulanır; SameSite=Lax çerez ve yalnızca JSON gövde kabulü başka siteden sahte istek gönderilmesini engeller.</summary>
[ApiController]
[Route("api/appointments")]
[Authorize(Roles = AppRoles.Member)]
public class AppointmentsApiController : ControllerBase
{
    private readonly IAppointmentService _appointments;

    public AppointmentsApiController(IAppointmentService appointments)
    {
        _appointments = appointments;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // GET /api/appointments?status=Pending&from=2026-12-01
    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>> GetMine(AppointmentStatus? status, DateOnly? from)
    {
        var appointments = await _appointments.GetForOwnerAsync(CurrentUserId);
        return appointments
            .Where(a => status == null || a.Status == status)
            .Where(a => from == null || a.Date >= from)
            .Select(ToDto)
            .ToList();
    }

    // GET /api/appointments/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> GetById(int id)
    {
        var appointment = await _appointments.GetForOwnerByIdAsync(id, CurrentUserId);
        return appointment is null ? NotFound() : ToDto(appointment);
    }

    // POST /api/appointments  -> 201, 400 (kural ihlali) veya 404 (hayvan sizin değil)
    [HttpPost]
    [Consumes("application/json")]
    public async Task<ActionResult<AppointmentDto>> Create(CreateAppointmentDto dto)
    {
        var request = new BookingRequest(dto.PetId!.Value, dto.VeterinarianId!.Value, dto.ServiceId!.Value,
            dto.Date!.Value, dto.StartTime!.Value, dto.Note);
        var result = await _appointments.CreateAsync(CurrentUserId, request);
        if (!result.Succeeded)
        {
            return Problem(result.Error,
                statusCode: result.NotFound ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest);
        }

        var created = await _appointments.GetForOwnerByIdAsync(result.Id!.Value, CurrentUserId);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, ToDto(created!));
    }

    private static AppointmentDto ToDto(Appointment a) => new(
        a.Id, a.Date, a.StartTime.ToString("HH:mm"), a.EndTime.ToString("HH:mm"), a.Status.ToString(),
        a.Pet!.Name, a.Veterinarian!.FullName, a.Service!.Name, a.Price);
}
