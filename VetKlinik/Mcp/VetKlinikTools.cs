using System.ComponentModel;
using System.Security.Claims;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

public record BookingResultDto(bool Success, string Message, AppointmentDto? Appointment);

/// <summary>
/// MCP araçları. İş kuralı içermez: MVC ekranları ve REST API ile aynı servisleri çağırır.
/// Kullanıcı kimliği her zaman Authorization başlığından doğrulanmış oturumdan alınır; araç parametresinde kullanıcı yoktur.
/// </summary>
[McpServerToolType]
public class VetKlinikTools
{
    private readonly IAppointmentService _appointments;
    private readonly IPetService _pets;
    private readonly IVaccinationService _vaccinations;
    private readonly IHttpContextAccessor _httpContext;

    public VetKlinikTools(
        IAppointmentService appointments, IPetService pets, IVaccinationService vaccinations, IHttpContextAccessor httpContext)
    {
        _appointments = appointments;
        _pets = pets;
        _vaccinations = vaccinations;
        _httpContext = httpContext;
    }

    private string CurrentUserId => _httpContext.HttpContext!.User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Verilen hizmet için seçilen günde boş saati olan hekimleri ve boş saatlerini listeler.")]
    public async Task<List<AvailableVeterinarianDto>> UygunSaatler(
        [Description("Hizmetin kimliği (ör. 1 = Muayene)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde (ör. 2026-12-21)")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", out var date))
        {
            throw new McpException("Tarih yyyy-MM-dd biçiminde olmalıdır.");
        }

        if ((await _appointments.GetBookableServicesAsync()).All(s => s.Id != hizmetId))
        {
            throw new McpException("Hizmet bulunamadı.");
        }

        return (await _appointments.GetAvailableVeterinariansAsync(hizmetId, date)).Select(ApiMapping.ToDto).ToList();
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Giriş yapan kullanıcının kendi hayvanının geçmiş aşılarını ve yaklaşan/gecikmiş aşı dozlarını döner.")]
    public async Task<PetVaccinationsDto> AsiTakvimi([Description("Hayvanın adı (ör. Boncuk)")] string hayvanAdi)
    {
        var pet = await FindOwnPetAsync(hayvanAdi);
        var history = await _vaccinations.GetForPetAsync(pet.Id);
        return ApiMapping.ToDto(pet, history, _vaccinations.GetUpcoming(history));
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Giriş yapan kullanıcının hayvanı için 'Bekliyor' durumunda randevu oluşturur. Çakışma veya kural ihlali varsa nedenini açıklar. Önce uygun_saatler ile boş saati kontrol edin.")]
    public async Task<BookingResultDto> RandevuOlustur(
        [Description("Hayvanın adı")] string hayvanAdi,
        [Description("Hizmetin kimliği")] int hizmetId,
        [Description("Hekimin kimliği (uygun_saatler sonucundaki veterinarianId)")] int hekimId,
        [Description("Tarih, yyyy-MM-dd")] string tarih,
        [Description("Başlangıç saati, HH:mm (ör. 10:00)")] string saat,
        [Description("İsteğe bağlı not")] string? not = null)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", out var date)
            || !TimeOnly.TryParseExact(saat, "HH:mm", out var time))
        {
            return new BookingResultDto(false, "Tarih yyyy-MM-dd, saat HH:mm biçiminde olmalıdır.", null);
        }

        var pet = await FindOwnPetAsync(hayvanAdi);
        var result = await _appointments.CreateAsync(CurrentUserId, new BookingRequest(pet.Id, hekimId, hizmetId, date, time, not));
        if (!result.Succeeded)
        {
            return new BookingResultDto(false, result.Error ?? "Randevu oluşturulamadı.", null);
        }

        var created = await _appointments.GetForOwnerByIdAsync(result.Id!.Value, CurrentUserId);
        return new BookingResultDto(true, "Randevu 'Bekliyor' durumunda oluşturuldu; hekim onayı bekleniyor.", ApiMapping.ToDto(created!));
    }

    // Yalnızca oturumdaki kullanıcının hayvanları aranır; başkasının hayvanı "bulunamadı" sayılır.
    private async Task<Pet> FindOwnPetAsync(string name)
    {
        var matches = (await _pets.GetForOwnerAsync(CurrentUserId))
            .Where(p => string.Equals(p.Name, name?.Trim(), StringComparison.CurrentCultureIgnoreCase))
            .ToList();

        return matches.Count switch
        {
            1 => matches[0],
            0 => throw new McpException($"'{name}' adlı bir hayvanınız bulunamadı."),
            _ => throw new McpException($"'{name}' adıyla birden fazla hayvanınız var; lütfen adları ayırt edin.")
        };
    }
}
