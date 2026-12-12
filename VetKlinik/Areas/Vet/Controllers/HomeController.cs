using Microsoft.AspNetCore.Mvc;

namespace VetKlinik.Areas.Vet.Controllers;

public class HomeController : VetControllerBase
{
    public IActionResult Index() => View();
}
