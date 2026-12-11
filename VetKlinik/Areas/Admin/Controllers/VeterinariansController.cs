using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

public class VeterinariansController : AdminControllerBase
{
    private readonly IVeterinarianService _veterinarians;

    public VeterinariansController(IVeterinarianService veterinarians)
    {
        _veterinarians = veterinarians;
    }

    public async Task<IActionResult> Index() => View(await _veterinarians.GetAllAsync());

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new VeterinarianFormViewModel();
        await PrepareAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _veterinarians.CreateAsync(ToInput(model));
            if (result.Succeeded)
            {
                TempData["Success"] = "Hekim eklendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await PrepareAsync(model);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _veterinarians.GetByIdAsync(id);
        if (vet is null)
        {
            return NotFound();
        }

        var model = new VeterinarianFormViewModel
        {
            Id = vet.Id,
            FullName = vet.FullName,
            ClinicId = vet.ClinicId,
            SelectedSpecialtyIds = vet.VeterinarianSpecialties.Select(vs => vs.SpecialtyId).ToList(),
            SelectedServiceIds = vet.VeterinarianServices.Select(vs => vs.ServiceId).ToList(),
            LinkedEmail = vet.User?.Email,
            Availability = TurkishDays.Ordered.Select(day =>
            {
                var slot = vet.AvailabilitySlots.Where(s => s.DayOfWeek == day).OrderBy(s => s.StartTime).FirstOrDefault();
                return new AvailabilityRowViewModel
                {
                    Day = day,
                    Enabled = slot is not null,
                    StartTime = slot?.StartTime,
                    EndTime = slot?.EndTime
                };
            }).ToList()
        };
        await PrepareAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, VeterinarianFormViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await _veterinarians.UpdateAsync(id, ToInput(model));
            if (result.Succeeded)
            {
                TempData["Success"] = "Hekim güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        model.LinkedEmail = (await _veterinarians.GetByIdAsync(id))?.User?.Email;
        await PrepareAsync(model);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _veterinarians.GetByIdAsync(id);
        return vet is null ? NotFound() : View(vet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _veterinarians.DeleteAsync(id);
        if (result.Succeeded)
        {
            TempData["Success"] = "Hekim silindi.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task PrepareAsync(VeterinarianFormViewModel model)
    {
        var options = await _veterinarians.GetFormOptionsAsync();
        model.Clinics = options.Clinics
            .Select(c => new SelectListItem(c.Name, c.Id.ToString(), c.Id == model.ClinicId))
            .ToList();
        model.Specialties = options.Specialties
            .Select(s => new SelectListItem(s.Name, s.Id.ToString(), model.SelectedSpecialtyIds.Contains(s.Id)))
            .ToList();
        model.Services = options.Services
            .Select(s => new SelectListItem($"{s.Clinic?.Name} - {s.Name}", s.Id.ToString(), model.SelectedServiceIds.Contains(s.Id)))
            .ToList();
    }

    private static VeterinarianInput ToInput(VeterinarianFormViewModel model)
    {
        var slots = model.Availability
            .Where(r => r.Enabled)
            .Select(r => new AvailabilitySlot
            {
                DayOfWeek = r.Day,
                StartTime = r.StartTime ?? default,
                EndTime = r.EndTime ?? default
            })
            .ToList();

        return new VeterinarianInput(
            model.FullName,
            model.ClinicId,
            model.SelectedSpecialtyIds,
            model.SelectedServiceIds,
            slots,
            model.AccountEmail,
            model.AccountPassword);
    }
}
