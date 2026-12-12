using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class AppointmentAdminService : IAppointmentAdminService
{
    private readonly ApplicationDbContext _db;

    public AppointmentAdminService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<Appointment>> GetAllAsync(AppointmentStatus? status = null) =>
        Query()
            .AsNoTracking()
            .Where(a => status == null || a.Status == status)
            .OrderByDescending(a => a.Date).ThenByDescending(a => a.StartTime)
            .ToListAsync();

    public Task<Appointment?> GetByIdAsync(int id) =>
        Query().FirstOrDefaultAsync(a => a.Id == id);

    public async Task<OperationResult> CancelAsync(int id)
    {
        var appointment = await _db.Appointments.FirstOrDefaultAsync(a => a.Id == id);
        if (appointment is null)
        {
            return OperationResult.Fail("Randevu bulunamadı.");
        }

        // Yalnızca henüz sonuçlanmamış randevu iptal edilir.
        if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Approved))
        {
            return OperationResult.Fail("Yalnızca bekleyen veya onaylanmış randevu iptal edilebilir.");
        }

        appointment.Status = AppointmentStatus.Cancelled;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int id)
    {
        var appointment = await _db.Appointments.FirstOrDefaultAsync(a => a.Id == id);
        if (appointment is null)
        {
            return OperationResult.Fail("Randevu bulunamadı.");
        }

        // Tamamlanmış randevu ve muayene notu geçmiş kaydıdır; silinmez.
        if (appointment.Status == AppointmentStatus.Completed || await _db.ExaminationNotes.AnyAsync(n => n.AppointmentId == id))
        {
            return OperationResult.Fail("Tamamlanmış veya muayene notu olan randevu silinemez.");
        }

        // Aktif randevu önce iptal edilmeli; böylece yanlışlıkla silinmez.
        if (appointment.Status is AppointmentStatus.Pending or AppointmentStatus.Approved)
        {
            return OperationResult.Fail("Bekleyen veya onaylı randevu silinemez, önce iptal ediniz.");
        }

        _db.Appointments.Remove(appointment);
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    private IQueryable<Appointment> Query() =>
        _db.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.Service)
            .Include(a => a.ExaminationNote);
}
