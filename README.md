# VetKlinik – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Proje** | VetKlinik – Veteriner Kliniği Randevu ve Hasta Takip Sistemi |
| **Öğrenci No** | B231210585 |
| **Ad Soyad** | Waled Amouri |
| **Ders / Grup** | BSM311 Web Programlama – 1. Öğretim B Grubu |
| **GitHub** | https://github.com/waled3m/VetKlinik |

Sakarya Üniversitesi **Web Programlama** dersi (2026-2027 Güz) proje ödevi.

## İçindekiler

1. [Proje Hakkında](#proje-hakkında)
2. [Kullanılan Teknolojiler](#kullanılan-teknolojiler)
3. [Roller ve Yetkiler](#roller-ve-yetkiler)
4. [Ödev Gereksinimleri ve Karşılıkları](#ödev-gereksinimleri-ve-karşılıkları)
5. [CRUD Kapsamı](#crud-kapsamı)
6. [Veritabanı Modeli (ER Diyagramı)](#veritabanı-modeli-er-diyagramı)
7. [Mimari: Ortak Servis Katmanı](#mimari-ortak-servis-katmanı)
8. [Ekran Görüntüleri](#ekran-görüntüleri)
9. [REST API](#rest-api)
10. [MCP Sunucusu (Yapay Zekâ Araçları)](#mcp-sunucusu-yapay-zekâ-araçları)
11. [Güvenlik ve Yetkilendirme](#güvenlik-ve-yetkilendirme)
12. [Kurulum ve Çalıştırma](#kurulum-ve-çalıştırma)
13. [Proje Yapısı](#proje-yapısı)

## Proje Hakkında

VetKlinik, bir veteriner kliniğinin randevu ve hasta takibini internete taşıyan bir web uygulamasıdır.

- **Klinik** çalışma saatleri, sunduğu **hizmetler** (süre ve ücretleriyle) ve **veteriner kadrosu** (uzmanlık alanları, verebildiği hizmetler, haftalık çalışma saatleri) ile tanımlanır.
- **Hayvan sahipleri** üye olur, birden fazla evcil hayvan ekler (isteğe bağlı fotoğrafıyla), aşı kayıtlarını tutar ve boş saatleri görerek **randevu** alır.
- Randevu **"Bekliyor"** durumunda oluşur; ilgili veteriner veya admin **onaylar ya da reddeder**. Muayeneden sonra veteriner **muayene notunu** yazar ve randevu **"Tamamlandı"** olur; not, hayvanın muayene geçmişinde görünür.
- Randevu alınırken **hizmet süresine göre çakışma kontrolü** yapılır: aynı veterinerin o saat aralığında başka randevusu varsa kullanıcı uyarılır.
- Aynı iş kuralları bir **REST API** ve yapay zekâ asistanlarının kullanabildiği bir **MCP sunucusu** üzerinden de sunulur.
- Arayüz: turkuaz–camgöbeği ana renk ve turuncu–mercan vurgu rengiyle modern bir tasarım; butonlarda tıklama dalgası, kartlarda yükselme efekti, sayfa açılış animasyonları, form gönderilirken yükleniyor göstergesi (çift tıklama koruması) ve tüm sayfalarda Türkçe doğrulama mesajları.

## Kullanılan Teknolojiler

| Katman | Teknoloji |
|---|---|
| Uygulama | ASP.NET Core MVC (.NET 10), C# |
| Veri erişimi | Entity Framework Core (Code First, Migration), LINQ |
| Veritabanı | SQLite |
| Kimlik ve yetki | ASP.NET Core Identity, rol bazlı yetkilendirme (Admin, Veteriner, Uye) |
| API | ASP.NET Core Web API, DTO, ProblemDetails (RFC 9110) |
| Yapay zekâ | ModelContextProtocol.AspNetCore (MCP C# SDK), Streamable HTTP |
| Arayüz | Razor, Bootstrap 5, HTML5, CSS3 (değişkenler, animasyonlar), JavaScript (Fetch API), jQuery Validation |

## Roller ve Yetkiler

| Rol | Yapabildikleri |
|---|---|
| Ziyaretçi | Ana sayfada klinik bilgilerini, hizmetleri ve fiyatları, veteriner kadrosunu görür; üye olur veya giriş yapar. |
| Üye (hayvan sahibi) | Evcil hayvan ekler, düzenler, siler (fotoğraf yükleyebilir); aşı kayıtlarını yönetir; uygun saatleri görerek randevu alır, randevularını izler ve iptal eder; yapay zekâ asistanı için kişisel MCP anahtarı oluşturur. |
| Veteriner | Kendisine alınan randevuları görür, bekleyenleri onaylar veya reddeder, muayene notu yazar. |
| Admin | Hizmetleri, veterinerleri (uzmanlık, verdiği hizmetler, çalışma saatleri, giriş hesabı) ve klinik bilgilerini yönetir; bütün randevuları onaylar, reddeder, siler; hizmet raporunu görür. |

**Admin girişi:** `b231210585@sakarya.edu.tr` / `sau`

## Ödev Gereksinimleri ve Karşılıkları

| Gereksinim | Projedeki karşılığı |
|---|---|
| Klinik bilgileri: çalışma saatleri, hizmetler, süre ve ücret | `Klinik` ve `Hizmet` tabloları; Admin → Klinik Bilgileri ve Hizmetler sayfaları |
| Veteriner: uzmanlık alanları, verebildiği hizmetler, müsaitlik saatleri | Çoka-çok ilişkiler (`VeterinerUzmanliklari`, `VeterinerHizmetleri`) ve `MusaitlikSaati` tablosu; aynı saat aralığı birden fazla güne tek seferde eklenebilir |
| Üyenin birden fazla evcil hayvanı: tür, ırk, doğum tarihi, kilo, fotoğraf (isteğe bağlı) | Hayvanlarım sayfası (kart görünümü, yaş otomatik hesaplanır); fotoğraf JPG/PNG/WEBP, en fazla 2 MB |
| Aşı kaydı: aşı adı, uygulama tarihi, sonraki doz | Hayvan detay sayfasında ekle / düzenle / sil; yaklaşan aşılar API ve MCP'de kalan gün sayısıyla döner |
| Muayene notu | Veteriner, onaylı randevunun gününde veya sonrasında not yazar; randevu "Tamamlandı" olur, not hayvanın muayene geçmişinde görünür |
| Randevu çakışma kontrolü (hizmet süresine göre) | `RandevuServisi`: aynı veterinerin ya da aynı hayvanın "Bekliyor / Onaylandı" randevusuyla zaman aralığı kesişirse randevu oluşmaz ve uyarı gösterilir; çalışma saati dışı ve veterinerin vermediği hizmet de reddedilir |
| Randevu onay mekanizması | Randevu "Bekliyor" olarak oluşur; Admin veya ilgili veteriner onaylar / reddeder; üye iptal edebilir |
| REST API ve LINQ ile filtreleme | 9 uç nokta: hizmete / uzmanlığa göre veterinerler, tarih ve hizmete göre uygun veterinerler ve boş saatler, aşı geçmişi ve yaklaşan aşılar, hizmet bazında randevu sayısı ve ciro |
| MCP sunucusu (en az 3 araç, en az 1 yazma) | 4 araç: `hizmetleri_listele`, `uygun_saatler`, `asi_takvimi` (okuma) ve `randevu_olustur` (yazma) |
| CRUD işlemleri | Hizmet, Veteriner, Evcil Hayvan, Aşı Kaydı, Randevu ([CRUD Kapsamı](#crud-kapsamı)) |
| İstemci ve sunucu tarafı doğrulama | DataAnnotations + jQuery Validation, bütün mesajlar Türkçe; iş kuralları sunucuda ayrıca kontrol edilir |
| Admin paneli, kayıt sayfası, 3 rol | `/Admin`, `/Hesap/Kayit`; roller: Admin, Veteriner, Uye |
| Admin girişi `ogrencinumarasi@sakarya.edu.tr` / `sau` | Uygulama ilk açılışta bu hesabı ve rolleri otomatik oluşturur (`Data/KimlikTohumlayici.cs`) |
| Başkasının verisine erişim engeli | Üye sorguları `SahipId` ile filtrelenir; adresteki id değiştirilse bile başka üyenin kaydı **404** döner |

## CRUD Kapsamı

| Varlık | Oluştur | Listele / Görüntüle | Güncelle | Sil | Kim |
|---|:---:|:---:|:---:|:---:|---|
| Hizmet | ✓ | ✓ | ✓ | ✓ | Admin |
| Veteriner | ✓ | ✓ | ✓ (+ çalışma saatleri, giriş hesabı) | ✓ | Admin |
| Evcil Hayvan | ✓ | ✓ | ✓ | ✓ | Üye (sadece kendi hayvanları) |
| Aşı Kaydı | ✓ | ✓ | ✓ | ✓ | Üye (sadece kendi hayvanlarının) |
| Randevu | ✓ (site, API, MCP) | ✓ | durum (onay / red / iptal), muayene notu | ✓ | Üye, Veteriner, Admin |

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    KULLANICI ||--o{ EVCIL_HAYVAN : "sahibidir"
    KULLANICI |o--o| VETERINER : "giriş hesabı"
    VETERINER ||--o{ MUSAITLIK_SAATI : "çalışma saatleri"
    VETERINER }o--o{ UZMANLIK_ALANI : "uzmanlıkları"
    VETERINER }o--o{ HIZMET : "verebildiği hizmetler"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : "aşıları"
    EVCIL_HAYVAN ||--o{ RANDEVU : "randevuları"
    VETERINER ||--o{ RANDEVU : "randevuları"
    HIZMET ||--o{ RANDEVU : "hangi hizmet"

    KULLANICI {
        string Id PK "AspNetUsers (Identity)"
        string Ad
        string Soyad
        string Email
    }
    KLINIK {
        int Id PK
        string Ad
        string Adres
        string Telefon
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
    }
    HIZMET {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    UZMANLIK_ALANI {
        int Id PK
        string Ad
    }
    VETERINER {
        int Id PK
        string Ad
        string Soyad
        string Telefon
        string KullaniciId FK "isteğe bağlı"
    }
    MUSAITLIK_SAATI {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly BaslangicSaati
        TimeOnly BitisSaati
    }
    EVCIL_HAYVAN {
        int Id PK
        string Ad
        HayvanTuru Tur
        string Irk
        DateOnly DogumTarihi
        decimal Kilo
        string FotografYolu "isteğe bağlı"
        string SahipId FK
    }
    ASI_KAYDI {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly UygulamaTarihi
        DateOnly SonrakiDozTarihi "isteğe bağlı"
        string Not
    }
    RANDEVU {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime BaslangicZamani
        int SureDakika "hizmetten kopyalanır"
        decimal Ucret "hizmetten kopyalanır"
        RandevuDurumu Durum
        string MuayeneNotu
        DateTime OlusturmaTarihi
    }
```

- **Kullanıcılar ve roller** ASP.NET Core Identity tablolarındadır (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`). `Kullanici` sınıfı `IdentityUser`'a ad ve soyad ekler.
- Veteriner–Hizmet ve Veteriner–Uzmanlık Alanı ilişkileri **çoka-çoktur**; EF Core ara tabloları (`VeterinerHizmetleri`, `VeterinerUzmanliklari`) kendisi oluşturur.
- Randevu oluşturulurken hizmetin **süresi ve ücreti randevuya kopyalanır**; hizmetin fiyatı sonradan değişse de eski randevular ve ciro raporu etkilenmez.
- Randevu durumları: Bekliyor → Onaylandı / Reddedildi; Onaylandı → Tamamlandı (muayene notuyla); Bekliyor / Onaylandı → İptal Edildi (üye).
- Silme davranışları: hayvan silinince aşı kayıtları ve randevuları da silinir (`Cascade`); randevusu olan veteriner veya hizmet silinemez (`Restrict`, geçmiş kayıtlar korunur); veterinerin giriş hesabı silinirse veteriner kaydı kalır (`SetNull`).
- Tek klinikle çalışılır; `Klinik` tablosu klinik bilgilerini ve çalışma saatlerini tutar.

## Mimari: Ortak Servis Katmanı

Randevu ve hayvan işlemlerinin kuralları (çakışma, çalışma saati, sahiplik kontrolü...) **tek bir yerde**, servis katmanında yazılmıştır. MVC sayfaları, REST API ve MCP araçları aynı servisleri çağırır; böylece üç kanal da aynı kurala göre aynı cevabı verir.

```mermaid
flowchart LR
    T["Tarayıcı<br/>(MVC sayfaları)"] --> C["MVC Controller'lar"]
    J["JavaScript fetch<br/>ve dış istemciler"] --> A["REST API<br/>Controller'lar"]
    Y["Yapay zekâ asistanı<br/>(MCP istemcisi)"] --> M["MCP araçları<br/>/mcp"]
    C --> S["Servis katmanı<br/>IRandevuServisi · IHayvanServisi"]
    A --> S
    M --> S
    S --> D[("EF Core · AppDbContext<br/>SQLite")]
    C -.->|basit CRUD| D
    A -.->|listeleme ve rapor| D
```

Kesik çizgiler: kural gerektirmeyen basit CRUD ve listeleme sorguları (hizmet, veteriner, klinik, rapor) controller'larda doğrudan `AppDbContext` ile yapılır.

| Servis | Görevi |
|---|---|
| `IRandevuServisi` | Randevu oluşturma (çakışma, çalışma saati ve hizmet kontrolleri), uygun saatleri hesaplama (15 dakikalık adımlarla), onay / red / iptal, muayene notu |
| `IHayvanServisi` | Üyenin hayvanları, aşı geçmişi ve yaklaşan aşılar (kalan gün sayısıyla) |
| `IMcpAnahtarServisi` | Üyenin MCP erişim anahtarını oluşturma, iptal etme ve doğrulama |
| `IFotografServisi` | Evcil hayvan fotoğrafını kontrol etme (biçim, boyut), kaydetme ve silme |

Servisler `Program.cs` içinde **Dependency Injection** ile kaydedilir (`AddScoped`) ve controller'lara constructor üzerinden verilir. Hizmet raporu `RaporlarApiController` içinde LINQ `GroupBy` ile hesaplanır.

## Ekran Görüntüleri

**Ana sayfa:** klinik bilgileri, hizmetler ve fiyatlar, veteriner kadrosu

<img src="docs/ekran-goruntuleri/01-ana-sayfa.png" alt="Ana sayfa" width="820">

### Ziyaretçi ve Üye

<table>
  <tr>
    <td width="50%"><b>Kayıt ol</b><br><img src="docs/ekran-goruntuleri/02-kayit.png" alt="Kayıt sayfası"></td>
    <td width="50%"><b>Giriş yap</b><br><img src="docs/ekran-goruntuleri/21-giris.png" alt="Giriş sayfası"></td>
  </tr>
  <tr>
    <td><b>Hayvanlarım</b> (fotoğraf yoksa türün simgesi görünür)<br><img src="docs/ekran-goruntuleri/03-hayvanlarim.png" alt="Hayvanlarım"></td>
    <td><b>Hayvan detayı:</b> muayene geçmişi ve aşı kayıtları<br><img src="docs/ekran-goruntuleri/04-hayvan-detay.png" alt="Hayvan detayı"></td>
  </tr>
  <tr>
    <td><b>Randevu al:</b> "Uygun saatleri bul" (REST API'den) ile saat seçimi<br><img src="docs/ekran-goruntuleri/05-randevu-al.png" alt="Randevu alma"></td>
    <td><b>Çakışma uyarısı</b> (hizmet süresine göre)<br><img src="docs/ekran-goruntuleri/06-randevu-cakisma.png" alt="Randevu çakışma uyarısı"></td>
  </tr>
  <tr>
    <td><b>Randevularım</b> (durum rozetleri, iptal)<br><img src="docs/ekran-goruntuleri/07-randevularim.png" alt="Randevularım"></td>
    <td><b>Yapay zekâ (MCP) erişimi:</b> kişisel anahtar ve araçlar<br><img src="docs/ekran-goruntuleri/08-mcp-erisimi.png" alt="MCP erişim sayfası"></td>
  </tr>
  <tr>
    <td><b>İstemci tarafı doğrulama</b> (Türkçe mesajlar)<br><img src="docs/ekran-goruntuleri/09-dogrulama.png" alt="Doğrulama mesajları"></td>
    <td><b>Başka üyenin hayvanı</b> adresten açılmak istenince: 404<br><img src="docs/ekran-goruntuleri/10-yetki-404.png" alt="Yetkisiz erişim 404"></td>
  </tr>
</table>

### Veteriner

<table>
  <tr>
    <td width="50%"><b>Veterinerin randevuları:</b> onayla / reddet<br><img src="docs/ekran-goruntuleri/11-veteriner-randevular.png" alt="Veteriner randevuları"></td>
    <td width="50%"><b>Muayene notu</b> yazma<br><img src="docs/ekran-goruntuleri/12-muayene-notu.png" alt="Muayene notu"></td>
  </tr>
</table>

### Admin

<table>
  <tr>
    <td width="50%"><b>Admin paneli</b> ve hizmet raporu (REST API'den)<br><img src="docs/ekran-goruntuleri/13-admin-paneli.png" alt="Admin paneli"></td>
    <td width="50%"><b>Randevu yönetimi</b><br><img src="docs/ekran-goruntuleri/14-admin-randevular.png" alt="Randevu yönetimi"></td>
  </tr>
  <tr>
    <td><b>Veterinerler</b><br><img src="docs/ekran-goruntuleri/15-veterinerler.png" alt="Veterinerler"></td>
    <td><b>Veteriner düzenleme:</b> uzmanlık alanları ve hizmetler<br><img src="docs/ekran-goruntuleri/16-veteriner-duzenle.png" alt="Veteriner düzenleme"></td>
  </tr>
  <tr>
    <td><b>Çalışma saatleri</b><br><img src="docs/ekran-goruntuleri/17-musaitlik.png" alt="Çalışma saatleri"></td>
    <td><b>Hizmetler</b> (süre ve ücret)<br><img src="docs/ekran-goruntuleri/18-hizmetler.png" alt="Hizmetler"></td>
  </tr>
</table>

MCP istemcisinden alınan ekran görüntüleri [MCP Sunucusu](#mcp-sunucusu-yapay-zekâ-araçları) bölümündedir.

## REST API

- Bütün adresler `/api` ile başlar ve JSON döner. Veritabanı sınıfları doğrudan dışarı verilmez; her uç nokta kendi **DTO**'sunu döner (`Models/Dtos/ApiDtolari.cs`).
- Hatalar **ProblemDetails** biçimindedir (`application/problem+json`), açıklaması Türkçe `detail` alanındadır.
- Üye ve Admin uç noktaları sitedeki oturumla (giriş çerezi) çalışır. Giriş yapılmamışsa **401**, rol yetmiyorsa **403** döner; API isteği giriş sayfasına yönlendirilmez.
- Sitenin kendisi de bu API'yi kullanır: Randevu Al sayfasındaki **"Uygun saatleri bul"** ve Admin panelindeki **Hizmet Raporu** verilerini `fetch` ile buradan alır.

| Metot | Adres | Yetki | Açıklama | Durum kodları |
|---|---|---|---|---|
| GET | `/api/hizmetler` | Herkes | Bütün hizmetler (süre, ücret) | 200 |
| GET | `/api/hizmetler/{id}/uygun-saatler?tarih=yyyy-MM-dd` | Herkes | O gün o hizmeti veren ve boş saati olan veterinerler ile boş başlangıç saatleri | 200, 400, 404 |
| GET | `/api/veterinerler?hizmetId=&uzmanlikId=` | Herkes | Veterinerler; hizmete ve/veya uzmanlığa göre LINQ ile filtrelenir | 200 |
| GET | `/api/veterinerler/{id}` | Herkes | Tek veteriner | 200, 404 |
| GET | `/api/hayvanlar` | Üye | Giriş yapan üyenin hayvanları | 200, 401, 403 |
| GET | `/api/hayvanlar/{id}/asilar` | Üye | Aşı geçmişi ve yaklaşan aşılar (kalan gün) | 200, 401, 403, 404 |
| POST | `/api/randevular` | Üye | Randevu oluşturur ("Bekliyor") | 201, 400, 401, 403 |
| GET | `/api/randevular/{id}` | Üye | Üyenin kendi randevusu | 200, 401, 403, 404 |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | Admin | Hizmet bazında randevu sayısı, tamamlanan sayısı ve ciro | 200, 400, 401, 403 |

### Örnek istek ve cevaplar

Aşağıdaki cevaplar uygulamanın gerçek çıktılarıdır (deneme verisiyle).

**1) Belirli bir hizmeti veren veterinerler (LINQ filtreleme)**

```http
GET /api/veterinerler?hizmetId=3
```
```json
[
  {
    "id": 2,
    "adSoyad": "Mehmet Kaya",
    "uzmanlikAlanlari": ["Cerrahi", "Küçük Hayvan"],
    "hizmetler": ["Diş Temizliği", "Genel Muayene", "Kısırlaştırma"]
  }
]
```

**2) Bir tarih ve hizmet için müsait veterinerler ve boş saatler**

```http
GET /api/hizmetler/2/uygun-saatler?tarih=2026-12-26
```
```json
[
  {
    "veterinerId": 3,
    "adSoyad": "Zeynep Demir",
    "bosSaatler": ["10:00", "10:15", "10:30", "10:45", "11:00", "11:15", "11:30", "11:45",
                   "12:00", "12:15", "12:30", "12:45", "13:00", "13:15", "13:30", "13:45"]
  }
]
```

Geçmiş bir tarih gönderilirse **400**:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "detail": "Geçmiş bir tarih için uygun saat aranamaz."
}
```

**3) Bir hayvanın aşı geçmişi ve yaklaşan aşıları** (üye girişi gerekir)

```http
GET /api/hayvanlar/1/asilar
```
```json
{
  "hayvanId": 1,
  "hayvanAdi": "Pamuk",
  "gecmisAsilar": [
    { "asiAdi": "İç ve Dış Parazit", "uygulamaTarihi": "2026-10-15", "sonrakiDozTarihi": "2027-01-15", "not": "Damla uygulandı." },
    { "asiAdi": "Kuduz", "uygulamaTarihi": "2026-03-02", "sonrakiDozTarihi": "2027-03-02", "not": null },
    { "asiAdi": "Karma Aşı (FVRCP)", "uygulamaTarihi": "2025-12-26", "sonrakiDozTarihi": "2026-12-26", "not": "Yıllık tekrar." }
  ],
  "yaklasanAsilar": [
    { "asiAdi": "Karma Aşı (FVRCP)", "tarih": "2026-12-26", "kalanGun": 8 },
    { "asiAdi": "İç ve Dış Parazit", "tarih": "2027-01-15", "kalanGun": 28 },
    { "asiAdi": "Kuduz", "tarih": "2027-03-02", "kalanGun": 74 }
  ]
}
```

**4) Randevu oluşturma** (üye girişi gerekir)

```http
POST /api/randevular
Content-Type: application/json

{ "evcilHayvanId": 2, "veterinerId": 1, "hizmetId": 2, "baslangicZamani": "2026-12-24T14:00" }
```
```http
HTTP/1.1 201 Created
Location: http://localhost:5267/api/randevular/13
```
```json
{
  "id": 13,
  "hayvanAdi": "Karamel",
  "veterinerAdi": "Ayşe Yılmaz",
  "hizmetAdi": "Aşı Uygulaması",
  "baslangicZamani": "2026-12-24T14:00:00",
  "sureDakika": 15,
  "ucret": 400.0,
  "durum": "Bekliyor"
}
```

Aynı veterinere 14:05'e ikinci randevu istenirse (aşı 15 dakika sürdüğü için 14:00-14:15 dolu) **400**:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "detail": "Ayşe Yılmaz 14:00-14:15 arasında dolu. Lütfen başka bir saat seçin."
}
```

**5) Hizmet bazında randevu sayısı ve ciro** (sadece Admin; üye çağırırsa **403**)

```http
GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
```
```json
[
  { "hizmetId": 4, "hizmetAdi": "Diş Temizliği", "randevuSayisi": 1, "tamamlananSayisi": 1, "ciro": 1500.0 },
  { "hizmetId": 1, "hizmetAdi": "Genel Muayene", "randevuSayisi": 6, "tamamlananSayisi": 2, "ciro": 1000.0 },
  { "hizmetId": 2, "hizmetAdi": "Aşı Uygulaması", "randevuSayisi": 3, "tamamlananSayisi": 1, "ciro": 400.0 },
  { "hizmetId": 3, "hizmetAdi": "Kısırlaştırma", "randevuSayisi": 1, "tamamlananSayisi": 0, "ciro": 0.0 }
]
```

Ciro yalnızca tamamlanan randevulardan hesaplanır; iptal edilen ve reddedilen randevular sayılmaz.

**6) Olmayan kayıt: 404**

```http
GET /api/veterinerler/99
```
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Not Found",
  "status": 404,
  "detail": "Veteriner bulunamadı."
}
```

## MCP Sunucusu (Yapay Zekâ Araçları)

Uygulama, yapay zekâ asistanlarının (VS Code, MCP Inspector gibi MCP istemcileri) bağlanabildiği bir **MCP (Model Context Protocol)** sunucusu içerir. Kullanıcı asistana "Pamuk'un bir sonraki aşısı ne zaman?" diye sorar; asistan `asi_takvimi` aracını çağırır ve cevabı kullanıcının kendi verisinden verir.

| Bilgi | Değer |
|---|---|
| Adres | `http://localhost:5267/mcp` |
| Bağlantı türü | Streamable HTTP (stateless: her istek kendi kimliğiyle işlenir) |
| Kimlik doğrulama | `Authorization: Bearer <anahtar>` başlığı |
| Anahtar | Üye girişi → menüde **Yapay Zekâ (MCP)** → **Anahtar Oluştur** |

### Araçlar

| Araç | Tür | Parametreler | Ne yapar? |
|---|---|---|---|
| `hizmetleri_listele` | Okuma | – | Kliniğin hizmetlerini id, ad, açıklama, süre ve ücretiyle listeler |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih` | O gün o hizmeti veren veterinerleri ve boş başlangıç saatlerini listeler |
| `asi_takvimi` | Okuma | `hayvanAdi` | Kullanıcının hayvanının geçmiş aşılarını ve yaklaşan aşılarını (kalan gün) döner |
| `randevu_olustur` | **Yazma** | `hayvanAdi`, `hizmetId`, `veterinerId`, `baslangicZamani` | "Bekliyor" durumunda randevu oluşturur; saat doluysa, çalışma saati dışındaysa veya hekim bu hizmeti vermiyorsa nedenini açıklar |

- **Aynı servis katmanı:** araçlar MVC ve API'nin kullandığı `IRandevuServisi` ve `IHayvanServisi`'ni çağırır; çakışma kontrolü üç kanalda da aynıdır.
- **Yetkilendirme:** `/mcp` adresi `McpKullanicisi` politikasıyla korunur. Anahtarsız veya geçersiz anahtarlı istek **401** alır.
- **Sadece kendi verisi:** kullanıcı kimliği anahtardan çıkarılır; araçlar parametre olarak kullanıcı id'si almaz. `hayvanAdi` sadece o kullanıcının hayvanları arasında aranır, randevu sadece onun adına oluşturulur.
- **Anahtar güvenliği:** anahtar kullanıcıya yalnızca bir kez gösterilir; veritabanında anahtarın kendisi değil **SHA-256 özeti** saklanır (Identity'nin `AspNetUserTokens` tablosunda). Yeni anahtar oluşturulunca eskisi geçersiz olur; "Anahtarı İptal Et" ile erişim kapatılabilir.

### Bağlantı örneği (VS Code – `.vscode/mcp.json`)

```json
{
  "servers": {
    "vetklinik": {
      "type": "http",
      "url": "http://localhost:5267/mcp",
      "headers": { "Authorization": "Bearer <anahtarınız>" }
    }
  }
}
```

### MCP istemcisinden ekran görüntüleri (MCP Inspector)

<table>
  <tr>
    <td width="50%"><b><code>asi_takvimi</code></b> (okuma): Pamuk'un aşı takvimi<br><img src="docs/ekran-goruntuleri/19-mcp-inspector.png" alt="MCP Inspector - asi_takvimi"></td>
    <td width="50%"><b><code>randevu_olustur</code></b> (yazma): Pamuk için Genel Muayene randevusu<br><img src="docs/ekran-goruntuleri/20-mcp-randevu-olustur.png" alt="MCP Inspector - randevu_olustur"></td>
  </tr>
</table>

## Güvenlik ve Yetkilendirme

- **Rol bazlı yetki:** controller'lar `[Authorize(Roles = ...)]` ile korunur (ör. Hizmetler, Veterinerler, Admin paneli sadece Admin; Hayvanlarım ve Randevularım sadece Üye).
- **Sahiplik kontrolü:** üyeye ait bütün sorgular `SahipId` ile filtrelenir. Başka üyenin hayvanı, aşı kaydı veya randevusu adresteki id değiştirilerek açılamaz; kaydın var olup olmadığı bile belli edilmez (**404**).
- **Overposting koruması:** formlarda `[Bind]` ile sadece izin verilen alanlar alınır; `SahipId` ve `FotografYolu` gibi alanlar formdan değiştirilemez.
- **CSRF koruması:** bütün POST formlarında `[ValidateAntiForgeryToken]` kullanılır.
- **Fotoğraf yükleme:** uzantı (JPG, PNG, WEBP) ve boyut (en fazla 2 MB) kontrol edilir, dosya rastgele (GUID) bir adla kaydedilir; yüklenen dosyalar depoya eklenmez.
- **Hata sayfaları:** 404 ve diğer hatalar için Türkçe hata sayfası; API ve MCP istekleri HTML yerine durum kodu ve JSON alır.
- **Gizli bilgi yok:** depoda parola, bağlantı dizesi parolası veya API anahtarı bulunmaz. SQLite bağlantı dizesi sadece dosya yolunu içerir. (Ödevde istenen admin şifresi `sau` üç karakter olduğu için Identity'nin parola kuralları `Program.cs` içinde gevşetilmiştir.)

## Kurulum ve Çalıştırma

Gereksinim: [.NET 10 SDK](https://dotnet.microsoft.com/download)

```bash
git clone https://github.com/waled3m/VetKlinik.git
cd VetKlinik
dotnet run --project VetKlinik
```

Tarayıcıda `http://localhost:5267` adresini açın.

- Veritabanı (`VetKlinik/vetklinik.db`, SQLite) ilk açılışta **migration'lar ile otomatik oluşturulur**. Başlangıç verisi: klinik bilgileri, 5 hizmet, 4 uzmanlık alanı, roller ve admin hesabı.
- Admin girişi: `b231210585@sakarya.edu.tr` / `sau`
- Örnek kullanım sırası: Admin olarak veteriner ekleyin (Veterinerler → Yeni Veteriner), çalışma saatlerini girin ve isterseniz veteriner için giriş hesabı açın (Hesap Aç). Ardından **Kayıt Ol** ile üye olup hayvan ekleyin ve randevu alın.

## Proje Yapısı

```
VetKlinik/
├── Controllers/          MVC controller'ları (Hesap, Hayvanlarim, Randevularim, Randevular, Admin...)
│   └── Api/              REST API controller'ları
├── Data/                 AppDbContext, migration'lar, rol ve admin hesabı tohumlama
├── Dogrulama/            Türkçe doğrulama ve hesap (Identity) hata mesajları
├── Mcp/                  MCP araçları ve anahtar doğrulayıcı
├── Models/               Varlıklar, enum'lar, DTO'lar, ViewModel'ler
├── Services/             Ortak iş kuralları (randevu, hayvan, MCP anahtarı, fotoğraf)
├── Views/                Razor görünümleri
└── wwwroot/              CSS (site.css), JavaScript (site.js), kütüphaneler
docs/ekran-goruntuleri/   README'deki ekran görüntüleri
```
