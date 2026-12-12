using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class AppointmentService : IAppointmentService
{
    private readonly ApplicationDbContext _db;

    public AppointmentService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<Appointment>> GetForOwnerAsync(string ownerId) =>
        Query().AsNoTracking()
            .Where(a => a.Pet!.OwnerId == ownerId)
            .OrderByDescending(a => a.Date).ThenByDescending(a => a.StartTime)
            .ToListAsync();

    public Task<Appointment?> GetForOwnerByIdAsync(int id, string ownerId) =>
        Query().AsNoTracking().FirstOrDefaultAsync(a => a.Id == id && a.Pet!.OwnerId == ownerId);

    public Task<List<Appointment>> GetForVeterinarianUserAsync(string userId) =>
        Query().AsNoTracking()
            .Where(a => a.Veterinarian!.UserId == userId)
            .OrderByDescending(a => a.Date).ThenByDescending(a => a.StartTime)
            .ToListAsync();

    public Task<Appointment?> GetForVeterinarianUserByIdAsync(int id, string userId) =>
        Query().AsNoTracking().FirstOrDefaultAsync(a => a.Id == id && a.Veterinarian!.UserId == userId);

    private IQueryable<Appointment> Query() =>
        _db.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.Service)
            .Include(a => a.ExaminationNote);
}
