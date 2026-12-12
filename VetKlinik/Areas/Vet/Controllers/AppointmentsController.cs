using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Areas.Vet.Controllers;

/// <summary>Hekimin kendi randevuları. Hekim, oturumdaki kullanıcıya bağlı Veterinarian kaydından bulunur;
/// başka hekimin randevusu 404 verir. Onay/red ve muayene notu Gün 6'da eklenecek.</summary>
public class AppointmentsController : VetControllerBase
{
    private readonly IAppointmentService _appointments;

    public AppointmentsController(IAppointmentService appointments)
    {
        _appointments = appointments;
    }

    public async Task<IActionResult> Index() => View(await _appointments.GetForVeterinarianUserAsync(CurrentUserId));

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _appointments.GetForVeterinarianUserByIdAsync(id, CurrentUserId);
        return appointment is null ? NotFound() : View(appointment);
    }
}
