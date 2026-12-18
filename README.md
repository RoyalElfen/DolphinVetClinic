# Dolphin Hayvan Kliniği (DolphinVetClinic)

- **Proje:** Dolphin Hayvan Kliniği (`DolphinVetClinic`)
- **Öğrenci No:** g231210033
- **Ad Soyad:** Yunus Emre Kurnalı
- **Ders Grubu:** 2A (2. Öğretim A Grubu)
- **GitHub Deposu:** https://github.com/RoyalElfen/DolphinVetClinic
- **Not (Bireysel Teslim):** Projeye iki kişilik grup olarak başladım, grup ayrıldıktan sonra projeyi tek başıma tamamladım ve bu depodan bireysel olarak teslim ediyorum. 27.11.2026'dan itibaren yaptığım commit'leri silmeden bu depoya taşıdım, ilk commit'ler eski grup deposunda da duruyor: https://github.com/RoyalElfen/Vet_Clinic_System. Geçmişte görünen `Hachan12` kullanıcısına ait 4 commit ("Add files via upload") grup döneminden kaldı; bu commit'lerle eklenen dosyalar son sürümde yok.

---

## 1. Proje Özeti ve Mimari

Bu projeyi Web Programlama dersi için Bursa/Nilüfer'de hizmet veren **Dolphin Hayvan Kliniği** senaryosu üzerinden geliştirdim. Uygulamada hayvan sahiplerinin kendi evcil hayvanlarını ve aşı takvimlerini takip edebilmesini, hekimlerin çalışma saatlerine göre çakışmasız online randevu alabilmesini, veterinerlerin muayene notu girebilmesini ve kliniğin kayıp hayvan ilanlarını yayınlayabilmesini amaçladım.

Altyapıda **ASP.NET Core MVC (.NET 10)**, **Entity Framework Core (Code-First + Migration)**, **SQLite** ve rol bazlı kimlik doğrulama için **ASP.NET Core Identity** (`Admin`, `Veterinarian`, `Customer`) kullandım. İş kurallarını controller içine yığmamak için `Services/` katmanına (`ClinicService`, `PetService`, `AppointmentService`, `LostPetService`) ayırdım. Böylece hem MVC ekranları, hem `/api/clinic/*` altındaki **REST API** uçları, hem de `/mcp` ucunda Streamable HTTP transport ve **HTTP Basic Auth** (veya aktif Cookie oturumu) ile çalışan **MCP sunucusu** (`ModelContextProtocol.AspNetCore`) birebir aynı servis katmanını kullanıyor.

Proje klasör yapısını şu şekilde tuttum:
- `Models/`: Veritabanı tablolarına karşılık gelen entity ve enum sınıfları
- `Data/`: `ApplicationDbContext`, EF Core migration dosyaları ve başlangıç verilerini kuran `DbInitializer`
- `Services/`: Randevu çakışma hesabı, durum geçişleri, aşı durumu hesaplama ve yetki/sahiplik kontrolleri
- `DTOs/` & `ViewModels/`: API veri transfer modelleri, `ServiceResult` yapısı ve form doğrulama modelleri
- `Controllers/` & `Controllers/Api/`: MVC controller sınıfları ve `ClinicApiController`
- `McpTools/`: `/mcp` ucunu koruyan `BasicAuthenticationHandler` ve yapay zeka araçlarını barındıran `ClinicMcpTools`
- `Views/` & `wwwroot/`: Bootstrap 5 ve açık mavi klinik temasıyla hazırladığım Razor arayüzleri

---

## 2. Roller ve İş Kuralları

Uygulamada üç temel rol ve veri izolasyonu (IDOR koruması) bulunuyor:

- **Müşteri (`Customer`):** Kayıt sayfasından üye olan kullanıcı otomatik olarak bu rolü alıyor. Kendi evcil hayvanlarını (tür, ırk, doğum tarihi, kilo ve opsiyonel fotoğrafla) ekleyip düzenleyebiliyor, aşı geçmişini görebiliyor ve uygun saat dilimlerine randevu alabiliyor. Adres çubuğundan `id` değiştirerek başka bir müşterinin hayvanına veya randevusuna erişemiyor (`403` / Erişim Engellendi).
- **Veteriner (`Veterinarian`):** Sadece kendisine atanmış randevuları ve bu randevulardaki hayvanların aşı kayıtlarını görebiliyor; başka hekimin hastasına erişemiyor. Bekleyen randevuları onaylayabiliyor veya reddedebiliyor, randevu zamanı geldiğinde muayene notu yazarak randevuyu tamamlayabiliyor.
- **Yönetici (`Admin`):** Klinik iletişim ve açılış/kapanış saatlerini, hizmetleri (süre ve ücret), veteriner hekim hesaplarını ve haftalık mesai saatlerini, tüm randevuları, REST API tabanlı rapor ekranını ve kayıp hayvan ilanlarını yönetiyor.

### Uyguladığım Temel İş Kuralları
- **Hizmet Süresi Dahil Randevu Çakışma Engeli:** Boş randevu slotlarını hesaplarken sadece başlangıç saatine değil, seçilen hizmetin süresine (`DurationMinutes`, örn. 20 dk aşı veya 90 dk kısırlaştırma) ve klinik/hekim mesai kesişimine baktım. Dolu veya geçmiş saatlere randevu alınmasını engelledim.
- **Randevu Durum Geçişleri:** Randevular `Pending` (Beklemede) olarak oluşur. Yalnızca `Pending -> Approved / Rejected` ve `Approved -> Completed / Rejected` geçişlerine izin verdim; ayrıca tarihi henüz gelmemiş ileri tarihli bir randevunun yanlışlıkla `Completed` yapılmasını kapattım.
- **Tek Merkezli Aşı Durum Rozetleri:** Sonraki doz tarihine göre aşı durumunu `PetService.GetVaccinationStatus` içinde tek yerde hesapladım: 30 günden fazla varsa `Güncel`, 30 gün ve altındaysa `Yaklaşıyor`, tarihi geçmişse `Gecikmiş`, sonraki doz girilmediyse `Planlanmadı` rozeti çıkıyor.
- **Kayıp İlanları (`LostPet`):** Üst menüdeki **Kayıp İlanları** sayfasını giriş yapmamış ziyaretçiler dahil herkesin okuyabileceği şekilde (`[AllowAnonymous]`) bıraktım. Yeni ilan açma, fotoğraf yükleme, düzenleme, silme ve `Aranıyor` / `Bulundu` durumunu değiştirme işlemlerini ise sadece `Admin` rolüne açtım.

---

## 3. Veritabanı Modeli (ER Diyagramı)

Veritabanını EF Core Code-First ile kurdum. `Clinic` altında hizmetler (`Service`) ve hekimler (`Veterinarian`) yer alıyor. Hekimlerin hangi hizmetleri verebildiğini çoka-çok (`VeterinarianServices` ara tablosu), çalışma gün ve saatlerini ise bire-çok (`VeterinarianAvailability`) ilişkiyle tuttum. Her `Veterinarian` kaydı giriş yapabilmesi için bire-bir `ApplicationUser` hesabına bağlı. Müşteriler (`ApplicationUser`) birden fazla `Pet` kaydedebiliyor; her hayvanın birden çok `VaccinationRecord` ve `Appointment` kaydı olabiliyor. Geçmiş randevusu bulunan hayvan, hizmet veya hekimlerin yanlışlıkla silinip veriyi bozmaması için `Appointment` bağlantılarında `DeleteBehavior.Restrict` kullandım. `LostPet` tablosunu ise kliniğin genel duyuru panosu olduğu için bağımsız tuttum.

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahibi"
    ApplicationUser ||--o| Veterinarian : "kullanici_hesabi"
    Clinic ||--o{ Service : "sunar"
    Clinic ||--o{ Veterinarian : "gorevlendirir"
    Veterinarian }o--o{ Service : "VeterinarianServices"
    Veterinarian ||--o{ VeterinarianAvailability : "calisma_saati"
    Pet ||--o{ VaccinationRecord : "asi_gecmisi"
    Pet ||--o{ Appointment : "randevu"
    Veterinarian ||--o{ Appointment : "muayene_eder"
    Service ||--o{ Appointment : "uygulanir"

    ApplicationUser {
        string Id PK
        string Email
        string FullName
        DateTime CreatedAt
    }

    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        TimeOnly OpeningTime
        TimeOnly ClosingTime
    }

    Service {
        int Id PK
        int ClinicId FK
        string Name
        string Description
        int DurationMinutes
        decimal Price
    }

    Veterinarian {
        int Id PK
        int ClinicId FK
        string UserId FK
        string FullName
        string Specialty
    }

    VeterinarianAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        TimeOnly StartTime
        TimeOnly EndTime
    }

    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        DateOnly BirthDate
        double WeightKg
        string PhotoUrl
    }

    VaccinationRecord {
        int Id PK
        int PetId FK
        string VaccineName
        DateOnly AdministeredDate
        DateOnly NextDoseDate
        string Notes
    }

    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        DateTime AppointmentDateTime
        int DurationMinutes
        decimal Price
        int Status
        string ExaminationNote
    }

    LostPet {
        int Id PK
        string Name
        string SpeciesAndBreed
        string AgeText
        string LastSeenLocation
        string DescriptionOrContact
        string PhotoPath
        int Status
        DateTime CreatedAt
    }
```

---

## 4. REST API Uçları ve Örnek İstek / Cevap

`Controllers/Api/ClinicApiController.cs` altında doğrudan Entity döndürmek yerine `DTOs/` klasöründeki DTO sınıflarını ve uygun HTTP durum kodlarını (`200`, `201`, `400`, `401`, `403`, `404`) kullandım. Ayrıca `/api/*` yollarına yetkisiz istek geldiğinde HTML login sayfasına `302` yönlendirmesi yapmaması, doğrudan `401`/`403` dönmesi için `Program.cs` içinde cookie event ayarı ekledim. Ön yüzde Admin menüsündeki **Raporlar (API)** sayfası bu uçları JavaScript `fetch` ile canlı olarak tüketiyor.

| Metot | Route | Yetki | Dönen DTO | Açıklama |
| :--- | :--- | :--- | :--- | :--- |
| `GET` | `/api/clinic/veterinarians?specialty=...` | Herkese Açık | `List<VeterinarianApiDto>` | Hekimleri, verdikleri hizmetleri ve mesai günlerini uzmanlık filtresiyle listeler. |
| `GET` | `/api/clinic/available-vets?serviceId=1&date=2026-12-21` | Herkese Açık | `List<AvailableVetApiDto>` | Seçilen tarihte ilgili hizmeti verebilen ve boş slotu bulunan hekimleri getirir. |
| `GET` | `/api/clinic/pets/{petId}/vaccinations` | `[Authorize]` | `PetVaccinationReportDto` | Hayvanın geçmiş ve yaklaşan aşılarını döner (yetkisiz erişimde `403 Forbidden`). |
| `GET` | `/api/clinic/reports/services?startDate=...&endDate=...` | `Admin` | `List<ServiceRevenueReportDto>` | Hizmet bazında toplam randevu, tamamlanan randevu ve ciro raporunu hesaplar. |
| `POST` | `/api/clinic/appointments` | `Customer` | `AppointmentSummaryDto` | `CreateAppointmentDto` ile yeni randevu oluşturur ve `201 Created` döner. |

### Örnek İstek ve JSON Yanıt (`GET /api/clinic/reports/services`)

**İstek:**
```http
GET /api/clinic/reports/services?startDate=2026-12-01&endDate=2026-12-31 HTTP/1.1
Host: localhost:5070
Accept: application/json
```

**Yanıt (`200 OK`):**
```json
[
  {
    "serviceId": 1,
    "serviceName": "Genel Muayene",
    "totalAppointments": 3,
    "completedAppointments": 2,
    "totalRevenue": 1500.00
  },
  {
    "serviceId": 2,
    "serviceName": "Aşı Uygulaması",
    "totalAppointments": 2,
    "completedAppointments": 1,
    "totalRevenue": 600.00
  }
]
```

---

## 5. MCP (Model Context Protocol) Araçları

Yapay zeka asistanlarının ve MCP Inspector'ın uygulamaya bağlanabilmesi için `Program.cs` içinde `/mcp` ucunu yayınladım ve `McpPolicy` ile koruma altına aldım. Dış istemcilerde tarayıcı çerezi bulunmadığı için `BasicAuthenticationHandler` yazdım; böylece istemci `Authorization: Basic <base64(email:sifre)>` başlığı gönderdiğinde Identity üzerinden kullanıcı ve rolü doğrulanıyor, her araç yalnızca o kullanıcının görmeye yetkili olduğu veriyi döndürüyor.

`McpTools/ClinicMcpTools.cs` içinde tanımladığım 6 araç:

| Araç Adı | Tür | Parametreler | İşlevi |
| :--- | :--- | :--- | :--- |
| `GetClinicInfoAndServices` | Okuma (`ReadOnly`) | *(yok)* | Kliniğin adres, telefon, çalışma saatleri ve hizmet/ücret listesini döner. |
| `GetVeterinarians` | Okuma (`ReadOnly`) | *(yok)* | Hekimleri uzmanlıkları, verdikleri hizmetler ve haftalık mesaileriyle listeler. |
| `GetAvailableAppointmentSlots` | Okuma (`ReadOnly`) | `veterinarianId`, `serviceId`, `date` (`yyyy-MM-dd`) | Seçilen hekim, hizmet ve gün için boş randevu saatlerini hesaplar. |
| `GetAppointmentsByDate` | Okuma (`ReadOnly`) | `date` (`yyyy-MM-dd`), `veterinarianId?` | Verilen tarihteki randevuları kullanıcının rolüne göre filtreleyerek getirir. |
| `GetPetVaccinationSummary` | Okuma (`ReadOnly`) | `petName` | Kullanıcının erişebildiği hayvanları isme göre bulup geçmiş ve yaklaşan aşılarını özetler. |
| `CreateAppointment` | **Yazma (`ReadOnly = false`)** | `petId`, `veterinarianId`, `serviceId`, `dateTime` (`yyyy-MM-dd HH:mm`) | Giriş yapan müşteri adına kendi hayvanı için `Pending` durumunda yeni randevu oluşturur; çakışma veya mesai hatası varsa nedenini açıklar. |

### MCP Ucuna Bağlanma ve Test

Uygulama çalışırken `/mcp` ucu Streamable HTTP transport ve HTTP Basic Auth ile dış istemcilerden çağrılabilir:

- **Transport:** Streamable HTTP
- **URL:** `http://localhost:5070/mcp`
- **Header:** `Authorization: Basic <base64(email:sifre)>` (örneğin müşteri hesabı `musteri@vetclinic.com:User123!`)

Başlık gönderilmezse ve tarayıcıda açık bir oturum da yoksa `/mcp` ucu `401 Unauthorized` döner. Testleri PowerShell üzerinden `Invoke-RestMethod` ile JSON-RPC (`tools/list` ve `tools/call`) istekleri göndererek doğruladım; aynı ayarlarla MCP Inspector (`npx @modelcontextprotocol/inspector`) üzerinden de bağlanılabilir.

### MCP İstemci Test Görüntüleri

**`GetPetVaccinationSummary` Araç Çağrısı (`tools/call` — Pamuk Aşı Özeti):**
![MCP Aşı Özeti Testi](docs/screenshots/mcp-test.png)

**MCP Araç Listesi (`tools/list` — `CreateAppointment` Dahil Kayıtlı Araçlar):**
![MCP Araç Listesi](docs/screenshots/mcp-create.png)

---

## 6. Kurulum ve Çalıştırma

Projede yerel SQLite veritabanı (`DataSource=app.db`) kullandığım için harici bir veritabanı sunucusu veya ek bağlantı ayarı gerekmez. Uygulama ilk kez ayağa kalktığında `DbInitializer` otomatik olarak migration'ları uygular, rolleri ve örnek kayıtları oluşturur.

```bash
cd VetClinicSystem
dotnet restore
dotnet build
dotnet run
```

Çalıştırdıktan sonra konsolda görünen adresten (varsayılan `http://localhost:5070` veya `https://localhost:7039`) uygulamaya erişebilirsiniz.

### Test Hesapları

*(Not: Aşağıdaki hesaplar geliştirme ve değerlendirme testi için `DbInitializer` tarafından yerel SQLite veritabanına eklenen örnek kullanıcılardır; ayrıca şartnamede istenen öğrenci numaralı yönetici hesabı da başlangıçta otomatik tanımlanır.)*

| Rol | Ad Soyad | E-posta | Şifre | Açıklama |
| :--- | :--- | :--- | :--- | :--- |
| **Admin** | Yunus Emre Kurnalı | `g231210033@sakarya.edu.tr` | `sau` | Şartnamede istenen öğrenci numaralı yönetici hesabı |
| **Admin** | Sistem Yöneticisi | `admin@vetclinic.com` | `Admin123!` | Klinik, hizmet, hekim, rapor ve kayıp ilanları yönetimi |
| **Veterinarian** | Yunus Emre Kurnalı | `dr.yunus@vetclinic.com` | `Vet123!` | İç Hastalıkları ve Aşılama (Pzt–Cum 09:00–17:00) |
| **Veterinarian** | Anıl Ege Işık | `dr.anil@vetclinic.com` | `Vet123!` | Cerrahi ve Ortopedi (Pzt–Cum 10:00–18:00) |
| **Customer** | Ahmet Demir | `musteri@vetclinic.com` | `User123!` | Örnek hayvan (`Pamuk`) ve aşı kaydı tanımlı müşteri |

---

## 7. Uygulama Ekran Görüntüleri

### Ana Sayfa (Ziyaretçi Karşılama Ekranı)
![Ana Sayfa](docs/screenshots/anasayfa.png)

### Kayıp İlanları — Ziyaretçi (Herkese Açık) Görünümü
![Kayıp İlanları Misafir Görünümü](docs/screenshots/kayip-misafir.png)

### Kayıp İlanları — Admin Yönetim Görünümü
![Kayıp İlanları Admin Görünümü](docs/screenshots/kayip-admin.png)

### Yönetici (Admin) Kontrol Paneli
![Admin Paneli](docs/screenshots/admin-panel.png)

### REST API Tabanlı Raporlar ve Müsaitlik Sorgulama
![REST API Raporları](docs/screenshots/api-rapor.png)

### Veteriner Hekim Kontrol Paneli
![Veteriner Paneli](docs/screenshots/vet-panel.png)

### Müşteri (Hayvan Sahibi) Kontrol Paneli
![Müşteri Paneli](docs/screenshots/musteri-panel.png)
