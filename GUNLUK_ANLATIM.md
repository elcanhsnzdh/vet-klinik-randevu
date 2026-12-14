# Günlük Anlatım Defteri

Her çalışma gününün sonunda o gün eklenen dosyaların anlatımı ve sınav soruları buraya eklenir. En yeni gün en üsttedir. Kod sonradan değişirse ilgili anlatım güncellenir.

---

## 14.12.2026 (Gün 5-6 anlatımı: Üye ve hekim alanları, randevu kuralları)

Bu bölümdeki kod 13 Aralık'ta commit'lendi; anlatım 14 Aralık'ta yazıldı.

### Üye ve hekim alanları (Gün 5)

**Areas/Member/Controllers/MemberControllerBase.cs ve Areas/Vet/Controllers/VetControllerBase.cs**: Alanların ortak ataları. Rol kısıtı burada durur ve `CurrentUserId` oturumdaki claim'den okunur. Kullanıcı kimliği hiçbir zaman formdan veya adresten alınmaz.

**Member/PetsController.cs ve ViewModels/MemberPetFormViewModel.cs**: Üye yalnızca kendi hayvanlarını yönetir. Formda `OwnerId` alanı yoktur; sahip serviste oturumdaki kullanıcıdan atanır. Başkasının hayvanı istenirse 404 döner.

**Member/VaccinationsController.cs**: Aşı takvimi salt okunurdur. Sonraki doz geçmişse "Gecikti", 30 gün içindeyse "Yaklaşıyor" etiketi gösterilir.

### Randevu kuralları (Gün 6)

**Services/AppointmentService.cs**: Projenin kalbi. Bütün randevu kuralları buradadır:
- Randevu, hekimin müsaitliği ile klinik saatinin kesiştiği pencereye tamamen sığmalı.
- Çakışma: `yeni.Start < mevcut.End && yeni.End > mevcut.Start`, yalnızca Bekliyor ve Onaylı randevulara karşı. Hem hekim hem hayvan için denetlenir.
- Hekim seçilen hizmeti vermeli, geçmiş zamana randevu olmaz.

`CheckTime` metodunu hem uygun saat listesi hem randevu oluşturma kullanır, böylece kural tek yerdedir. Kontrol ve kayıt aynı transaction içindedir.

**Onay, red, tamamlama**: Admin her randevuyu, hekim yalnızca kendininkini yönetir (`Actor` kaydı). Tamamlama yalnızca onaylı ve başlamış randevuda yapılır, tanı zorunludur ve `ExaminationNote` oluşur.

**wwwroot/js/appointment-create.js**: Hizmet seçilince hekimleri, hekim ve tarih seçilince uygun saatleri jQuery/AJAX ile getirir. Sayfa yenilenmez. Asıl denetim yine sunucudadır.

**Admin randevu Create/Edit**: Admin bir üye adına randevu açar; aynı `CreateAsync` çağrılır. Edit yalnızca Bekliyor durumunda hekim, tarih ve saati değiştirir (`RescheduleAsync`); randevunun kendisi çakışma hesabından hariç tutulur.

### Altyapı

**Data/SampleDataSeeder.cs**: Boş veritabanında örnek klinik, demo üye, hayvanlar, randevular ve aşılar ekler; ikinci çalışmada çoğaltmaz.

**Program.cs**: Seed'lerden önce `Database.MigrateAsync()` çalışır; veritabanı yoksa kurulur.

**Views/Shared/_LogoutButton.cshtml**: Çıkış formu tek yerdedir. `asp-area=""` olmazsa alan sayfalarında form yanlış adrese gider.

### Sınav soruları

1. Üye hayvan formunda `OwnerId` olsaydı nasıl bir saldırı yapılabilirdi?
2. 10:00-10:30 randevusu varken 10:30 alınabilir mi? Çakışma formülüyle açıkla.
3. Uygun saat listesi zaten doğruyken `CreateAsync` neden kuralları tekrar denetliyor?
4. Randevu düzenlenirken neden kendisi çakışma hesabından çıkarılıyor?
5. Çıkış neden `POST`, ve `asp-area=""` neyi düzeltti?

### Cevaplarım ve değerlendirme

Henüz cevaplanmadı.

---

## 13.12.2026 (Gün 4 devamı: Hayvan, Aşı Kaydı ve Randevu yönetimi)

Dünkü kalıp aynen sürdü: **Controller → Service → DbContext**, formlar için ViewModel, mesajlar için `OperationResult`. Bugün admin paneline üç modül daha eklendi. Randevu modülü kasıtlı olarak yarım: yalnızca liste, detay, iptal ve silme var; randevu oluşturma ve onay/red kuralları Gün 6'da yazılacak.

### Hayvan

**Services/IPetService.cs ve PetService.cs**: Hayvan kayıtlarının CRUD işlemleri. Kurallar: sahip var olmalı ve **Üye rolünde** olmalı (admin veya hekim hesabı hayvan sahibi yapılamaz), doğum tarihi gelecekte olamaz, randevusu veya aşı kaydı olan hayvan silinemez (geçmiş kayıtlar bozulmasın diye; veritabanında da `Restrict` ayarı bunu zorlar). Sahip bilgisi `Pet.OwnerId` ile gelir. Bu servis şimdilik admin tarafından kullanılıyor; Gün 5'te üye kendi hayvanını eklerken `OwnerId` formdan değil, **oturumdan (claims)** alınacak ve aynı servis çağrılacak. `GetOwnersAsync` sahip listesini `UserManager.GetUsersInRoleAsync` ile üretir.

**ViewModels/PetFormViewModel.cs**: Formun veri taşıyıcısı. Kilo ve doğum tarihi `nullable` olduğu için boş bırakılabilir. `OwnerId` alanı yalnızca admin formunda vardır. Sahip listesi (`SelectListItem`) ekrana özgü olduğu için ViewModel'dedir, servis katmanında değildir.

**Areas/Admin/Controllers/PetsController.cs ve Views/Pets/**: Liste, ekle, düzenle, sil ekranları. `_Form.cshtml` Create ve Edit'te ortak kullanılır. `Edit` POST'ta yine `[FromRoute] int id` kullanıldı; adresteki id ile formdaki gizli `Id` uyuşmazsa 404 döner. Tarih alanı `type="date"` olduğu için tarayıcı takvim gösterir.

### Aşı Kaydı

**Services/IVaccinationService.cs ve VaccinationService.cs**: Aşı kayıtlarının CRUD işlemleri. Kurallar: hayvan var olmalı, aşının yapıldığı tarih gelecekte olamaz, **sonraki doz tarihi yapıldığı tarihten sonra olmalı**. Aşı kaydı başka kayda bağlı olmadığı için silinebilir. Liste en yeni aşı en üstte olacak şekilde sıralanır. Bu servis ileride MCP aracı `asi_takvimi`'nin de dayanağı olacak.

**ViewModels/VaccinationFormViewModel.cs**: Yapıldığı tarih burada `DateOnly?` (nullable) tanımlıdır. Sebep: `DateOnly` nullable olmazsa kullanıcı alanı boş bıraksa bile değer `01.01.0001` gelir ve "zorunludur" uyarısı hiç çıkmaz. `[Required]` ancak nullable alanda anlamlıdır. Entity'deki `Vaccination` ise nullable olmayan tarih tutar; çünkü veritabanında bu alan boş olamaz. ViewModel ile entity arasındaki fark tam da bu tür ekran ihtiyaçlarından doğar.

**Areas/Admin/Controllers/VaccinationsController.cs ve Views/Vaccinations/**: CRUD ekranları. Hayvan listesi "Pamuk (Kedi) - Sahip Adı" biçiminde gelir, böylece aynı adlı iki hayvan karışmaz. Yeni kayıtta yapıldığı tarih bugün olarak ön doldurulur.

### Randevu (admin tarafı)

**Services/IAppointmentAdminService.cs ve AppointmentAdminService.cs**: Randevuları listeler (isteğe bağlı durum filtresiyle), detayını getirir, iptal eder ve siler. Kurallar: yalnızca **Bekliyor veya Onaylandı** durumundaki randevu iptal edilebilir; bekleyen veya onaylı randevu doğrudan silinemez (önce iptal edilmeli, yanlışlıkla silinmesin diye); tamamlanmış veya muayene notu olan randevu hiç silinemez (tıbbi geçmiş). Sınıfa "Admin" adı verildi çünkü Gün 6'da randevu alma ve onaylama kuralları ayrı bir serviste toplanacak.

**Models/StatusText.cs**: `AppointmentStatus` enum değerinin Türkçe adını (`[Display(Name = "Onaylandı")]` gibi) okuyup ekranda gösterir. Enum'u ekrana yazarsak "Approved" çıkardı; bu yardımcı sınıf yansıma (reflection) ile özniteliği okur. View'larda `StatusText.Of(durum)` şeklinde kullanılır.

**Areas/Admin/Controllers/AppointmentsController.cs ve Views/Appointments/**: Liste sayfasında durum seçince `onchange` ile form otomatik gönderilir (küçük bir JavaScript). Detay sayfası randevu bilgilerini, varsa muayene notunu ve duruma göre "İptal Et" düğmesini veya "Sil" bağlantısını gösterir. İptal bir POST'tur (durum değiştirdiği için GET ile yapılmaz) ve anti-forgery token ile korunur.

### Program.cs ve Areas/Admin/Views/Home/Index.cshtml (değişen dosyalar)

`Program.cs`'e üç servis daha `AddScoped` ile eklendi. Panel ana sayfasına üç kart (Hayvanlar, Aşı Kayıtları, Randevular) eklendi ve kartlar 3 sütunlu düzene alındı (`col-lg-4`).

### Sınav soruları

1. `Pet.OwnerId` neden admin formunda seçiliyor ama üye ekranında formdan alınmayacak? Üye ekranında bu alan formda olsaydı hangi güvenlik açığı doğardı?
2. `DateOnly` ile `DateOnly?` arasındaki fark nedir? Aşı formunda yapıldığı tarih neden ViewModel'de nullable?
3. Bekleyen veya onaylı randevu neden doğrudan silinemiyor, önce iptal gerekiyor? Tamamlanmış randevu neden hiç silinemiyor?
4. Randevu iptali neden `GET` değil `POST` ile yapılıyor? `[ValidateAntiForgeryToken]` ne işe yarar?
5. `StatusText.Of` neden gerekli? Enum'u doğrudan ekrana yazsak ne görürdük ve `[Display]` özniteliğini nasıl okuyoruz?

### Cevaplarım ve değerlendirme

Henüz cevaplanmadı.

---

## 12.12.2026 (Gün 3 sonu + Gün 4: Admin paneli)

Bugün iki iş var. Önce Identity (kayıt, giriş, roller, admin hesabı, örnek veri) commit'lendi. Sonra Admin paneli yazıldı: Hizmet, Klinik, Uzmanlık ve Hekim yönetimi. Aşağıda panelin dosyaları var. Tüm panel aynı kalıba uyar: **Controller → Service → DbContext**. Controller yalnızca isteği alır ve sonucu gösterir, kurallar serviste durur. Bu, ödevin "iş kuralları tek yerde olsun, API ve MCP de aynı servisi çağırsın" şartının gereğidir.

### Ortak temel dosyalar

**Services/OperationResult.cs**: Bir servis işleminin sonucunu taşıyan küçük bir `record`. `Succeeded` true ise iş tamamdır, false ise `Error` içinde kullanıcıya gösterilecek Türkçe mesaj vardır. Servisler hata durumunda exception fırlatmak yerine `OperationResult.Fail("...")` döner; çünkü "bu ad zaten var" gibi durumlar beklenen iş durumlarıdır, program hatası değildir. Controller sonucu okuyup `ModelState`'e hata ekler veya TempData'ya mesaj yazar. İleride REST API ve MCP aracı da aynı sonucu kendi biçimine (HTTP 409, araç hatası) çevirecek.

**Areas/Admin/Controllers/AdminControllerBase.cs**: Admin panelindeki bütün controller'ların ortak atasıdır. `[Area("Admin")]` ile controller'ı Admin alanına koyar, `[Authorize(Roles = AppRoles.Admin)]` ile yalnızca Admin rolündekilerin girmesini sağlar. Yetki kuralı tek yerde durduğu için yeni bir controller yazarken yetkiyi unutmak mümkün değildir. Giriş yapmamış kişi giriş sayfasına, üye veya hekim "Erişim Engellendi" sayfasına yönlenir.

**Areas/Admin/Controllers/HomeController.cs ve Views/Home/Index.cshtml**: Panelin açılış sayfasıdır. Dört kart (Klinikler, Hizmetler, Uzmanlıklar, Hekimler) ilgili listelere bağlanır. Bootstrap'in kart ve grid sınıfları kullanıldı; ekran küçülünce kartlar alt alta dizilir.

**Areas/Admin/Views/_ViewImports.cshtml ve _ViewStart.cshtml**: Area içindeki view'lar ana projedeki ayarları otomatik görmez; bu iki dosya Admin view'larına tag helper'ları, namespace'leri ve ortak `_Layout` düzenini tanıtır. Bunlar olmadan `asp-for` gibi etiketler çalışmaz.

**Models/TurkishDays.cs**: Haftanın günlerini Pazartesi'den Pazar'a sıralar ve Türkçe adlarını verir. .NET'te `DayOfWeek` Pazar'dan başlar ve adlar İngilizcedir; ekranda "Pazartesi, Salı…" göstermek için bu yardımcı sınıf yazıldı. Hem klinik saatleri hem hekim müsaitliği formu aynı sırayı kullanır.

### Hizmet yönetimi

**Services/IServiceCatalogService.cs ve ServiceCatalogService.cs**: Hizmet (Muayene, Aşı…) için listele, getir, ekle, güncelle, sil işlemleri. Kurallar: klinik var olmalı, aynı klinikte aynı ad (büyük/küçük harf fark etmez) iki kez olamaz, randevuda veya bir hekime atanmış hizmet silinemez. Sınıfın adı `Service` modeliyle karışmasın diye "ServiceCatalog" seçildi. `DbContext` constructor ile gelir (dependency injection).

**ViewModels/ServiceFormViewModel.cs**: Formun veri taşıyıcısı. Süre ve ücret `nullable` tanımlıdır ki alan boşken "zorunludur" mesajı görünsün (nullable olmasa kullanıcı hiçbir şey yazmasa bile 0 gelirdi). `Range` ile süre ve ücret için sınır konur. Entity'yi doğrudan forma bağlamak yerine ViewModel kullanılır; böylece kullanıcı formdan `Id` gibi alanları kurcalayıp başka kayıtlara yazamaz (over-posting).

**Areas/Admin/Controllers/ServicesController.cs ve Views/Services/ (Index, Create, Edit, Delete)**: Liste, ekleme, düzenleme ve silme ekranları. Silme iki adımlıdır: önce onay sayfası (GET), sonra POST. `Edit` POST'ta `[FromRoute] int id` kullanıldı; çünkü formdaki gizli `Id` ile adresteki `id` farklıysa kayıt karışabilirdi (testte bunu yakaladık, artık 404 döner). Formlarda `@Html.AntiForgeryToken` otomatik eklenir ve `[ValidateAntiForgeryToken]` ile kontrol edilir (CSRF koruması).

### Klinik yönetimi

**Services/IClinicService.cs ve ClinicService.cs**: Klinik ve çalışma saatlerini yönetir. Aynı ad ikinci kez açılamaz, bir gün için ikinci saat satırı girilemez, açık günde kapanış açılıştan sonra olmalıdır. Saat kuralı `ClinicWorkingHour.Validate` içinde zaten yazılı olduğu için serviste tekrar kopyalanmaz, o metot çağrılır (kural tek yerde kalır). Güncellemede 7 günlük satırlar tek tek bulunup değiştirilir. Hizmeti veya hekimi olan klinik silinemez.

**ViewModels/ClinicFormViewModel.cs**: Klinik adı, adres, telefon ve 7 satırlık çalışma saati listesini taşır. `IValidatableObject` ile "gün açıksa açılış ve kapanış saati girilmeli" kuralı sunucuda kontrol edilir. `Hours[i].OpenTime` biçimindeki alan adları sayesinde ASP.NET form satırlarını otomatik listeye çevirir (model binding).

**Areas/Admin/Controllers/ClinicsController.cs ve Views/Clinics/**: CRUD ekranları. `_Form.cshtml` kısmi görünümü Create ve Edit'te ortak kullanılır, tekrar yazılmaz. Saat alanları `type="time"` olduğu için tarayıcı saat seçici gösterir. Listede açık günler "Pzt, Sal…" kısaltmasıyla özetlenir.

### Uzmanlık yönetimi

**Services/ISpecialtyService.cs ve SpecialtyService.cs**: Uzmanlık (Cerrahi, Dermatoloji…) için CRUD. Aynı ad ikinci kez eklenemez, bir hekime atanmış uzmanlık silinemez. En küçük servis olduğu için kalıbı anlamak için iyi bir örnektir.

**Areas/Admin/Controllers/SpecialtiesController.cs ve Views/Specialties/**: `[Bind(nameof(Specialty.Name))]` ile formdan yalnızca `Name` alanı kabul edilir; `Id` adresten gelir. Böylece ayrı bir ViewModel yazmaya gerek kalmadan over-posting engellenir (alan tek olduğu için bu yeterli).

### Hekim yönetimi

**Services/IVeterinarianService.cs**: Servisin sözleşmesi. İçinde iki `record` vardır: `VeterinarianInput` (formdan gelen bilgiler) ve `VeterinarianFormOptions` (seçim listeleri). Servis, MVC'ye özgü sınıfları (ViewModel, SelectListItem) bilmez; böylece API ve MCP de aynı servisi kullanabilir.

**Services/VeterinarianManagementService.cs**: Panelin en kapsamlı dosyası. Kurallar: hizmetler hekimin kendi kliniğine ait olmalı; müsaitlik aralığı kliniğin o günkü çalışma saatine sığmalı ve klinik kapalıysa girilemez; aynı gün aralıkları çakışmamalı. İsteğe bağlı olarak `UserManager` ile Veterinarian rolünde giriş hesabı açar. Hesap ve hekim kaydı bir **transaction** içinde yapılır: parola zayıf çıkarsa hekim de kaydedilmez, yarım kayıt kalmaz. Güncellemede çoka-çok tablolarda yalnızca farklar eklenip silinir. Sınıf adı `VeterinarianService` olamadı, çünkü aynı adda bir model (`VeterinarianService` join tablosu) var ve derleme "belirsiz başvuru" hatası verdi; bu yüzden "Management" eklendi.

**ViewModels/VeterinarianFormViewModel.cs**: Ad, klinik, seçilen uzmanlıklar ve hizmetler, 7 günlük müsaitlik satırı ve isteğe bağlı hesap bilgilerini taşır. Seçim listeleri (`SelectListItem`) buradadır çünkü yalnızca ekran içindir. E-posta girilip parola boş bırakılırsa `Validate` hata verir.

**Areas/Admin/Controllers/VeterinariansController.cs ve Views/Veterinarians/**: CRUD ekranları. `Edit` GET'te mevcut seçimler formda işaretli gelir; hesabı olan hekimde hesap kutuları gizlenip "şu hesaba bağlı" yazılır. Onay kutuları `name="SelectedServiceIds"` ile aynı ada sahip olduğundan ASP.NET bunları tek bir `List<int>` olarak toplar. `ToInput` metodu ViewModel'i servisin anlayacağı `VeterinarianInput`'a çevirir.

### Program.cs ve Views/Shared/_Layout.cshtml (değişen dosyalar)

`Program.cs`'e dört servis `AddScoped` ile eklendi: istek başına bir nesne üretilir, çünkü `DbContext` de istek başınadır. Ayrıca sayıların nokta ile gönderilmesi sorun çıkardığından (makine tr-TR, "750.50" 75050 okunuyordu) istek kültürü `InvariantCulture`'a sabitlendi. `_Layout.cshtml`'e yalnızca Admin'e görünen "Yönetim" bağlantısı ve başarı/hata kutuları eklendi.

### Sınav soruları

1. Controller'da neden iş kuralı yazmıyoruz? Hekim ekleme kuralları (hizmet klinik uyumu gibi) serviste durunca API ve MCP açısından ne kazanırız?
2. `OperationResult` ile exception fırlatmak arasındaki fark nedir? "Bu ad zaten var" durumu için neden birincisi seçildi?
3. Hekim kaydı ile giriş hesabını neden aynı transaction içinde oluşturuyoruz? Parola zayıfsa ne olur?
4. Entity yerine ViewModel kullanmanın iki nedenini söyle. Over-posting nedir ve `[Bind]` ile `[FromRoute]` bunu nasıl engeller?
5. Randevusu olan hekim veya hizmeti olan klinik neden silinemiyor? Veritabanında bunu hangi ayar da zorlar?

### Cevaplarım ve değerlendirme

Henüz cevaplanmadı.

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
