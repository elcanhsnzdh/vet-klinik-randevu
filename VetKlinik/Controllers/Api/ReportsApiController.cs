using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = AppRoles.Admin)]
public class ReportsApiController : ControllerBase
{
    private readonly IReportService _reports;

    public ReportsApiController(IReportService reports)
    {
        _reports = reports;
    }

    // GET /api/reports/services?from=2026-12-01&to=2026-12-31
    [HttpGet("services")]
    public async Task<ActionResult<List<ServiceReportRow>>> Services(DateOnly? from, DateOnly? to)
    {
        if (from is not null && to is not null && from > to)
        {
            return Problem("Başlangıç tarihi bitiş tarihinden sonra olamaz.", statusCode: StatusCodes.Status400BadRequest);
        }

        return await _reports.GetServiceReportAsync(from, to);
    }
}
