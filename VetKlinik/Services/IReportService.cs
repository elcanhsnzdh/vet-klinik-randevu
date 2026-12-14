namespace VetKlinik.Services;

/// <summary>Yönetim raporları.</summary>
public interface IReportService
{
    /// <summary>Hizmete göre randevu sayısı ve ciro. Tarihler verilmezse tüm kayıtlar.</summary>
    Task<List<ServiceReportRow>> GetServiceReportAsync(DateOnly? from, DateOnly? to);
}

public record ServiceReportRow(int ServiceId, string ServiceName, int AppointmentCount, int CompletedCount, decimal Revenue);
