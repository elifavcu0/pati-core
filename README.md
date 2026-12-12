# PatiCore - Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** G231210023
- **Adı Soyadı:** Elif Avcu
- **Ders Grubu:** 2A
- **GitHub Bağlantısı:** https://github.com/elifavcu0/pati-core
- **Demo Link:** https://paticore.com.tr/

## 1. Proje Hakkında

PatiCore, veteriner klinikleri için hazırlanmış bir randevu ve hasta takip sistemidir. Proje ASP.NET Core MVC (.NET 10) ve SQL Server ile geliştirildi.

Sistemde üç tür kullanıcı vardır:

- **Hayvan sahibi (Üye):** Üye olur, evcil hayvanlarını ve aşılarını kaydeder, randevu alır.
- **Veteriner:** Kendi randevularını onaylar veya reddeder. Muayeneden sonra not girer.
- **Admin:** Klinikleri, hizmetleri ve hekimleri yönetir. Tüm randevuları ve raporları görür.

Projede ayrıca bir REST API ve bir MCP sunucusu vardır. MCP sunucusu sayesinde bir yapay zeka asistanı uygulamaya bağlanabilir. Örneğin kullanıcı asistana "Mila'nın bir sonraki aşısı ne zaman?" diye sorar, asistan cevabı PatiCore'dan alır.

---

## 2. Kullanılan Teknolojiler

| Alan             | Teknoloji                                                              |
| ---------------- | ---------------------------------------------------------------------- |
| Web              | ASP.NET Core MVC (.NET 10), C#                                         |
| Veritabanı       | SQL Server                                                             |
| ORM              | Entity Framework Core (Code First, Migration), LINQ                    |
| Kullanıcı ve rol | ASP.NET Core Identity                                                  |
| Yapay zeka       | ModelContextProtocol.AspNetCore (MCP C# SDK)                           |
| Ön yüz           | Razor, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery                    |
| Doğrulama        | Sunucu tarafında Data Annotations, istemci tarafında jQuery Validation |

---

## 3. Proje Yapısı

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

| Rol           | Neler yapabilir?                                                                                            |
| ------------- | ----------------------------------------------------------------------------------------------------------- |
| **Admin**     | Admin paneli, klinik / hizmet / veteriner işlemleri, müsaitlik saatleri, tüm randevuları onaylama, raporlar |
| **Veteriner** | Sadece kendi randevularını görür. Onaylar, reddeder, muayene notu girer.                                    |
| **Uye**       | Kendi hayvanları, aşıları ve randevuları. MCP token oluşturma.                                              |

**Başkasının verisini görme engeli:** Üye sadece kendi kayıtlarını görebilir. Adres çubuğunda id değiştirse bile başka birinin hayvanını açamaz. Veteriner de sadece kendi randevularında işlem yapabilir. Bu kural REST API ve MCP için de geçerlidir.

---

## 5. Özellikler

**Klinik ve hizmetler**

- Birden fazla klinik eklenebilir. Her kliniğin adresi, telefonu ve çalışma saatleri vardır.
- Her kliniğin hizmetleri süre ve ücretleriyle tanımlanır. Örnek: muayene, aşı, kısırlaştırma, diş temizliği, tıraş.

**Veteriner hekimler**

- Admin yeni hekim eklerken hekim için bir giriş hesabı da açılır.
- Hekimin uzmanlık alanı ve verdiği hizmetler seçilir.
- Hekimin hangi gün hangi saatlerde çalıştığı girilir.

**Evcil hayvanlar ve aşılar**

- Kullanıcı kayıt olabilir ve giriş yapabilir.
- Bir üye birden fazla evcil hayvan ekleyebilir. Tür, ırk, doğum tarihi, kilo ve isteğe bağlı fotoğraf tutulur.
- Her hayvanın aşıları kaydedilir: aşı adı, yapıldığı tarih, sonraki doz tarihi.

**Randevu**

- Üye hayvanını, hizmeti ve hekimi seçer. Sistem o gün için boş saatleri gösterir.
- Randevu önce "Bekliyor" durumunda oluşur. Admin veya ilgili veteriner onaylar ya da reddeder.
- Hekim muayene notu girince randevu "Tamamlandı" olur.
- Üye bekleyen randevusunu düzenleyebilir veya iptal edebilir.
- Randevu alındığı andaki süre ve ücret kaydedilir. Hizmet fiyatı sonra değişse bile eski randevu etkilenmez.

**Rapor**

- Admin, hizmet türüne göre randevu sayısını ve ciroyu görebilir.

**Doğrulama**

- Formlar hem sunucu tarafında hem tarayıcı tarafında kontrol edilir.

---

## 6. Veritabanı Modeli (ER Diyagramı)

Veritabanı Code First yöntemiyle oluşturuldu. Kullanıcı tabloları ASP.NET Core Identity'den gelir. Diyagramda bunlardan sadece kullanıcı tablosu (ApplicationUser) gösterildi.

![ER DİYAGRAMI](docs/PatiCore-ER.jpg)

---

**İlişkiler**

| İlişki                                | Tür   | Açıklama                                                             |
| ------------------------------------- | ----- | -------------------------------------------------------------------- |
| Kullanıcı → Evcil hayvan              | 1 - N | Bir üyenin birden fazla hayvanı olabilir.                            |
| Kullanıcı ↔ Veteriner                 | 1 - 1 | Hekimin giriş hesabıdır. Hesap silinirse hekim kaydı kalır.          |
| Klinik → Hizmet / Veteriner           | 1 - N | Hizmetler ve hekimler bir kliniğe bağlıdır.                          |
| Veteriner ↔ Hizmet                    | N - N | `VeterinarianService` ara tablosuyla bağlanır.                       |
| Veteriner → Müsaitlik                 | 1 - N | Her gün için çalışma saatleri.                                       |
| Evcil hayvan → Aşı                    | 1 - N | Aşı geçmişi ve sonraki doz tarihi.                                   |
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

---

## 8. Ekran Görüntüleri

### Ana Sayfa

![Ana Sayfa](docs/screenshots/anasayfa.png)

### Kayıt Ol ve Giriş Yap

![Kayıt Ol](docs/screenshots/kayit-olma-ekrani.png) ![Giriş Yap](docs/screenshots/giris-yapma-ekrani.png)

### Admin Paneli

![Admin Paneli](docs/screenshots/admin-paneli.png)

### Klinikler

![Klinikler](docs/screenshots/klinikler.png)

### Hizmetler

![Hizmetler](docs/screenshots/hizmetler.png)

### Veteriner Hekimler

![Veterinerler](docs/screenshots/veterinerler.png)

### Hekim Müsaitlik Saatleri

![Veteriner Müsaitlik Saatleri](docs/screenshots/vet-musaitlik-saatleri.png)

### Aşı Takvimi

![Aşı Takvimi](docs/screenshots/asi-takvimi.png)

### Randevu Oluşturma

![Randevu Oluşturma](docs/screenshots/randevu-alma-ekrani.png)

### Randevularım

![Randevularım](docs/screenshots/randevularim-sayfasi.png)

### Hekim Paneli (Onay / Red)

![Hekim Paneli](docs/screenshots/hekim-paneli.png)

### Raporlar

![Raporlar](docs/screenshots/raporlar.png)

---

## 9. REST API

API uçları `Controllers/Api/PatiApiController.cs` dosyasındadır ve `/api` ile başlar.

- Veriler LINQ sorgularıyla filtrelenir.
- API, veritabanı sınıflarını değil DTO sınıflarını döndürür.
- Doğru HTTP durum kodları kullanılır.

| Metot | Uç                                             | Kim kullanabilir?     | Ne yapar?                                                                        |
| ----- | ---------------------------------------------- | --------------------- | -------------------------------------------------------------------------------- |
| GET   | `/api/veterinarians?clinicId=&specialization=` | Herkes                | Hekimleri listeler. Kliniğe ve uzmanlığa göre filtrelenebilir.                   |
| GET   | `/api/appointments/available?serviceId=&date=` | Herkes                | Seçilen gün ve hizmet için uygun hekimleri ve boş saatleri getirir.              |
| GET   | `/api/pets/{petId}/vaccinations`               | Giriş yapan kullanıcı | Hayvanın geçmiş ve yaklaşan aşılarını getirir. Üye sadece kendi hayvanını görür. |
| GET   | `/api/reports/service-revenue?clinicId=`       | Admin                 | Hizmete göre randevu sayısı ve ciro raporu.                                      |
| POST  | `/api/appointments`                            | Uye                   | "Bekliyor" durumunda randevu oluşturur.                                          |

### Örnek 1: Randevu oluşturma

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
  "price": 500.0,
  "status": "Pending"
}
```

Aynı saate ikinci randevu istenirse cevap `400 Bad Request` olur:

```json
{
  "message": "Seçilen saat aralığı (10:00 - 10:30), hekimin 10:00 - 10:30 saatlerindeki mevcut randevusu ile çakışmaktadır."
}
```

### Örnek 2: Aşı geçmişi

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
    {
      "id": 1,
      "vaccineName": "Kuduz Aşısı",
      "administeredDate": "2026-04-11",
      "nextDueDate": "2027-04-11",
      "status": "Uygulandı"
    },
    {
      "id": 2,
      "vaccineName": "Karma Aşı",
      "administeredDate": "2026-01-11",
      "nextDueDate": "2026-12-31",
      "status": "Uygulandı"
    }
  ],
  "upcomingVaccinations": [
    {
      "id": 2,
      "vaccineName": "Karma Aşı",
      "nextDueDate": "2026-12-31",
      "status": "Yaklaşıyor (30 gün içinde)"
    },
    {
      "id": 1,
      "vaccineName": "Kuduz Aşısı",
      "nextDueDate": "2027-04-11",
      "status": "Planlandı"
    }
  ]
}
```

![Aşı Geçmişi](docs/screenshots//asi-gecmisi-api.png)

---

## 10. MCP Sunucusu

Uygulamada bir MCP sunucusu vardır. Bu sunucu sayesinde Claude Desktop, VS Code veya MCP Inspector gibi bir yapay zeka istemcisi uygulamanın araçlarını kullanabilir. Sunucunun adresi `/mcp`'dir.

```csharp
builder.Services.AddMcpServer().WithHttpTransport().WithToolsFromAssembly();
app.MapMcp("/mcp").RequireAuthorization("McpPolicy");
```

### Araçlar

| Araç                 | Parametreler                                        | Türü      | Ne yapar?                                                              |
| -------------------- | --------------------------------------------------- | --------- | ---------------------------------------------------------------------- |
| `hizmetleri_listele` | `klinikId` (isteğe bağlı)                           | Okuma     | Hizmetleri, sürelerini ve ücretlerini listeler.                        |
| `uygun_saatler`      | `hizmetId`, `tarih`                                 | Okuma     | O gün boş olan hekimleri ve saatleri listeler.                         |
| `asi_takvimi`        | `hayvanAdi`                                         | Okuma     | Hayvanın geçmiş ve yaklaşan aşılarını getirir.                         |
| `randevu_olustur`    | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarihSaat` | **Yazma** | "Bekliyor" durumunda randevu oluşturur. Çakışma varsa nedenini söyler. |

Araçlar `Mcp/PatiCoreMcpTools.cs` dosyasındadır. MVC sayfaları ve REST API ile aynı servisi (`PatiCoreService`) kullanırlar. Yani randevu kuralları tek bir yerde yazılıdır.

### Yetkilendirme

- `/mcp` adresi korumalıdır. Token olmadan istek atılırsa `401` hatası döner.
- Üye, sitedeki **MCP Bağlantısı** sayfasından 24 saat geçerli bir token oluşturur.
- Token şifrelidir ve içinde kullanıcının kimliği ile son geçerlilik tarihi vardır.
- Araçlar sadece token sahibinin verisini döndürür. Başka bir üyenin hayvanının adı yazılsa bile sonuç gelmez.

![MCP Bağlantısı](docs/screenshots/mcp-baglantisi.png)

### MCP istemcisinden çağrı ekran görüntüleri

![MCP Araçları](docs/screenshots/mcp-tools.png)

![MCP Randevi Oluşturma](docs/screenshots/mcp-randevu-olusturma.png)
![MCP Randevi Oluşturma Sonucu](docs/screenshots/mcp-randevu-olusturma-sonucu.png)
![MCP Randevi Durumu](docs/screenshots/mcp-randevu-olusturma-sonucu2.png)

---

## 11. Test Hesapları

| Rol                      | E-posta                     | Şifre    |
| ------------------------ | --------------------------- | -------- |
| Admin                    | `g231210023@sakarya.edu.tr` | `sau`    |
| Veteriner (Ahmet Yılmaz) | `ahmet@gmail.com`           | `vet123` |
| Veteriner (Zeynep Kaya)  | `elifabeth07@gmail.com`     | `vet123` |
| Üye (hayvanı: Mila)      | `elifavcuu07@gmail.com`     | `uye123` |
