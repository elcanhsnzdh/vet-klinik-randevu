using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Member.Controllers;

public class AppointmentsController : MemberControllerBase
{
    private readonly IAppointmentService _appointments;
    private readonly IPetService _pets;

    public AppointmentsController(IAppointmentService appointments, IPetService pets)
    {
        _appointments = appointments;
        _pets = pets;
    }

    public async Task<IActionResult> Index() => View(await _appointments.GetForOwnerAsync(CurrentUserId));

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _appointments.GetForOwnerByIdAsync(id, CurrentUserId);
        return appointment is null ? NotFound() : View(appointment);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new AppointmentCreateViewModel();
        await PrepareAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentCreateViewModel model)
    {
        if (ModelState.IsValid)
        {
            var request = new BookingRequest(model.PetId, model.VeterinarianId, model.ServiceId,
                model.Date!.Value, model.StartTime!.Value, model.OwnerNote);
            var result = await _appointments.CreateAsync(CurrentUserId, request);
            if (result.Succeeded)
            {
                TempData["Success"] = "Randevu talebiniz alındı. Hekim onayladığında durumu güncellenecek.";
                return RedirectToAction(nameof(Index));
            }

            if (result.NotFound)
            {
                return NotFound();
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await PrepareAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _appointments.CancelByOwnerAsync(id, CurrentUserId);
        if (result.NotFound)
        {
            return NotFound();
        }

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

    // ---- jQuery/AJAX uçları (JSON, yalnızca DTO döner) ----

    [HttpGet]
    public async Task<IActionResult> Vets(int serviceId) =>
        Json(await _appointments.GetVeterinariansForServiceAsync(serviceId));

    [HttpGet]
    public async Task<IActionResult> Slots(int veterinarianId, int serviceId, DateOnly date, int petId = 0)
    {
        // Hayvan seçildiyse üyeye ait olmalı; başkasının hayvanının programı sorgulanamaz.
        if (petId > 0 && await _pets.GetOwnedByIdAsync(petId, CurrentUserId) is null)
        {
            return NotFound();
        }

        var slots = await _appointments.GetAvailableSlotsAsync(veterinarianId, serviceId, date, petId > 0 ? petId : null);
        return Json(slots.Select(s => new { start = s.Start.ToString("HH:mm"), end = s.End.ToString("HH:mm") }));
    }

    private async Task PrepareAsync(AppointmentCreateViewModel model)
    {
        model.Pets = (await _pets.GetForOwnerAsync(CurrentUserId))
            .Select(p => new SelectListItem($"{p.Name} ({p.Species})", p.Id.ToString(), p.Id == model.PetId))
            .ToList();
        model.Services = (await _appointments.GetBookableServicesAsync())
            .Select(s => new SelectListItem($"{s.Name} - {s.DurationMinutes} dk", s.Id.ToString(), s.Id == model.ServiceId))
            .ToList();
    }
}
