using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Areas.Admin.Controllers;

public class SpecialtiesController : AdminControllerBase
{
    private readonly ISpecialtyService _specialties;

    public SpecialtiesController(ISpecialtyService specialties)
    {
        _specialties = specialties;
    }

    public async Task<IActionResult> Index() => View(await _specialties.GetAllAsync());

    [HttpGet]
    public IActionResult Create() => View(new Specialty());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(nameof(Specialty.Name))] Specialty model)
    {
        if (ModelState.IsValid)
        {
            var result = await _specialties.CreateAsync(model);
            if (result.Succeeded)
            {
                TempData["Success"] = "Uzmanlık eklendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var specialty = await _specialties.GetByIdAsync(id);
        return specialty is null ? NotFound() : View(specialty);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind(nameof(Specialty.Name))] Specialty model)
    {
        model.Id = id;
        if (ModelState.IsValid)
        {
            var result = await _specialties.UpdateAsync(model);
            if (result.Succeeded)
            {
                TempData["Success"] = "Uzmanlık güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var specialty = await _specialties.GetByIdAsync(id);
        return specialty is null ? NotFound() : View(specialty);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _specialties.DeleteAsync(id);
        if (result.Succeeded)
        {
            TempData["Success"] = "Uzmanlık silindi.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }
        return RedirectToAction(nameof(Index));
    }
}
