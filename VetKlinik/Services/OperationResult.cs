namespace VetKlinik.Services;

/// <summary>Bir servis işleminin sonucu: başarılıysa Error boştur, değilse kullanıcıya gösterilecek Türkçe mesajı içerir.</summary>
public sealed record OperationResult(bool Succeeded, string? Error = null)
{
    public static OperationResult Ok() => new(true);
    public static OperationResult Fail(string error) => new(false, error);
}
