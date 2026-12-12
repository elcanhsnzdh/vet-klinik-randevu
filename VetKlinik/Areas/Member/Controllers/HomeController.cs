using Microsoft.AspNetCore.Mvc;

namespace VetKlinik.Areas.Member.Controllers;

public class HomeController : MemberControllerBase
{
    public IActionResult Index() => View();
}
