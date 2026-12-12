using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace VetKlinik.Models;

/// <summary>Randevu durumunun ekranda gösterilecek Türkçe adı ([Display] özniteliğinden okunur).</summary>
public static class StatusText
{
    public static string Of(AppointmentStatus status) =>
        typeof(AppointmentStatus).GetField(status.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? status.ToString();
}
