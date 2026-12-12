# PatiCore - Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası:** G231210023
* **Adı Soyadı:** Elif Avcu
* **Ders Grubu:** 2A
* **GitHub Bağlantısı:** https://github.com/elifavcu0/pati-core

---

## İçindekiler

1. [Proje Hakkında](#1-proje-hakkında)
2. [Kullanılan Teknolojiler](#2-kullanılan-teknolojiler)
3. [Proje Yapısı](#3-proje-yapısı)
4. [Roller ve Yetkilendirme](#4-roller-ve-yetkilendirme)
5. [Özellikler](#5-özellikler)
6. [Veritabanı Modeli (ER Diyagramı)](#6-veritabanı-modeli-er-diyagramı)
7. [Randevu Kuralları](#7-randevu-kuralları)
8. [Ekran Görüntüleri](#8-ekran-görüntüleri)
9. [REST API](#9-rest-api)
10. [MCP Sunucusu](#10-mcp-sunucusu)
11. [Kurulum](#11-kurulum)
12. [Test Hesapları](#12-test-hesapları)

---

## 1. Proje Hakkında

PatiCore, veteriner klinikleri için hazırlanmış bir randevu ve hasta takip sistemidir. Proje ASP.NET Core MVC (.NET 10) ve PostgreSQL ile geliştirildi.

Sistemde üç tür kullanıcı vardır:

* **Hayvan sahibi (Üye):** Üye olur, evcil hayvanlarını ve aşılarını kaydeder, randevu alır.
* **Veteriner:** Kendi randevularını onaylar veya reddeder. Muayeneden sonra not girer.
* **Admin:** Klinikleri, hizmetleri ve hekimleri yönetir. Tüm randevuları ve raporları görür.

Projede ayrıca bir REST API ve bir MCP sunucusu vardır. MCP sunucusu sayesinde bir yapay zekâ asistanı uygulamaya bağlanabilir. Örneğin kullanıcı asistana "Mila'nın bir sonraki aşısı ne zaman?" diye sorar, asistan cevabı PatiCore'dan alır.

---

## 2. Kullanılan Teknolojiler

| Alan | Teknoloji |
|---|---|
| Web | ASP.NET Core MVC (.NET 10), C# |
| Veritabanı | PostgreSQL |
| ORM | Entity Framework Core (Code First, Migration), LINQ |
| Kullanıcı ve rol | ASP.NET Core Identity |
| Yapay zekâ | ModelContextProtocol.AspNetCore (MCP C# SDK) |
| Ön yüz | Razor, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery |
| Doğrulama | Sunucu tarafında Data Annotations, istemci tarafında jQuery Validation |

---

## 3. Proje Yapısı

Tüm iş kuralları tek bir dosyada yazıldı: `Services/PatiCoreService.cs`. MVC sayfaları, REST API ve MCP araçları bu servisi ortak kullanır. Bu yüzden bir kural değişince üç tarafta da aynı şekilde çalışır.

```mermaid
flowchart LR
    U[Tarayıcı<br/>MVC Sayfaları] --> C[Controllers]
    A[REST İstemcisi] --> API[PatiApiController]
    AI[Yapay Zekâ Asistanı] -->|Bearer token| MCP[PatiCoreMcpTools]
    C --> S[PatiCoreService<br/>İş Kuralları]
    API --> S
    MCP --> S
    S --> DB[(PostgreSQL)]
```

```
PatiCore/
├── Controllers/        # MVC controller'ları
│   └── Api/            # REST API
├── Data/               # DbContext ve başlangıç verileri
├── Mcp/                # MCP araçları ve token doğrulama
├── Migrations/         # EF Core migration dosyaları
├── Models/
│   ├── Entitites/      # Veritabanı tabloları
│   ├── DTOs/           # API'nin döndürdüğü sınıflar
│   └── ViewModels/     # Form modelleri
├── Services/           # Ortak iş katmanı
├── Views/              # Razor sayfaları
└── wwwroot/            # CSS, JS, yüklenen fotoğraflar
```

---

## 4. Roller ve Yetkilendirme

Sistemde üç rol vardır. Roller ve Admin hesabı uygulama ilk açıldığında otomatik oluşur. Kayıt sayfasından üye olan herkes "Uye" rolünü alır.

| Rol | Neler yapabilir? |
|---|---|
| **Admin** | Admin paneli, klinik / hizmet / veteriner işlemleri, müsaitlik saatleri, tüm randevuları onaylama, raporlar |
| **Veteriner** | Sadece kendi randevularını görür. Onaylar, reddeder, muayene notu girer. |
| **Uye** | Kendi hayvanları, aşıları ve randevuları. MCP token oluşturma. |

**Başkasının verisini görme engeli:** Üye sadece kendi kayıtlarını görebilir. Adres çubuğunda id değiştirse bile (örneğin `/Pets/Details/5`) başka birinin hayvanını açamaz. Veteriner de sadece kendi randevularında işlem yapabilir. Bu kural REST API ve MCP için de geçerlidir.

---

## 5. Özellikler

**Klinik ve hizmetler**
* Birden fazla klinik eklenebilir. Her kliniğin adresi, telefonu ve çalışma saatleri vardır.
* Her kliniğin hizmetleri süre ve ücretleriyle tanımlanır. Örnek: muayene, aşı, kısırlaştırma, diş temizliği, tıraş.

**Veteriner hekimler**
* Admin yeni hekim eklerken hekim için bir giriş hesabı da açılır.
* Hekimin uzmanlık alanı ve verdiği hizmetler seçilir.
* Hekimin hangi gün hangi saatlerde çalıştığı girilir.

**Evcil hayvanlar ve aşılar**
* Kullanıcı kayıt olabilir ve giriş yapabilir.
* Bir üye birden fazla evcil hayvan ekleyebilir. Tür, ırk, doğum tarihi, kilo ve isteğe bağlı fotoğraf tutulur.
* Her hayvanın aşıları kaydedilir: aşı adı, yapıldığı tarih, sonraki doz tarihi.

**Randevu**
* Üye hayvanını, hizmeti ve hekimi seçer. Sistem o gün için boş saatleri gösterir.
* Randevu önce "Bekliyor" durumunda oluşur. Admin veya ilgili veteriner onaylar ya da reddeder.
* Hekim muayene notu girince randevu "Tamamlandı" olur.
* Üye bekleyen randevusunu düzenleyebilir veya iptal edebilir.
* Randevu alındığı andaki süre ve ücret kaydedilir. Hizmet fiyatı sonra değişse bile eski randevu etkilenmez.

**Rapor**
* Admin, hizmet türüne göre randevu sayısını ve ciroyu görebilir.

**Doğrulama**
* Formlar hem sunucu tarafında hem tarayıcı tarafında kontrol edilir.

---

## 6. Veritabanı Modeli (ER Diyagramı)

Veritabanı Code First yöntemiyle oluşturuldu. Kullanıcı tabloları ASP.NET Core Identity'den gelir. Diyagramda bunlardan sadece kullanıcı tablosu (ApplicationUser) gösterildi.

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahibidir"
    ApplicationUser |o--o| Veterinarian : "hesabı"
    Clinic ||--o{ Service : "sunar"
    Clinic ||--o{ Veterinarian : "çalıştırır"
    Veterinarian ||--o{ VeterinarianService : ""
    Service ||--o{ VeterinarianService : ""
    Veterinarian ||--o{ VeterinarianAvailability : "müsaitlik"
    Pet ||--o{ Vaccination : "aşı kaydı"
    Pet ||--o{ Appointment : ""
    Veterinarian ||--o{ Appointment : ""
    Service ||--o{ Appointment : ""

    ApplicationUser {
        string Id PK
        string FullName
        string Email
        string PhoneNumber
    }
    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        time OpeningTime
        time ClosingTime
    }
    Service {
        int Id PK
        string Name
        string Description
        int DurationMinutes
        decimal Price
        int ClinicId FK
    }
    Veterinarian {
        int Id PK
        string FullName
        string Specialization
        string Bio
        int ClinicId FK
        string UserId FK
    }
    VeterinarianService {
        int VeterinarianId PK, FK
        int ServiceId PK, FK
    }
    VeterinarianAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
        bool IsAvailable
    }
    Pet {
        int Id PK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal Weight
        string PhotoUrl
        string OwnerId FK
    }
    Vaccination {
        int Id PK
        string VaccineName
        date AdministeredDate
        date NextDueDate
        string Notes
        int PetId FK
    }
    Appointment {
        int Id PK
        datetime AppointmentDateTime
        int DurationMinutes
        decimal Price
        int Status
        string ExaminationNote
        datetime CreatedAt
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
    }
```

**İlişkiler**

| İlişki | Tür | Açıklama |
|---|---|---|
| Kullanıcı → Evcil hayvan | 1 - N | Bir üyenin birden fazla hayvanı olabilir. |
| Kullanıcı ↔ Veteriner | 1 - 1 | Hekimin giriş hesabıdır. Hesap silinirse hekim kaydı kalır. |
| Klinik → Hizmet / Veteriner | 1 - N | Hizmetler ve hekimler bir kliniğe bağlıdır. |
| Veteriner ↔ Hizmet | N - N | `VeterinarianService` ara tablosuyla bağlanır. |
| Veteriner → Müsaitlik | 1 - N | Her gün için çalışma saatleri. |
| Evcil hayvan → Aşı | 1 - N | Aşı geçmişi ve sonraki doz tarihi. |
| Hayvan / Veteriner / Hizmet → Randevu | 1 - N | Randevusu olan kayıt silinemez. Böylece geçmiş randevular kaybolmaz. |

Randevu durumları: Bekliyor, Onaylandı, Reddedildi, Tamamlandı, İptal Edildi.

---

## 7. Randevu Kuralları

Randevu alınırken şu kontroller yapılır. Bir kural sağlanmazsa randevu oluşmaz ve kullanıcıya nedeni söylenir.

1. Seçilen hayvan giriş yapan üyeye ait olmalı.
2. Hekim ve hizmet aynı klinikte olmalı. Hekim o hizmeti veriyor olmalı.
3. Geçmiş bir tarihe randevu alınamaz.
4. Hekim o gün çalışıyor olmalı. Randevu, hizmet süresiyle birlikte hekimin çalışma saatine sığmalı.
5. Randevu, hekimin başka bir randevusuyla çakışmamalı. Çakışma hesabında hizmet süresi de dikkate alınır.

Örnek uyarı:
> Seçilen saat aralığı (10:00 - 11:30), hekimin 10:30 - 11:00 saatlerindeki mevcut randevusu ile çakışmaktadır.

Boş saatler de aynı kurallarla, 30 dakikalık aralıklarla hesaplanır.

---

## 8. Ekran Görüntüleri

### Ana Sayfa
[BURAYA ANA SAYFAYA AİT EKRAN RESMİNİ KOY]

### Kayıt Ol ve Giriş Yap
[BURAYA KAYIT OL / GİRİŞ YAP SAYFASINA AİT EKRAN RESMİNİ KOY]

### Admin Paneli
[BURAYA ADMİN PANELİNE AİT EKRAN RESMİNİ KOY]

### Klinikler
[BURAYA KLİNİK LİSTESİ SAYFASINA AİT EKRAN RESMİNİ KOY]

### Hizmetler
[BURAYA HİZMETLER SAYFASINA AİT EKRAN RESMİNİ KOY]

### Veteriner Hekimler
[BURAYA VETERİNER HEKİM LİSTESİNE AİT EKRAN RESMİNİ KOY]

### Hekim Müsaitlik Saatleri
[BURAYA HEKİM MÜSAİTLİK SAATLERİ SAYFASINA AİT EKRAN RESMİNİ KOY]

### Evcil Hayvanlarım
[BURAYA EVCİL HAYVANLARIM SAYFASINA AİT EKRAN RESMİNİ KOY]

### Evcil Hayvan Detayı
[BURAYA EVCİL HAYVAN DETAY SAYFASINA AİT EKRAN RESMİNİ KOY]

### Aşı Takvimi
[BURAYA AŞI TAKVİMİ SAYFASINA AİT EKRAN RESMİNİ KOY]

### Randevu Oluşturma
[BURAYA RANDEVU OLUŞTURMA SAYFASINA (BOŞ SAATLERİN GÖRÜNDÜĞÜ) AİT EKRAN RESMİNİ KOY]

### Çakışma Uyarısı
[BURAYA RANDEVU ÇAKIŞMA UYARISINA AİT EKRAN RESMİNİ KOY]

### Randevularım
[BURAYA ÜYENİN RANDEVULARIM SAYFASINA AİT EKRAN RESMİNİ KOY]

### Hekim Paneli (Onay / Red)
[BURAYA HEKİM PANELİNE (ONAYLA / REDDET BUTONLARI) AİT EKRAN RESMİNİ KOY]

### Muayene Notu
[BURAYA MUAYENE NOTU GİRME SAYFASINA AİT EKRAN RESMİNİ KOY]

### Raporlar
[BURAYA RAPORLAR (HİZMETE GÖRE CİRO) SAYFASINA AİT EKRAN RESMİNİ KOY]

### Yetkisiz Erişim
[BURAYA BAŞKA ÜYENİN KAYDINA ERİŞMEYE ÇALIŞINCA ÇIKAN SAYFAYA AİT EKRAN RESMİNİ KOY]

---

## 9. REST API

API uçları `Controllers/Api/PatiApiController.cs` dosyasındadır ve `/api` ile başlar.

* Veriler LINQ sorgularıyla filtrelenir.
* API, veritabanı sınıflarını değil DTO sınıflarını döndürür.
* Doğru HTTP durum kodları kullanılır (200, 201, 400, 404 vb.).

| Metot | Uç | Kim kullanabilir? | Ne yapar? |
|---|---|---|---|
| GET | `/api/veterinarians?clinicId=&specialization=` | Herkes | Hekimleri listeler. Kliniğe ve uzmanlığa göre filtrelenebilir. |
| GET | `/api/appointments/available?serviceId=&date=` | Herkes | Seçilen gün ve hizmet için uygun hekimleri ve boş saatleri getirir. |
| GET | `/api/pets/{petId}/vaccinations` | Giriş yapan kullanıcı | Hayvanın geçmiş ve yaklaşan aşılarını getirir. Üye sadece kendi hayvanını görür. |
| GET | `/api/reports/service-revenue?clinicId=` | Admin | Hizmete göre randevu sayısı ve ciro raporu. |
| POST | `/api/appointments` | Uye | "Bekliyor" durumunda randevu oluşturur. |

| Durum kodu | Ne zaman döner? |
|---|---|
| `200 OK` | İstek başarılı |
| `201 Created` | Randevu oluşturuldu |
| `400 Bad Request` | Hatalı bilgi veya randevu çakışması |
| `401 / 403` | Giriş yapılmamış veya yetki yok |
| `404 Not Found` | Kayıt bulunamadı veya kullanıcıya ait değil |

### Örnek 1: Boş saatleri getirme

**İstek**
```http
GET /api/appointments/available?serviceId=1&date=2026-12-15
```

**Cevap: `200 OK`**
```json
[
  {
    "veterinarianId": 1,
    "veterinarianName": "Veteriner Hekim Ahmet Yılmaz",
    "specialization": "Küçük Hayvan Hekimliği ve Cerrahi",
    "clinicName": "SAÜ Veteriner Kliniği",
    "date": "2026-12-15",
    "startTime": "09:00:00",
    "endTime": "09:30:00",
    "startDateTime": "2026-12-15T09:00:00"
  },
  {
    "veterinarianId": 1,
    "veterinarianName": "Veteriner Hekim Ahmet Yılmaz",
    "specialization": "Küçük Hayvan Hekimliği ve Cerrahi",
    "clinicName": "SAÜ Veteriner Kliniği",
    "date": "2026-12-15",
    "startTime": "09:30:00",
    "endTime": "10:00:00",
    "startDateTime": "2026-12-15T09:30:00"
  }
]
```

Olmayan bir hizmet istenirse cevap `404 Not Found` olur:
```json
{ "message": "ID=99 olan hizmet bulunamadı." }
```

[BURAYA BOŞ SAATLER API İSTEĞİNE (TARAYICI VEYA POSTMAN) AİT EKRAN RESMİNİ KOY]

### Örnek 2: Randevu oluşturma

**İstek** (Uye hesabıyla giriş yapılmış olmalı)
```http
POST /api/appointments
Content-Type: application/json

{
  "petId": 1,
  "veterinarianId": 1,
  "serviceId": 1,
  "appointmentDateTime": "2026-12-15T10:00:00"
}
```

**Cevap: `201 Created`**
```json
{
  "id": 7,
  "petId": 1,
  "veterinarianId": 1,
  "serviceId": 1,
  "appointmentDateTime": "2026-12-15T10:00:00",
  "durationMinutes": 30,
  "price": 500.00,
  "status": "Pending"
}
```

Aynı saate ikinci randevu istenirse cevap `400 Bad Request` olur:
```json
{ "message": "Seçilen saat aralığı (10:00 - 10:30), hekimin 10:00 - 10:30 saatlerindeki mevcut randevusu ile çakışmaktadır." }
```

### Örnek 3: Aşı geçmişi

**İstek**
```http
GET /api/pets/1/vaccinations
```

**Cevap: `200 OK`**
```json
{
  "petId": 1,
  "petName": "Mila",
  "species": "Kedi",
  "breed": "Tekir",
  "pastVaccinations": [
    { "id": 1, "vaccineName": "Kuduz Aşısı", "administeredDate": "2026-04-11", "nextDueDate": "2027-04-11", "status": "Uygulandı" },
    { "id": 2, "vaccineName": "Karma Aşı", "administeredDate": "2026-01-11", "nextDueDate": "2026-12-31", "status": "Uygulandı" }
  ],
  "upcomingVaccinations": [
    { "id": 2, "vaccineName": "Karma Aşı", "nextDueDate": "2026-12-31", "status": "Yaklaşıyor (30 gün içinde)" },
    { "id": 1, "vaccineName": "Kuduz Aşısı", "nextDueDate": "2027-04-11", "status": "Planlandı" }
  ]
}
```

[BURAYA AŞI GEÇMİŞİ API İSTEĞİNE AİT EKRAN RESMİNİ KOY]

---

## 10. MCP Sunucusu

Uygulamada bir MCP (Model Context Protocol) sunucusu vardır. Bu sunucu sayesinde Claude Desktop, VS Code veya MCP Inspector gibi bir yapay zekâ istemcisi uygulamanın araçlarını kullanabilir. Sunucunun adresi `/mcp`'dir.

```csharp
builder.Services.AddMcpServer().WithHttpTransport().WithToolsFromAssembly();
app.MapMcp("/mcp").RequireAuthorization("McpPolicy");
```

### Araçlar

| Araç | Parametreler | Türü | Ne yapar? |
|---|---|---|---|
| `hizmetleri_listele` | `klinikId` (isteğe bağlı) | Okuma | Hizmetleri, sürelerini ve ücretlerini listeler. |
| `uygun_saatler` | `hizmetId`, `tarih` | Okuma | O gün boş olan hekimleri ve saatleri listeler. |
| `asi_takvimi` | `hayvanAdi` | Okuma | Hayvanın geçmiş ve yaklaşan aşılarını getirir. |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarihSaat` | **Yazma** | "Bekliyor" durumunda randevu oluşturur. Çakışma varsa nedenini söyler. |

Araçlar `Mcp/PatiCoreMcpTools.cs` dosyasındadır. MVC sayfaları ve REST API ile aynı servisi (`PatiCoreService`) kullanırlar. Yani randevu kuralları tek bir yerde yazılıdır.

### Yetkilendirme

* `/mcp` adresi korumalıdır. Token olmadan istek atılırsa `401` hatası döner.
* Üye, sitedeki **MCP Bağlantısı** sayfasından 24 saat geçerli bir token oluşturur.
* Token şifrelidir ve içinde kullanıcının kimliği ile son geçerlilik tarihi vardır.
* Araçlar sadece token sahibinin verisini döndürür. Başka bir üyenin hayvanının adı yazılsa bile sonuç gelmez.

[BURAYA MCP BAĞLANTISI (TOKEN OLUŞTURMA) SAYFASINA AİT EKRAN RESMİNİ KOY]

### MCP Inspector ile test

1. Uygulamayı çalıştır ve üye hesabıyla giriş yap.
2. **MCP Bağlantısı** sayfasından token oluştur.
3. MCP Inspector'ı aç:
   ```bash
   npx @modelcontextprotocol/inspector
   ```
4. Transport Type olarak **Streamable HTTP** seç. URL: `https://localhost:7213/mcp`
5. Header olarak `Authorization: Bearer <token>` ekle ve **Connect**'e bas.
6. **Tools → List Tools** ile araçları gör ve çalıştır.

### Claude Desktop ayarı (örnek)

```json
{
  "mcpServers": {
    "paticore": {
      "command": "npx",
      "args": [
        "mcp-remote",
        "https://localhost:7213/mcp",
        "--header",
        "Authorization: Bearer <TOKEN>"
      ]
    }
  }
}
```

### Örnek araç çağrıları

`asi_takvimi` aracı, `{ "hayvanAdi": "Mila" }` ile çağrıldığında:

```json
{
  "PetId": 1,
  "PetName": "Mila",
  "Species": "Kedi",
  "Breed": "Tekir",
  "UpcomingVaccinations": [
    { "VaccineName": "Karma Aşı", "NextDueDate": "2026-12-31", "Status": "Yaklaşıyor (30 gün içinde)" }
  ]
}
```

`randevu_olustur` aracı, `{ "hayvanAdi": "Mila", "hizmetId": 1, "veterinerId": 1, "tarihSaat": "2026-12-15 10:00" }` ile çağrıldığında:

```json
{
  "Basarili": true,
  "Mesaj": "Randevu talebiniz oluşturuldu ve veteriner hekim onayına gönderildi.",
  "RandevuId": 8,
  "HayvanAdi": "Mila",
  "TarihSaat": "2026-12-15 10:00",
  "SureDakika": 30,
  "Ucret": 500.00,
  "Durum": "Pending"
}
```

### MCP istemcisinden çağrı ekran görüntüleri

[BURAYA MCP INSPECTOR'DA ARAÇ LİSTESİNE (TOOLS) AİT EKRAN RESMİNİ KOY]

[BURAYA MCP INSPECTOR'DA UYGUN_SAATLER ARACININ ÇAĞRILMASINA AİT EKRAN RESMİNİ KOY]

[BURAYA MCP INSPECTOR'DA ASI_TAKVIMI ARACININ ÇAĞRILMASINA AİT EKRAN RESMİNİ KOY]

[BURAYA MCP INSPECTOR'DA RANDEVU_OLUSTUR ARACININ ÇAĞRILMASINA AİT EKRAN RESMİNİ KOY]

[BURAYA MCP İLE OLUŞAN RANDEVUNUN HEKİM PANELİNDE "BEKLİYOR" OLARAK GÖRÜNMESİNE AİT EKRAN RESMİNİ KOY]

---

## 11. Kurulum

**Gerekenler:** .NET 10 SDK ve PostgreSQL

1. Projeyi indir:
   ```bash
   git clone https://github.com/elifavcu0/pati-core.git
   cd pati-core/PatiCore
   ```
2. Veritabanı bağlantısını User Secrets ile gir. Böylece parola GitHub'a yüklenmez:
   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=PatiCoreDb;Username=postgres;Password=<parolanız>"
   ```
3. Uygulamayı çalıştır:
   ```bash
   dotnet run --launch-profile https
   ```
   İlk açılışta veritabanı tabloları otomatik oluşur. Roller, Admin hesabı ve örnek veriler de otomatik eklenir.
4. Tarayıcıda `https://localhost:7213` adresini aç.

---

## 12. Test Hesapları

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | `g231210023@sakarya.edu.tr` | `sau` |
| Veteriner (Ahmet Yılmaz) | `ahmet@gmail.com` | `vet123` |
| Veteriner (Zeynep Kaya) | `elifabeth07@gmail.com` | `vet123` |
| Üye (hayvanı: Mila) | `elifavcuu07@gmail.com` | `uye123` |

Yeni üye hesabı **Kayıt Ol** sayfasından da açılabilir.
