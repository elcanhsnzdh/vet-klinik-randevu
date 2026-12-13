using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Vet.Controllers;

/// <summary>Hekimin kendi randevuları. Hekim, oturumdaki kullanıcıya bağlı Veterinarian kaydından bulunur;
/// başka hekimin randevusu 404 verir. Onay, red ve tamamlama kuralları serviste.</summary>
public class AppointmentsController : VetControllerBase
{
    private readonly IAppointmentService _appointments;

    public AppointmentsController(IAppointmentService appointments)
    {
        _appointments = appointments;
    }

    private Actor Actor => new(CurrentUserId, IsAdmin: false);

    public async Task<IActionResult> Index() => View(await _appointments.GetForVeterinarianUserAsync(CurrentUserId));

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _appointments.GetForVeterinarianUserByIdAsync(id, CurrentUserId);
        return appointment is null ? NotFound() : View(appointment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id) =>
        await ChangeStatusAsync(id, await _appointments.ApproveAsync(id, Actor), "Randevu onaylandı.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id) =>
        await ChangeStatusAsync(id, await _appointments.RejectAsync(id, Actor), "Randevu reddedildi.");

    [HttpGet]
    public async Task<IActionResult> Complete(int id)
    {
        var appointment = await _appointments.GetForVeterinarianUserByIdAsync(id, CurrentUserId);
        if (appointment is null)
        {
            return NotFound();
        }

        ViewBag.Appointment = appointment;
        return View(new ExaminationNoteFormViewModel { AppointmentId = id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete([FromRoute] int id, ExaminationNoteFormViewModel model)
    {
        var appointment = await _appointments.GetForVeterinarianUserByIdAsync(id, CurrentUserId);
        if (appointment is null || model.AppointmentId != id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await _appointments.CompleteAsync(id, Actor,
                new ExaminationNoteInput(model.Diagnosis, model.Treatment, model.Notes));
            if (result.NotFound)
            {
                return NotFound();
            }

            if (result.Succeeded)
            {
                TempData["Success"] = "Muayene notu kaydedildi, randevu tamamlandı.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        ViewBag.Appointment = appointment;
        return View(model);
    }

    private Task<IActionResult> ChangeStatusAsync(int id, OperationResult result, string successMessage)
    {
        if (result.NotFound)
        {
            return Task.FromResult<IActionResult>(NotFound());
        }

        if (result.Succeeded)
        {
            TempData["Success"] = successMessage;
        }
        else
        {
            TempData["Error"] = result.Error;
        }
        return Task.FromResult<IActionResult>(RedirectToAction(nameof(Details), new { id }));
    }
}
