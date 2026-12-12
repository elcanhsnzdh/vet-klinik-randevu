using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;

namespace VetKlinik.Areas.Vet.Controllers;

/// <summary>Hekim alanındaki controller'ların tabanı: yalnızca Veterinarian rolü girer.</summary>
[Area("Vet")]
[Authorize(Roles = AppRoles.Veterinarian)]
public abstract class VetControllerBase : Controller
{
    protected string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
}
