using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Member.Controllers;

public class PetsController : MemberControllerBase
{
    private readonly IPetService _pets;

    public PetsController(IPetService pets)
    {
        _pets = pets;
    }

    public async Task<IActionResult> Index() => View(await _pets.GetForOwnerAsync(CurrentUserId));

    [HttpGet]
    public IActionResult Create() => View(new MemberPetFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MemberPetFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _pets.CreateForOwnerAsync(ToEntity(model), CurrentUserId);
            if (result.Succeeded)
            {
                TempData["Success"] = "Hayvan eklendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        // Başkasının hayvanı için servis null döner → 404 (varlığı bile ele verilmez).
        var pet = await _pets.GetOwnedByIdAsync(id, CurrentUserId);
        if (pet is null)
        {
            return NotFound();
        }

        return View(new MemberPetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, MemberPetFormViewModel model)
    {
        if (id != model.Id || await _pets.GetOwnedByIdAsync(id, CurrentUserId) is null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await _pets.UpdateForOwnerAsync(ToEntity(model), CurrentUserId);
            if (result.Succeeded)
            {
                TempData["Success"] = "Hayvan güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await _pets.GetOwnedByIdAsync(id, CurrentUserId);
        return pet is null ? NotFound() : View(pet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (await _pets.GetOwnedByIdAsync(id, CurrentUserId) is null)
        {
            return NotFound();
        }

        var result = await _pets.DeleteForOwnerAsync(id, CurrentUserId);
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

    // OwnerId burada atanmaz; servis oturumdaki kullanıcıyı yazar.
    private static Pet ToEntity(MemberPetFormViewModel model) => new()
    {
        Id = model.Id,
        Name = model.Name,
        Species = model.Species,
        Breed = model.Breed,
        BirthDate = model.BirthDate,
        WeightKg = model.WeightKg
    };
}
