using Microsoft.AspNetCore.Mvc;

namespace VetKlinik.Areas.Admin.Controllers;

public class HomeController : AdminControllerBase
{
    public IActionResult Index() => View();
}
