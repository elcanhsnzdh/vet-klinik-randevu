namespace VetKlinik.Services;

/// <summary>Bir servis işleminin sonucu: başarılıysa Error boştur, değilse kullanıcıya gösterilecek Türkçe mesajı içerir.
/// NotFound true ise kayıt yoktur ya da çağıranın erişimi yoktur; controller bunu 404'e çevirir.</summary>
public sealed record OperationResult(bool Succeeded, string? Error = null, bool NotFound = false, int? Id = null)
{
    public static OperationResult Ok() => new(true);
    /// <summary>Yeni kayıt oluşturuldu (API 201 ve Location için kimliğiyle).</summary>
    public static OperationResult Created(int id) => new(true, Id: id);
    public static OperationResult Fail(string error) => new(false, error);
    public static OperationResult Missing(string error = "Kayıt bulunamadı.") => new(false, error, true);
}
