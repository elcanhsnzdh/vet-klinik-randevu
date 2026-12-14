using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _db;

    public ReportService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<ServiceReportRow>> GetServiceReportAsync(DateOnly? from, DateOnly? to)
    {
        // Reddedilen ve iptal edilen randevular sayılmaz. Filtre veritabanında (LINQ -> SQL) çalışır.
        var rows = await _db.Appointments.AsNoTracking()
            .Where(a => a.Status != AppointmentStatus.Rejected && a.Status != AppointmentStatus.Cancelled)
            .Where(a => from == null || a.Date >= from)
            .Where(a => to == null || a.Date <= to)
            .Select(a => new { a.ServiceId, ServiceName = a.Service!.Name, a.Status, a.Price })
            .ToListAsync();

        // SQLite decimal toplayamadığı için gruplama ve toplama bellekte yapılır.
        // Ciro yalnızca tamamlanan randevulardan, randevu anındaki ücretle hesaplanır.
        return rows
            .GroupBy(r => new { r.ServiceId, r.ServiceName })
            .Select(g => new ServiceReportRow(
                g.Key.ServiceId,
                g.Key.ServiceName,
                g.Count(),
                g.Count(r => r.Status == AppointmentStatus.Completed),
                g.Where(r => r.Status == AppointmentStatus.Completed).Sum(r => r.Price)))
            .OrderByDescending(r => r.Revenue).ThenBy(r => r.ServiceName)
            .ToList();
    }
}
