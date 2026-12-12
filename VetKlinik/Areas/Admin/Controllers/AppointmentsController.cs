using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Areas.Admin.Controllers;

public class AppointmentsController : AdminControllerBase
{
    private readonly IAppointmentAdminService _appointments;

    public AppointmentsController(IAppointmentAdminService appointments)
    {
        _appointments = appointments;
    }

    public async Task<IActionResult> Index(AppointmentStatus? status)
    {
        ViewBag.Status = status;
        return View(await _appointments.GetAllAsync(status));
    }

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _appointments.GetByIdAsync(id);
        return appointment is null ? NotFound() : View(appointment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _appointments.CancelAsync(id);
        if (result.Succeeded)
        {
            TempData["Success"] = "Randevu iptal edildi.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var appointment = await _appointments.GetByIdAsync(id);
        return appointment is null ? NotFound() : View(appointment);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _appointments.DeleteAsync(id);
        if (result.Succeeded)
        {
            TempData["Success"] = "Randevu silindi.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }
}
