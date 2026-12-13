using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

public class AppointmentsController : AdminControllerBase
{
    private readonly IAppointmentAdminService _appointments;
    private readonly IAppointmentService _appointmentRules;
    private readonly IPetService _pets;

    public AppointmentsController(IAppointmentAdminService appointments, IAppointmentService appointmentRules, IPetService pets)
    {
        _appointments = appointments;
        _appointmentRules = appointmentRules;
        _pets = pets;
    }

    // Admin her randevuyu onaylayıp reddedebilir; kural aynı serviste (hekimle ortak).
    private Actor Actor => new(User.FindFirstValue(ClaimTypes.NameIdentifier)!, IsAdmin: true);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id) =>
        Report(id, await _appointmentRules.ApproveAsync(id, Actor), "Randevu onaylandı.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id) =>
        Report(id, await _appointmentRules.RejectAsync(id, Actor), "Randevu reddedildi.");

    private IActionResult Report(int id, OperationResult result, string successMessage)
    {
        if (result.NotFound)
        {
            return NotFound();
        }

        if (result.Succeeded)
        {
            TempData["Success"] = successMessage;
        }
        else
        {
            TempData["Error"] = result.Error;
        }
        return RedirectToAction(nameof(Details), new { id });
    }


    // ---------- Create: admin bir üye adına randevu oluşturur ----------

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new AdminAppointmentCreateViewModel();
        await PrepareCreateAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminAppointmentCreateViewModel model)
    {
        if (ModelState.IsValid)
        {
            // Kurallar (hayvan seçilen üyenin mi, çakışma, müsaitlik, klinik saati, geçmiş zaman) serviste;
            // admin için de üyeyle aynı CreateAsync çağrılır, kural kopyalanmaz.
            var request = new BookingRequest(model.PetId, model.VeterinarianId, model.ServiceId,
                model.Date!.Value, model.StartTime!.Value, model.OwnerNote);
            var result = await _appointmentRules.CreateAsync(model.OwnerId!, request);
            if (result.Succeeded)
            {
                TempData["Success"] = "Randevu oluşturuldu (durum: Bekliyor).";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, result.NotFound ? "Seçilen hayvan bu üyeye ait değil." : result.Error!);
        }

        await PrepareCreateAsync(model);
        return View(model);
    }

    // ---------- Edit: yalnızca Bekliyor durumundaki randevunun hekim/tarih/saat ----------

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var appointment = await _appointments.GetByIdAsync(id);
        if (appointment is null)
        {
            return NotFound();
        }

        if (appointment.Status != AppointmentStatus.Pending)
        {
            TempData["Error"] = "Yalnızca bekleyen randevu düzenlenebilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = new AppointmentEditViewModel
        {
            Id = appointment.Id,
            VeterinarianId = appointment.VeterinarianId,
            Date = appointment.Date,
            StartTime = appointment.StartTime
        };
        await PrepareEditAsync(model, appointment);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, AppointmentEditViewModel model)
    {
        var appointment = await _appointments.GetByIdAsync(id);
        if (appointment is null || model.Id != id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await _appointmentRules.RescheduleAsync(id, Actor,
                new RescheduleRequest(model.VeterinarianId, model.Date!.Value, model.StartTime!.Value));
            if (result.NotFound)
            {
                return NotFound();
            }

            if (result.Succeeded)
            {
                TempData["Success"] = "Randevu güncellendi.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await PrepareEditAsync(model, appointment);
        return View(model);
    }

    // ---------- jQuery/AJAX uçları (JSON, yalnızca DTO) ----------

    [HttpGet]
    public async Task<IActionResult> PetsOf(string ownerId)
    {
        var pets = await _pets.GetForOwnerAsync(ownerId ?? string.Empty);
        return Json(pets.Select(p => new { id = p.Id, name = $"{p.Name} ({p.Species})" }));
    }

    [HttpGet]
    public async Task<IActionResult> Vets(int serviceId) =>
        Json(await _appointmentRules.GetVeterinariansForServiceAsync(serviceId));

    [HttpGet]
    public async Task<IActionResult> Slots(int veterinarianId, int serviceId, DateOnly date, int petId = 0, int excludeId = 0)
    {
        var slots = await _appointmentRules.GetAvailableSlotsAsync(veterinarianId, serviceId, date,
            petId > 0 ? petId : null, excludeId > 0 ? excludeId : null);
        return Json(slots.Select(s => new { start = s.Start.ToString("HH:mm"), end = s.End.ToString("HH:mm") }));
    }

    private async Task PrepareCreateAsync(AdminAppointmentCreateViewModel model)
    {
        model.Owners = (await _pets.GetOwnersAsync())
            .Select(u => new SelectListItem($"{u.FullName} ({u.Email})", u.Id, u.Id == model.OwnerId))
            .ToList();
        model.Pets = string.IsNullOrEmpty(model.OwnerId)
            ? new List<SelectListItem>()
            : (await _pets.GetForOwnerAsync(model.OwnerId))
                .Select(p => new SelectListItem($"{p.Name} ({p.Species})", p.Id.ToString(), p.Id == model.PetId))
                .ToList();
        model.Services = (await _appointmentRules.GetBookableServicesAsync())
            .Select(s => new SelectListItem($"{s.Name} - {s.DurationMinutes} dk", s.Id.ToString(), s.Id == model.ServiceId))
            .ToList();
    }

    private async Task PrepareEditAsync(AppointmentEditViewModel model, Appointment appointment)
    {
        model.PetId = appointment.PetId;
        model.ServiceId = appointment.ServiceId;
        model.PetName = appointment.Pet?.Name ?? string.Empty;
        model.OwnerName = appointment.Pet?.Owner?.FullName ?? string.Empty;
        model.ServiceName = appointment.Service?.Name ?? string.Empty;
        model.DurationMinutes = appointment.DurationMinutes;
        model.Veterinarians = (await _appointmentRules.GetVeterinariansForServiceAsync(appointment.ServiceId))
            .Select(v => new SelectListItem(v.Name, v.Id.ToString(), v.Id == model.VeterinarianId))
            .ToList();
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
