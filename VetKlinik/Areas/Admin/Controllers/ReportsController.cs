using Microsoft.AspNetCore.Mvc;

namespace VetKlinik.Areas.Admin.Controllers;

/// <summary>Rapor sayfası. Veriyi sunucuda hazırlamaz; sayfa jQuery ile REST API'den (/api/reports/services) çeker.</summary>
public class ReportsController : AdminControllerBase
{
    public IActionResult Index() => View();
}
