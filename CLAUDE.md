# Veteriner Kliniği Randevu ve Hasta Takip Sistemi
Stack: ASP.NET Core MVC (.NET 10), C#, EF Core Code First + SQLite, ASP.NET Core Identity, Bootstrap 5, jQuery, ModelContextProtocol.AspNetCore.

## Kurallar
- Kod isimleri İngilizce, arayüz metinleri Türkçe. MCP araç adları: uygun_saatler, asi_takvimi, randevu_olustur.
- İş kuralları SADECE Services/ içinde. Controller, REST API ve MCP araçları servisleri çağırır; kuralı kopyalama.
- API ve MCP entity değil DTO döner.
- Kullanıcı kimliği HER ZAMAN oturumdan (claims) alınır. Başka kullanıcının kaydı istenirse 404 dön.
- Parola/anahtar/token kodda veya depoda olmasın (ödevdeki admin hesabı hariç).
- Küçük adımlarla ilerle, her değişiklikten sonra dotnet build çalıştır. İstenmeyen paket ekleme, mimariyi değiştirme.
- Randevu çakışması: yeni.Baslangic < mevcut.Bitis && yeni.Bitis > mevcut.Baslangic (yalnızca Bekliyor ve Onaylandı randevulara karşı). Süre çakışmaya dahildir.
- Randevu, hekimin o günkü müsaitlik aralığına ve kliniğin çalışma saatine tamamen sığmalı; hekim seçilen hizmeti vermeli; geçmiş zamana randevu olmaz.