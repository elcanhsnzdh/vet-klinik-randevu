using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class AppointmentService : IAppointmentService
{
    // Uygun saat listesi 15 dakikalık adımlarla üretilir.
    private const int SlotStepMinutes = 15;

    private readonly ApplicationDbContext _db;

    public AppointmentService(ApplicationDbContext db)
    {
        _db = db;
    }

    // ---------- Kişiye özel sorgular ----------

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

    // ---------- Randevu alma seçenekleri ----------

    public Task<List<Service>> GetBookableServicesAsync() =>
        _db.Services.AsNoTracking().Include(s => s.Clinic)
            .Where(s => s.VeterinarianServices.Any())
            .OrderBy(s => s.Clinic!.Name).ThenBy(s => s.Name)
            .ToListAsync();

    public Task<List<VeterinarianOption>> GetVeterinariansForServiceAsync(int serviceId) =>
        _db.VeterinarianServices.AsNoTracking()
            .Where(vs => vs.ServiceId == serviceId)
            .OrderBy(vs => vs.Veterinarian!.FullName)
            .Select(vs => new VeterinarianOption(vs.VeterinarianId, vs.Veterinarian!.FullName))
            .ToListAsync();

    // ---------- Uygun saatler ----------

    public async Task<List<AvailableSlot>> GetAvailableSlotsAsync(int veterinarianId, int serviceId, DateOnly date, int? petId = null, int? excludeAppointmentId = null)
    {
        var context = await LoadSchedulingContextAsync(veterinarianId, serviceId, date, petId, excludeAppointmentId);
        if (context is null || context.Error is not null)
        {
            return new List<AvailableSlot>();
        }

        var now = DateTime.Now;
        var duration = TimeSpan.FromMinutes(context.DurationMinutes);
        var result = new List<AvailableSlot>();

        foreach (var window in context.Windows)
        {
            for (var start = window.Start; start.Add(duration) > start && start.Add(duration) <= window.End;
                 start = start.AddMinutes(SlotStepMinutes))
            {
                var end = start.Add(duration);
                if (CheckTime(context, date, start, end, now) is null)
                {
                    result.Add(new AvailableSlot(start, end));
                }

                // Gece yarısını aşıp başa dönmeyi önle.
                if (start.AddMinutes(SlotStepMinutes) < start)
                {
                    break;
                }
            }
        }

        return result.OrderBy(s => s.Start).ToList();
    }

    public async Task<List<VeterinarianAvailability>> GetAvailableVeterinariansAsync(int serviceId, DateOnly date)
    {
        // Hizmeti veren her hekim için aynı uygun saat kuralları çalışır; en az bir boş saati olanlar döner.
        var result = new List<VeterinarianAvailability>();
        foreach (var vet in await GetVeterinariansForServiceAsync(serviceId))
        {
            var slots = await GetAvailableSlotsAsync(vet.Id, serviceId, date);
            if (slots.Count > 0)
            {
                result.Add(new VeterinarianAvailability(vet, slots));
            }
        }
        return result;
    }

    // ---------- Randevu oluşturma ----------

    public async Task<OperationResult> CreateAsync(string ownerId, BookingRequest request)
    {
        // Hayvan, oturumdaki kullanıcıya ait olmalı; başkasının hayvanı "bulunamadı" sayılır.
        var petOwned = await _db.Pets.AnyAsync(p => p.Id == request.PetId && p.OwnerId == ownerId);
        if (!petOwned)
        {
            return OperationResult.Missing("Hayvan bulunamadı.");
        }

        if (request.OwnerNote is { Length: > 500 })
        {
            return OperationResult.Fail("Not en fazla 500 karakter olabilir.");
        }

        // Kontrol ve kayıt aynı transaction içinde yapılır (aynı anda iki istek aynı saate düşmesin).
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var context = await LoadSchedulingContextAsync(request.VeterinarianId, request.ServiceId, request.Date, request.PetId, null);
        if (context is null)
        {
            return OperationResult.Fail("Hekim veya hizmet bulunamadı.");
        }
        if (context.Error is not null)
        {
            return OperationResult.Fail(context.Error);
        }

        var end = request.StartTime.AddMinutes(context.DurationMinutes);
        if (end <= request.StartTime)
        {
            return OperationResult.Fail("Randevu gece yarısını aşamaz.");
        }

        var error = CheckTime(context, request.Date, request.StartTime, end, DateTime.Now);
        if (error is not null)
        {
            return OperationResult.Fail(error);
        }

        var appointment = new Appointment
        {
            PetId = request.PetId,
            VeterinarianId = request.VeterinarianId,
            ServiceId = request.ServiceId,
            Date = request.Date,
            StartTime = request.StartTime,
            EndTime = end,
            DurationMinutes = context.DurationMinutes, // randevu anındaki süre ve ücret kopyalanır
            Price = context.Service.Price,
            Status = AppointmentStatus.Pending,
            OwnerNote = string.IsNullOrWhiteSpace(request.OwnerNote) ? null : request.OwnerNote.Trim(),
            CreatedAt = DateTime.Now
        };
        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return OperationResult.Created(appointment.Id);
    }

    // ---------- Durum değişiklikleri ----------

    public async Task<OperationResult> ApproveAsync(int id, Actor actor)
    {
        var appointment = await FindManageableAsync(id, actor);
        if (appointment is null)
        {
            return OperationResult.Missing("Randevu bulunamadı.");
        }

        if (appointment.Status != AppointmentStatus.Pending)
        {
            return OperationResult.Fail("Yalnızca bekleyen randevu onaylanabilir.");
        }

        if (HasStarted(appointment))
        {
            return OperationResult.Fail("Başlangıç zamanı geçmiş randevu onaylanamaz.");
        }

        appointment.Status = AppointmentStatus.Approved;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> RejectAsync(int id, Actor actor)
    {
        var appointment = await FindManageableAsync(id, actor);
        if (appointment is null)
        {
            return OperationResult.Missing("Randevu bulunamadı.");
        }

        if (appointment.Status != AppointmentStatus.Pending)
        {
            return OperationResult.Fail("Yalnızca bekleyen randevu reddedilebilir.");
        }

        appointment.Status = AppointmentStatus.Rejected;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> CompleteAsync(int id, Actor actor, ExaminationNoteInput note)
    {
        var appointment = await FindManageableAsync(id, actor);
        if (appointment is null)
        {
            return OperationResult.Missing("Randevu bulunamadı.");
        }

        if (appointment.Status != AppointmentStatus.Approved)
        {
            return OperationResult.Fail("Yalnızca onaylanmış randevu tamamlanabilir.");
        }

        if (!HasStarted(appointment))
        {
            return OperationResult.Fail("Başlamamış randevu tamamlanamaz.");
        }

        if (string.IsNullOrWhiteSpace(note.Diagnosis))
        {
            return OperationResult.Fail("Tanı zorunludur.");
        }

        if (appointment.ExaminationNote is not null)
        {
            return OperationResult.Fail("Bu randevu için muayene notu zaten girilmiş.");
        }

        appointment.ExaminationNote = new ExaminationNote
        {
            Diagnosis = note.Diagnosis.Trim(),
            Treatment = note.Treatment,
            Notes = note.Notes,
            CreatedAt = DateTime.Now
        };
        appointment.Status = AppointmentStatus.Completed;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> RescheduleAsync(int id, Actor actor, RescheduleRequest request)
    {
        var appointment = await FindManageableAsync(id, actor);
        if (appointment is null)
        {
            return OperationResult.Missing("Randevu bulunamadı.");
        }

        if (appointment.Status != AppointmentStatus.Pending)
        {
            return OperationResult.Fail("Yalnızca bekleyen randevu düzenlenebilir.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Hayvan ve hizmet aynı kalır; hekim, tarih ve saat için aynı kurallar çalışır.
        // Randevunun kendisi çakışma hesabından hariç tutulur.
        var context = await LoadSchedulingContextAsync(request.VeterinarianId, appointment.ServiceId,
            request.Date, appointment.PetId, appointment.Id);
        if (context is null)
        {
            return OperationResult.Fail("Hekim bulunamadı.");
        }
        if (context.Error is not null)
        {
            return OperationResult.Fail(context.Error);
        }

        var end = request.StartTime.AddMinutes(context.DurationMinutes);
        if (end <= request.StartTime)
        {
            return OperationResult.Fail("Randevu gece yarısını aşamaz.");
        }

        var error = CheckTime(context, request.Date, request.StartTime, end, DateTime.Now);
        if (error is not null)
        {
            return OperationResult.Fail(error);
        }

        appointment.VeterinarianId = request.VeterinarianId;
        appointment.Date = request.Date;
        appointment.StartTime = request.StartTime;
        appointment.EndTime = end;
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> CancelByOwnerAsync(int id, string ownerId)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id && a.Pet!.OwnerId == ownerId);
        if (appointment is null)
        {
            return OperationResult.Missing("Randevu bulunamadı.");
        }

        if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Approved))
        {
            return OperationResult.Fail("Yalnızca bekleyen veya onaylanmış randevu iptal edilebilir.");
        }

        if (HasStarted(appointment))
        {
            return OperationResult.Fail("Başlamış randevu iptal edilemez.");
        }

        appointment.Status = AppointmentStatus.Cancelled;
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    // ---------- Yardımcılar ----------

    // Randevuyu yalnızca admin veya randevudaki hekimin kendi hesabı bulabilir.
    private Task<Appointment?> FindManageableAsync(int id, Actor actor) =>
        _db.Appointments
            .Include(a => a.Veterinarian)
            .Include(a => a.ExaminationNote)
            .FirstOrDefaultAsync(a => a.Id == id && (actor.IsAdmin || a.Veterinarian!.UserId == actor.UserId));

    private static bool HasStarted(Appointment a) =>
        a.Date.ToDateTime(a.StartTime) <= DateTime.Now;

    /// <summary>Bir hekimin bir günlük programı: hizmet, kullanılabilir pencereler ve dolu randevular.</summary>
    private sealed class SchedulingContext
    {
        public Service Service { get; init; } = null!;
        /// <summary>Randevunun süresi: yeni randevuda hizmetin süresi, düzenlemede randevuda kayıtlı süre.</summary>
        public int DurationMinutes { get; init; }
        public string? Error { get; init; }
        public List<(TimeOnly Start, TimeOnly End)> Windows { get; init; } = new();
        public List<Appointment> Active { get; init; } = new();
        /// <summary>Randevu alan hayvanın o günkü Bekliyor/Onaylı randevuları (hekimi fark etmez).</summary>
        public List<Appointment> PetActive { get; init; } = new();
        public bool HasAvailability { get; init; }
        public bool ClinicOpen { get; init; }
    }

    private async Task<SchedulingContext?> LoadSchedulingContextAsync(int veterinarianId, int serviceId, DateOnly date, int? petId, int? excludeAppointmentId)
    {
        var vet = await _db.Veterinarians.AsNoTracking()
            .Include(v => v.VeterinarianServices)
            .Include(v => v.AvailabilitySlots)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);
        var service = await _db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId);
        if (vet is null || service is null)
        {
            return null;
        }

        // Hekim seçilen hizmeti vermeli ve hizmet hekimin kliniğine ait olmalı.
        if (vet.VeterinarianServices.All(vs => vs.ServiceId != serviceId) || service.ClinicId != vet.ClinicId)
        {
            return new SchedulingContext { Service = service, DurationMinutes = service.DurationMinutes, Error = "Seçilen hekim bu hizmeti vermiyor." };
        }

        var clinicHour = await _db.ClinicWorkingHours.AsNoTracking()
            .FirstOrDefaultAsync(h => h.ClinicId == vet.ClinicId && h.DayOfWeek == date.DayOfWeek);
        var clinicOpen = clinicHour is { IsClosed: false };

        var slots = vet.AvailabilitySlots.Where(s => s.DayOfWeek == date.DayOfWeek).ToList();

        // Randevu hekimin müsaitlik aralığına VE kliniğin çalışma saatine tamamen sığmalı:
        // her müsaitlik aralığı klinik saatleriyle kesiştirilir, randevu bu pencerelerden birine sığmalıdır.
        var windows = new List<(TimeOnly Start, TimeOnly End)>();
        if (clinicOpen)
        {
            foreach (var slot in slots)
            {
                var start = slot.StartTime > clinicHour!.OpenTime ? slot.StartTime : clinicHour.OpenTime;
                var end = slot.EndTime < clinicHour.CloseTime ? slot.EndTime : clinicHour.CloseTime;
                if (end > start)
                {
                    windows.Add((start, end));
                }
            }
        }

        // Çakışma yalnızca Bekliyor ve Onaylı randevulara karşı denetlenir.
        // Düzenlemede randevunun kendisi hesaptan hariç tutulur (kendi saatiyle çakışıyor sayılmasın).
        var active = await _db.Appointments.AsNoTracking()
            .Where(a => a.Id != excludeAppointmentId)
            .Where(a => a.VeterinarianId == veterinarianId && a.Date == date
                        && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
            .ToListAsync();

        var petActive = petId is null
            ? new List<Appointment>()
            : await _db.Appointments.AsNoTracking()
                .Where(a => a.Id != excludeAppointmentId)
                .Where(a => a.PetId == petId && a.Date == date
                            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
                .ToListAsync();

        var duration = service.DurationMinutes;
        if (excludeAppointmentId is not null)
        {
            duration = await _db.Appointments.AsNoTracking()
                .Where(a => a.Id == excludeAppointmentId)
                .Select(a => a.DurationMinutes)
                .FirstOrDefaultAsync();
            if (duration == 0)
            {
                duration = service.DurationMinutes;
            }
        }

        return new SchedulingContext
        {
            Service = service,
            DurationMinutes = duration,
            Windows = windows,
            Active = active,
            PetActive = petActive,
            HasAvailability = slots.Count > 0,
            ClinicOpen = clinicOpen
        };
    }

    /// <summary>Verilen zaman dilimi uygunsa null, değilse hata mesajı döner. Hem uygun saat listesi hem randevu oluşturma bunu kullanır.</summary>
    private static string? CheckTime(SchedulingContext context, DateOnly date, TimeOnly start, TimeOnly end, DateTime now)
    {
        // Geçmiş zamana randevu olmaz.
        if (date.ToDateTime(start) <= now)
        {
            return "Geçmiş bir zamana randevu alınamaz.";
        }

        if (!context.ClinicOpen)
        {
            return "Klinik o gün kapalı.";
        }

        if (!context.HasAvailability)
        {
            return "Hekim o gün müsait değil.";
        }

        if (!context.Windows.Any(w => start >= w.Start && end <= w.End))
        {
            return "Randevu, hekimin müsaitlik aralığına ve kliniğin çalışma saatine tamamen sığmalıdır.";
        }

        // Aynı hayvan aynı anda iki yerde olamaz: hekim farklı olsa bile çakışma yasak.
        // Çakışma kuralı: yeni.Start < mevcut.End && yeni.End > mevcut.Start
        if (context.PetActive.Any(a => start < a.EndTime && end > a.StartTime))
        {
            return "Bu hayvanın aynı saatte başka bir randevusu var.";
        }

        // Hekimin çakışan başka randevusu olamaz (aynı formül).
        if (context.Active.Any(a => start < a.EndTime && end > a.StartTime))
        {
            return "Hekimin bu saatte başka bir randevusu var.";
        }

        return null;
    }

    private IQueryable<Appointment> Query() =>
        _db.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.Service)
            .Include(a => a.ExaminationNote);
}
