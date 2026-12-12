using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Areas.Member.Controllers;

public class AppointmentsController : MemberControllerBase
{
    private readonly IAppointmentService _appointments;

    public AppointmentsController(IAppointmentService appointments)
    {
        _appointments = appointments;
    }

    public async Task<IActionResult> Index() => View(await _appointments.GetForOwnerAsync(CurrentUserId));

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _appointments.GetForOwnerByIdAsync(id, CurrentUserId);
        return appointment is null ? NotFound() : View(appointment);
    }
}
