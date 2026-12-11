# Günlük Anlatım Defteri

Her çalışma gününün sonunda o gün eklenen dosyaların anlatımı ve sınav soruları buraya eklenir. En yeni gün en üsttedir. Kod sonradan değişirse ilgili anlatım güncellenir.

---

## 10.12.2026

20 dosya eklendi. `Program.cs` ve `appsettings.json` gibi yalnızca değiştirilen dosyalar listede yok.

### Veritabanı bağlamı

**1. [ApplicationDbContext.cs](VetKlinik/Data/ApplicationDbContext.cs)**
Uygulama ile veritabanı arasındaki köprüdür; her `DbSet` bir tabloya karşılık gelir. `IdentityDbContext<ApplicationUser>` sınıfından türediği için kullanıcı ve rol tabloları hazır gelir. `OnModelCreating` içinde uygulama varlıklarının ilişkileri, index'leri ve silme davranışları tanımlanır. Geçmiş kayıtlar yanlışlıkla yok olmasın diye çoğu ilişkide `Restrict`, sahibinden bağımsız anlamı olmayan kayıtlarda `Cascade` kullanılmıştır.

### Modeller

**2. [ApplicationUser.cs](VetKlinik/Models/ApplicationUser.cs)**
Sisteme giriş yapan kullanıcıyı temsil eder. `IdentityUser` sınıfından türediği için e-posta ve parola özeti gibi alanları yeniden yazmak gerekmez. Üzerine yalnızca `FullName` ve sahip olduğu hayvanların listesi (`Pets`) eklenmiştir. `Pet` ve `Veterinarian` ile ilişkilidir.

**3. [Pet.cs](VetKlinik/Models/Pet.cs)**
Hasta hayvanı tutar: ad, tür, ırk, doğum tarihi ve kilo. `OwnerId` ile `ApplicationUser`'a bağlıdır; `Vaccination` ve `Appointment` listeleri vardır. Bilinmeyebilecek alanlar `?` ile nullable yapılmıştır. `OwnerId` formdan değil oturumdan atanmalıdır, yoksa biri başkasının adına kayıt açabilir.

**4. [Clinic.cs](VetKlinik/Models/Clinic.cs)**
Kliniğin adını, adresini ve telefonunu tutar. `ClinicWorkingHour`, `Veterinarian` ve `Service` kayıtlarının üst varlığıdır. `[Phone]` ve `[StringLength]` hatalı girişi doğrulama aşamasında yakalar. Klinik ayrı tablo olduğu için bilgileri her hekimde tekrar edilmez.

**5. [ClinicWorkingHour.cs](VetKlinik/Models/ClinicWorkingHour.cs)**
Kliniğin haftanın bir günündeki açılış ve kapanış saatidir. `Clinic` ile bire-çok ilişkilidir ve aynı klinik için aynı gün iki kez girilemez (benzersiz index). `IsClosed` kapalı günleri belirtir. İki alanı birlikte karşılaştırmak hazır attribute'larla yapılamadığından `IValidatableObject` uygulanmıştır.

**6. [Veterinarian.cs](VetKlinik/Models/Veterinarian.cs)**
Hekimi temsil eder ve bir `Clinic`'e bağlıdır. Uzmanlıkları, verdiği hizmetler, müsaitlikleri ve randevuları koleksiyon olarak tutulur. `UserId`, hekimi bir giriş hesabına bağlar. Her hekimin hesabı olmak zorunda olmadığı için bu alan nullable'dır.

**7. [Specialty.cs](VetKlinik/Models/Specialty.cs)**
Cerrahi veya dermatoloji gibi uzmanlık alanlarını tutar. `Veterinarian` ile `VeterinarianSpecialty` üzerinden çoka-çok ilişkilidir. Adı benzersiz index'lidir, böylece aynı uzmanlık iki kez açılamaz. Düz metin yerine ayrı tablo olması yazım farklarından doğan tutarsızlığı önler.

**8. [VeterinarianSpecialty.cs](VetKlinik/Models/VeterinarianSpecialty.cs)**
Hekim ile uzmanlık arasındaki ara tablodur. Bir hekimin birçok uzmanlığı, bir uzmanlığın da birçok hekimi olabilir. Anahtarı `VeterinarianId` ve `SpecialtyId` çiftidir, bu yüzden aynı eşleşme tekrar eklenemez. Hekim silinince bağlantı da silinir, ama kullanılan bir uzmanlık silinemez.

**9. [Service.cs](VetKlinik/Models/Service.cs)**
Muayene veya aşı gibi sunulan hizmeti süre ve ücretiyle tutar. Bir `Clinic`'e aittir; `VeterinarianService` ve `Appointment` ile ilişkilidir. `[Range]` süreyi 5-480 dakikayla sınırlar. Para için `double` yerine ondalık yuvarlama hatalarını önleyen `decimal` kullanılmıştır.

**10. [VeterinarianService.cs](VetKlinik/Models/VeterinarianService.cs)**
Hangi hekimin hangi hizmeti verebildiğini tutan ara tablodur. `Veterinarian` ile `Service` arasında çoka-çok ilişki kurar. Randevu alınırken "hekim bu hizmeti veriyor mu" kuralı bu tablodan kontrol edilecektir. Anahtarı iki yabancı anahtarın birleşimidir.

**11. [AvailabilitySlot.cs](VetKlinik/Models/AvailabilitySlot.cs)**
Hekimin her hafta tekrarlanan müsaitlik aralığıdır. `Veterinarian`'a bağlıdır; gün, başlangıç ve bitiş saati içerir. Tarih yerine `DayOfWeek` kullanıldığı için her hafta yeniden kayıt girmek gerekmez. Bitişin başlangıçtan sonra olması `Validate` metodunda denetlenir.

**12. [Appointment.cs](VetKlinik/Models/Appointment.cs)**
Sistemin merkezindeki sınıftır; `Pet`, `Veterinarian` ve `Service`'i belirli bir tarih ve saatte buluşturur. Süre ve ücret hizmetten kopyalanacak şekilde ayrı alanlardır, böylece sonraki fiyat değişikliği eski randevuları etkilemez. `EndTime` saklandığı için çakışma sorgusu basitleşir. Varsayılan durum `Pending`'dir.

**13. [AppointmentStatus.cs](VetKlinik/Models/AppointmentStatus.cs)**
Randevunun durumunu belirten `enum`'dur. `Appointment.Status` alanında kullanılır ve veritabanına sayı olarak yazılır. `[Display]` ile kodda İngilizce, ekranda Türkçe ad kullanılabilir. `Cancelled` sona eklendi, çünkü araya eklemek eski kayıtların anlamını kaydırabilirdi.

**14. [Vaccination.cs](VetKlinik/Models/Vaccination.cs)**
Bir hayvana yapılan aşıyı kaydeder. `Pet` ile bire-çok ilişkilidir. Tekrar dozu olmayabileceği için `NextDoseDate` nullable'dır. Yaklaşan aşıları hızlı sorgulamak için bu alana index konmuştur.

**15. [ExaminationNote.cs](VetKlinik/Models/ExaminationNote.cs)**
Muayene sonrasında yazılan tanı, tedavi ve notları tutar. `Appointment` ile bire-bir ilişkilidir. Her randevunun notu olmadığı için ayrı tablo yapılmıştır. Tanı zorunludur, diğer iki metin alanı isteğe bağlıdır.

### Migration dosyaları

**16. [InitialCreate.cs](VetKlinik/Migrations/20261209224756_InitialCreate.cs)**
Veritabanını ilk kez kuran talimatlardır. Identity tablolarını ve uygulama tablolarını oluşturur. `Up` değişikliği uygular, `Down` geri alır. Code First yaklaşımında EF bunu C# sınıflarından üretir.

**17. [InitialCreate.Designer.cs](VetKlinik/Migrations/20261209224756_InitialCreate.Designer.cs)**
İlk migration anındaki modelin otomatik üretilmiş fotoğrafıdır. `InitialCreate` sınıfının diğer `partial` parçasıdır. EF bunu migration'ı tanımak ve işlemek için kullanır. Elle düzenlenmez.

**18. [ApplicationDbContextModelSnapshot.cs](VetKlinik/Migrations/ApplicationDbContextModelSnapshot.cs)**
Modelin en güncel halinin özetidir. Yeni migration eklerken EF mevcut sınıfları bununla karşılaştırıp farkı bulur. İkinci migration'da `UserId` eklendiği için güncellendi. Git'e girmelidir, yoksa ekipteki kişiler tutarsız migration üretebilir.

**19. [AddVeterinarianUserAndCancelled.cs](VetKlinik/Migrations/20261209231259_AddVeterinarianUserAndCancelled.cs)**
`Veterinarians` tablosuna `UserId` sütununu, index'ini ve yabancı anahtarını ekler. `AspNetUsers` tablosuyla ilişki kurar. `Cancelled` için bir işlem yoktur, çünkü `enum` zaten sayı olarak saklanır. Eski migration değiştirilmedi, çünkü o veritabanına çoktan uygulanmıştı.

**20. [AddVeterinarianUserAndCancelled.Designer.cs](VetKlinik/Migrations/20261209231259_AddVeterinarianUserAndCancelled.Designer.cs)**
İkinci migration anındaki modelin fotoğrafıdır. 19 numaralı sınıfın diğer `partial` parçasıdır. EF tarafından üretilir. Elle yazılmaz.

### Sınav soruları

1. `Appointment` içinde `Price` ve `DurationMinutes` neden `Service`'ten okunmak yerine ayrıca saklanıyor?
2. Hekim–hizmet ilişkisi için neden ayrı bir sınıf gerekiyor ve birleşik anahtar neyi engelliyor?
3. `Cascade` ile `Restrict` farkı nedir? Bu projeden her biri için bir örnek ver.
4. Mevcut randevu 10:00-10:30. Yeni randevular 10:30-11:00 ve 10:15-10:45 çakışır mı? Koşulu kullanarak açıkla.
5. Uygulanmış bir migration'ı düzenlemek yerine neden yeni migration oluşturulur?

### Cevaplarım ve değerlendirme

Henüz cevaplanmadı.
