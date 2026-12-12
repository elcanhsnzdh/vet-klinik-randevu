using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

public class PetsController : AdminControllerBase
{
    private readonly IPetService _pets;

    public PetsController(IPetService pets)
    {
        _pets = pets;
    }

    public async Task<IActionResult> Index() => View(await _pets.GetAllAsync());

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new PetFormViewModel();
        await PrepareAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _pets.CreateAsync(ToEntity(model));
            if (result.Succeeded)
            {
                TempData["Success"] = "Hayvan eklendi.";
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
        var pet = await _pets.GetByIdAsync(id);
        if (pet is null)
        {
            return NotFound();
        }

        var model = new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            OwnerId = pet.OwnerId
        };
        await PrepareAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, PetFormViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await _pets.UpdateAsync(ToEntity(model));
            if (result.Succeeded)
            {
                TempData["Success"] = "Hayvan güncellendi.";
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
        var pet = await _pets.GetByIdAsync(id);
        return pet is null ? NotFound() : View(pet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _pets.DeleteAsync(id);
        if (result.Succeeded)
        {
            TempData["Success"] = "Hayvan silindi.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task PrepareAsync(PetFormViewModel model)
    {
        model.Owners = (await _pets.GetOwnersAsync())
            .Select(u => new SelectListItem($"{u.FullName} ({u.Email})", u.Id, u.Id == model.OwnerId))
            .ToList();
    }

    private static Pet ToEntity(PetFormViewModel model) => new()
    {
        Id = model.Id,
        Name = model.Name,
        Species = model.Species,
        Breed = model.Breed,
        BirthDate = model.BirthDate,
        WeightKg = model.WeightKg,
        OwnerId = model.OwnerId ?? string.Empty
    };
}
