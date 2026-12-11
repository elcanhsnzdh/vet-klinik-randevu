using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

public class ClinicsController : AdminControllerBase
{
    private readonly IClinicService _clinics;

    public ClinicsController(IClinicService clinics)
    {
        _clinics = clinics;
    }

    public async Task<IActionResult> Index() => View(await _clinics.GetAllAsync());

    [HttpGet]
    public IActionResult Create() => View(new ClinicFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _clinics.CreateAsync(ToEntity(model));
            if (result.Succeeded)
            {
                TempData["Success"] = "Klinik eklendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var clinic = await _clinics.GetByIdAsync(id);
        if (clinic is null)
        {
            return NotFound();
        }

        var model = new ClinicFormViewModel
        {
            Id = clinic.Id,
            Name = clinic.Name,
            Address = clinic.Address,
            Phone = clinic.Phone,
            Hours = TurkishDays.Ordered.Select(day =>
            {
                var row = clinic.WorkingHours.FirstOrDefault(w => w.DayOfWeek == day);
                return new WorkingHourRowViewModel
                {
                    Day = day,
                    IsClosed = row?.IsClosed ?? true,
                    OpenTime = row?.OpenTime ?? new TimeOnly(9, 0),
                    CloseTime = row?.CloseTime ?? new TimeOnly(18, 0)
                };
            }).ToList()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, ClinicFormViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await _clinics.UpdateAsync(ToEntity(model));
            if (result.Succeeded)
            {
                TempData["Success"] = "Klinik güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var clinic = await _clinics.GetByIdAsync(id);
        return clinic is null ? NotFound() : View(clinic);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _clinics.DeleteAsync(id);
        if (result.Succeeded)
        {
            TempData["Success"] = "Klinik silindi.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }
        return RedirectToAction(nameof(Index));
    }

    private static Clinic ToEntity(ClinicFormViewModel model)
    {
        var clinic = new Clinic
        {
            Id = model.Id,
            Name = model.Name,
            Address = model.Address,
            Phone = model.Phone
        };

        foreach (var row in model.Hours)
        {
            clinic.WorkingHours.Add(new ClinicWorkingHour
            {
                DayOfWeek = row.Day,
                IsClosed = row.IsClosed,
                OpenTime = row.OpenTime ?? default,
                CloseTime = row.CloseTime ?? default
            });
        }

        return clinic;
    }
}
