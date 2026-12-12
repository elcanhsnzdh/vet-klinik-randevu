using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;

namespace VetKlinik.Areas.Member.Controllers;

/// <summary>Üye alanındaki controller'ların tabanı: yalnızca Üye rolü girer, kullanıcı kimliği oturumdan okunur.</summary>
[Area("Member")]
[Authorize(Roles = AppRoles.Member)]
public abstract class MemberControllerBase : Controller
{
    // Kimlik formdan/adresten değil, giriş çerezindeki claim'den alınır; kullanıcı değiştiremez.
    protected string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
}
