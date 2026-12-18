# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci numarası** | b221210557 |
| **Adı soyadı** | Elcan Huseynzade |
| **Ders grubu** | 1-B |
| **GitHub bağlantısı** | https://github.com/elcanhsnzdh/vet-klinik-randevu |

Web Programlama dersi dönem projesi. Proje bireysel yapılmıştır.

## 1. Projenin tanıtımı

Veteriner kliniklerinin hizmetlerini, hekimlerini, evcil hayvanların muayene ve aşı geçmişini ve hayvan sahiplerinin randevularını yöneten bir web uygulamasıdır. Uygulama ayrıca bir yapay zekâ asistanının (Claude Desktop, VS Code, MCP Inspector) kullanabileceği bir **MCP sunucusu** içerir.

**Kullanılan teknolojiler:** ASP.NET Core MVC (.NET 10), C#, Entity Framework Core (Code First, Migration, LINQ), SQLite, ASP.NET Core Identity, Bootstrap 5, HTML5/CSS3, JavaScript/jQuery, ModelContextProtocol.AspNetCore.

### Kullanıcı rolleri

| Rol | Yapabilecekleri |
|---|---|
| **Admin** | Klinik, çalışma saati, hizmet (süre/ücret), uzmanlık, hekim (müsaitlik, hizmetler, giriş hesabı), hayvan, aşı ve randevu yönetimi; üye adına randevu açma/düzenleme; randevu onay/red; hizmet raporu |
| **Veteriner** | Yalnızca kendi randevularını görür; onaylar veya reddeder; muayeneyi tamamlayıp muayene notu girer |
| **Üye (hayvan sahibi)** | Kayıt olur; kendi hayvanlarını yönetir; aşı takvimini görür; hizmet, hekim ve saat seçerek randevu alır, randevusunu iptal eder |

### Randevu kuralları

Bütün iş kuralları `Services/` klasöründedir. MVC ekranları, REST API ve MCP araçları aynı servisleri çağırır; kural tek yerde yazılıdır.

- Randevu "Bekliyor" durumunda oluşur; Admin veya ilgili veteriner onaylar ya da reddeder. Durumlar: Bekliyor, Onaylandı, Reddedildi, Tamamlandı, İptal.
- **Çakışma:** aynı tarihte `yeni.Başlangıç < mevcut.Bitiş` ve `yeni.Bitiş > mevcut.Başlangıç` ise çakışır. Yalnızca Bekliyor ve Onaylı randevulara karşı denetlenir. Hizmet süresi hesaba dahildir. Hem hekim hem de aynı hayvan için geçerlidir (hekim farklı olsa bile bir hayvan aynı saatte iki yerde olamaz).
- Randevu, hekimin o günkü müsaitlik aralığına **ve** kliniğin çalışma saatine tamamen sığmalıdır.
- Hekim seçilen hizmeti vermelidir. Geçmiş zamana randevu alınamaz.
- Randevu anındaki süre ve ücret randevuya kopyalanır; hizmet fiyatı sonradan değişse eski kayıtlar değişmez.
- **Yetkilendirme:** Kullanıcı kimliği her zaman oturumdan alınır. Adres çubuğunda `id` değiştirerek başkasının hayvanına veya randevusuna erişilemez; sunucu 404 döner.

## 2. Veritabanı modeli (ER diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahibi"
    ApplicationUser |o--o| Veterinarian : "giriş hesabı"
    Clinic ||--o{ ClinicWorkingHour : "çalışma saatleri"
    Clinic ||--o{ Service : "sunar"
    Clinic ||--o{ Veterinarian : "çalışır"
    Veterinarian ||--o{ AvailabilitySlot : "müsaitlik"
    Veterinarian ||--o{ VeterinarianService : ""
    Service ||--o{ VeterinarianService : ""
    Veterinarian ||--o{ VeterinarianSpecialty : ""
    Specialty ||--o{ VeterinarianSpecialty : ""
    Pet ||--o{ Vaccination : "aşı kayıtları"
    Pet ||--o{ Appointment : ""
    Veterinarian ||--o{ Appointment : ""
    Service ||--o{ Appointment : ""
    Appointment ||--o| ExaminationNote : "muayene notu"

    Appointment {
        int Id
        date Date
        time StartTime
        time EndTime
        int DurationMinutes
        decimal Price
        enum Status
        string OwnerNote
    }
    Pet {
        int Id
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
    }
    Vaccination {
        int Id
        string VaccineName
        date AdministeredDate
        date NextDoseDate
    }
    ExaminationNote {
        int Id
        string Diagnosis
        string Treatment
        string Notes
    }
```

| Tablo | Açıklama |
|---|---|
| `AspNetUsers`, `AspNetRoles`… | Identity tabloları. Kullanıcı (`ApplicationUser`) ad soyad taşır; roller `Admin`, `Veterinarian`, `Member` |
| `Clinics`, `ClinicWorkingHours` | Klinik ve haftanın her günü için açılış/kapanış saati (veya kapalı) |
| `Services` | Hizmet: ad, **süre (dk)**, **ücret** |
| `Veterinarians`, `AvailabilitySlots` | Hekim ve günlere göre müsaitlik aralıkları |
| `VeterinarianServices`, `VeterinarianSpecialties` | Hekim–hizmet ve hekim–uzmanlık çoktan çoğa bağlantıları |
| `Pets`, `Vaccinations` | Evcil hayvan ve aşı kayıtları (sonraki doz tarihiyle) |
| `Appointments` | Randevu: tarih, başlangıç/bitiş saati, süre, ücret, durum |
| `ExaminationNotes` | Muayene notu; randevuyla **bire-bir**, ayrı tablo |

Veritabanı Code First ile `Migrations/` klasöründeki migration'lardan oluşur.

## 3. Ekran görüntüleri

| | |
|---|---|
| ![Giriş](docs/ekran-goruntuleri/giris.png) | ![Admin paneli](docs/ekran-goruntuleri/admin-panel.png) |
| Giriş | Admin paneli |
| ![Randevu alma](docs/ekran-goruntuleri/randevu-alma.png) | ![Hekim onay](docs/ekran-goruntuleri/hekim-randevular.png) |
| Üye randevu alma (uygun saatler AJAX ile gelir) | Hekim randevu listesi ve muayene tamamlama |
| ![Aşı takvimi](docs/ekran-goruntuleri/asi-takvimi.png) | ![Rapor](docs/ekran-goruntuleri/rapor.png) |
| Üye aşı takvimi (Gecikti / Yaklaşıyor) | Hizmete göre randevu ve ciro raporu |

## 4. REST API

Entity yerine **DTO** döner; doğru HTTP durum kodlarını kullanır (200, 201, 400, 401, 403, 404, 415). Filtreler LINQ ile veritabanında çalışır. Kimlik doğrulama oturum çerezidir; komut satırı için önce `POST /api/auth/login` ile giriş yapılır.

| Uç | Yetki | Açıklama |
|---|---|---|
| `GET /api/veterinarians?specialtyId=&serviceId=` | herkes | Hekim listesi, uzmanlık/hizmete göre filtre |
| `GET /api/veterinarians/available?serviceId=&date=` | herkes | Belirli gün ve hizmet için boş saati olan hekimler |
| `GET /api/pets/{id}/vaccinations` | hayvanın sahibi, admin | Aşı geçmişi ve yaklaşan/gecikmiş dozlar (başkasının hayvanı 404) |
| `GET /api/appointments?status=&from=` | üye | Kendi randevuları |
| `GET /api/appointments/{id}` | üye | Tek randevu (başkasınınki 404) |
| `POST /api/appointments` | üye | Randevu oluşturur (201; kural ihlalinde 400) |
| `GET /api/reports/services?from=&to=` | admin | Hizmet türüne göre randevu sayısı ve ciro |

**Swagger:** Uygulama geliştirme ortamında (`dotnet run` varsayılanı) çalışırken `http://localhost:5222/swagger` adresinde tüm REST uçları listelenir ve denenebilir. Önce `POST /api/auth/login` ile giriş yapılır (çerez tarayıcıda saklanır), ardından diğer uçlar "Try it out" ile çağrılır.
| `POST /api/auth/login` | herkes | Oturum çerezi verir |

**Örnek istek: boş saati olan hekimler**

```http
GET /api/veterinarians/available?serviceId=3&date=2026-12-21
```

```json
[
  {
    "veterinarianId": 2,
    "fullName": "Dr. Mehmet Kaya",
    "slots": [
      { "start": "10:00", "end": "11:30" },
      { "start": "10:15", "end": "11:45" }
    ]
  }
]
```

**Örnek istek: randevu oluşturma** (giriş yapmış üye)

```http
POST /api/appointments
Content-Type: application/json

{ "petId": 1, "veterinarianId": 1, "serviceId": 1, "date": "2026-12-21", "startTime": "10:00", "note": "api" }
```

`201 Created`, `Location: /api/appointments/3`

```json
{
  "id": 3, "date": "2026-12-21", "start": "10:00", "end": "10:30",
  "status": "Pending", "pet": "Boncuk", "veterinarian": "Dr. Ayşe Yılmaz",
  "service": "Muayene", "price": 500.0
}
```

Aynı isteği tekrarlayınca `400 Bad Request` ve nedeni döner:

```json
{ "title": "Bad Request", "status": 400, "detail": "Bu hayvanın aynı saatte başka bir randevusu var." }
```

**Rapor** (admin): `GET /api/reports/services` → `[{ "serviceId": 1, "serviceName": "Muayene", "appointmentCount": 3, "completedCount": 1, "revenue": 500.0 }]`. Reddedilen ve iptal edilen randevular sayılmaz; ciro yalnızca tamamlanan randevulardan, randevu anındaki ücretle hesaplanır. Admin panelindeki **Raporlar** sayfası bu veriyi jQuery ile API'den çeker.

## 5. MCP sunucusu

Sunucu `/mcp` adresinde (Streamable HTTP) çalışır. REST API ve MVC ile aynı servis katmanını kullanır.

| Araç | Tür | Açıklama |
|---|---|---|
| `uygun_saatler(hizmetId, tarih)` | okuma | O gün boş olan hekimleri ve saatleri listeler |
| `asi_takvimi(hayvanAdi)` | okuma | Kullanıcının hayvanının geçmiş ve yaklaşan aşılarını döner |
| `randevu_olustur(hayvanAdi, hizmetId, hekimId, tarih, saat, not)` | **yazma** | "Bekliyor" durumunda randevu oluşturur; çakışma varsa nedenini açıklar |

**Yetkilendirme:** `/mcp` ucu `Authorization: Basic` başlığı ister; e-posta ve parola normal uygulama hesabıyla doğrulanır. Yalnızca **Üye** rolü çağırabilir (diğerleri 403, kimliksiz 401). Araçların kullanıcı parametresi yoktur: veri her zaman doğrulanmış kullanıcıya aittir ve hayvan adı yalnızca kullanıcının kendi hayvanları arasında aranır.

**MCP Inspector ile deneme**

```powershell
npx @modelcontextprotocol/inspector
```

Transport: **Streamable HTTP**, URL: `http://localhost:5222/mcp`. Authentication bölümünden `Authorization` başlığı ekleyin; değer, `e-posta:parola` metninin base64 hâlinin başına `Basic ` eklenerek oluşturulur:

```powershell
"Basic " + [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("demo.uye@vetklinik.test:Demo123"))
```

| | |
|---|---|
| ![Araç listesi](docs/ekran-goruntuleri/mcp-arac-listesi.png) | ![randevu_olustur](docs/ekran-goruntuleri/mcp-randevu-olustur.png) |
| MCP Inspector: araç listesi | `randevu_olustur` çağrısı ve sonucu |

## 6. Kurulum ve çalıştırma

Gereksinim: .NET 10 SDK.

```powershell
cd VetKlinik
dotnet run
```

Uygulama `http://localhost:5222` adresinde açılır. İlk çalıştırmada SQLite veritabanı (`vetklinik.db`) otomatik oluşturulur, migration'lar uygulanır ve örnek veri yüklenir. Bağlantı dizesi yalnızca yerel bir SQLite dosyasıdır; parola veya API anahtarı depoda yoktur.

### Hesaplar

| Rol | E-posta | Parola |
|---|---|---|
| Admin (ödevde verilen) | `b221210557@sakarya.edu.tr` | `sau` |
| Demo üye | `demo.uye@vetklinik.test` | `Demo123` |
| Veteriner | admin panelinde **Hekimler → Düzenle** ile e-posta ve parola girilerek açılır | |

Demo üye ve parolası yalnızca örnek veri içindir, gerçek bir kişiye veya hesaba ait değildir. Üye olarak yeni kayıt da oluşturulabilir (parola: en az 6 karakter, rakam, büyük ve küçük harf).

Örnek veri: 1 klinik, 3 hekim, 5 hizmet, demo üyenin iki hayvanı (Boncuk, Karabaş), geçmiş tarihli bir onaylı ve bir tamamlanmış randevu, üç aşı kaydı. Onaylı randevuyu denemek için Dr. Ayşe Yılmaz'a bir giriş hesabı açıp "Muayeneyi Tamamla"yı deneyebilirsiniz.

## 7. Proje yapısı

```
VetKlinik/
  Areas/Admin|Member|Vet/   Rol bazlı MVC ekranları (Controllers, Views)
  Controllers/Api/          REST API
  Mcp/                      MCP araçları ve kimlik doğrulama
  Services/                 İş kuralları (tek yerde)
  Dtos/                     API ve MCP için DTO'lar
  Models/, Data/            Entity'ler, DbContext, seed, migration'lar
  ViewModels/               Form modelleri
  wwwroot/js/               jQuery/AJAX betikleri
```
