using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

/// <summary>Admin panelindeki tüm controller'ların tabanı: yalnızca Admin rolü girebilir.</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public abstract class AdminControllerBase : Controller
{
}
