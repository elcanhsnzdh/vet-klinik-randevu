using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

public class ServicesController : AdminControllerBase
{
    private readonly IServiceCatalogService _catalog;

    public ServicesController(IServiceCatalogService catalog)
    {
        _catalog = catalog;
    }

    public async Task<IActionResult> Index() => View(await _catalog.GetAllAsync());

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new ServiceFormViewModel();
        await FillClinicsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _catalog.CreateAsync(ToEntity(model));
            if (result.Succeeded)
            {
                TempData["Success"] = "Hizmet eklendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await FillClinicsAsync(model);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _catalog.GetByIdAsync(id);
        if (service is null)
        {
            return NotFound();
        }

        var model = new ServiceFormViewModel
        {
            Id = service.Id,
            Name = service.Name,
            Description = service.Description,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            ClinicId = service.ClinicId
        };
        await FillClinicsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, ServiceFormViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await _catalog.UpdateAsync(ToEntity(model));
            if (result.Succeeded)
            {
                TempData["Success"] = "Hizmet güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await FillClinicsAsync(model);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _catalog.GetByIdAsync(id);
        return service is null ? NotFound() : View(service);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _catalog.DeleteAsync(id);
        if (result.Succeeded)
        {
            TempData["Success"] = "Hizmet silindi.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task FillClinicsAsync(ServiceFormViewModel model)
    {
        var clinics = await _catalog.GetClinicsAsync();
        model.Clinics = clinics
            .Select(c => new SelectListItem(c.Name, c.Id.ToString(), c.Id == model.ClinicId))
            .ToList();
    }

    private static Service ToEntity(ServiceFormViewModel model) => new()
    {
        Id = model.Id,
        Name = model.Name,
        Description = model.Description,
        DurationMinutes = model.DurationMinutes!.Value,
        Price = model.Price!.Value,
        ClinicId = model.ClinicId
    };
}
