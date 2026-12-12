using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

public class VaccinationsController : AdminControllerBase
{
    private readonly IVaccinationService _vaccinations;

    public VaccinationsController(IVaccinationService vaccinations)
    {
        _vaccinations = vaccinations;
    }

    public async Task<IActionResult> Index() => View(await _vaccinations.GetAllAsync());

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new VaccinationFormViewModel { AdministeredDate = DateOnly.FromDateTime(DateTime.Today) };
        await PrepareAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _vaccinations.CreateAsync(ToEntity(model));
            if (result.Succeeded)
            {
                TempData["Success"] = "Aşı kaydı eklendi.";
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
        var item = await _vaccinations.GetByIdAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        var model = new VaccinationFormViewModel
        {
            Id = item.Id,
            PetId = item.PetId,
            VaccineName = item.VaccineName,
            AdministeredDate = item.AdministeredDate,
            NextDoseDate = item.NextDoseDate
        };
        await PrepareAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, VaccinationFormViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await _vaccinations.UpdateAsync(ToEntity(model));
            if (result.Succeeded)
            {
                TempData["Success"] = "Aşı kaydı güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await PrepareAsync(model);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _vaccinations.GetByIdAsync(id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _vaccinations.DeleteAsync(id);
        if (result.Succeeded)
        {
            TempData["Success"] = "Aşı kaydı silindi.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task PrepareAsync(VaccinationFormViewModel model)
    {
        model.Pets = (await _vaccinations.GetPetsAsync())
            .Select(p => new SelectListItem($"{p.Name} ({p.Species}) - {p.Owner?.FullName}", p.Id.ToString(), p.Id == model.PetId))
            .ToList();
    }

    private static Vaccination ToEntity(VaccinationFormViewModel model) => new()
    {
        Id = model.Id,
        PetId = model.PetId,
        VaccineName = model.VaccineName,
        AdministeredDate = model.AdministeredDate ?? default,
        NextDoseDate = model.NextDoseDate
    };
}
