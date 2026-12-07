# VetKlinik – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | _(doldurulacak)_ |
| **Ad Soyad** | _(doldurulacak)_ |
| **Ders Grubu** | _(doldurulacak)_ |
| **GitHub** | https://github.com/waled3m/VetKlinik |

## Proje Hakkında

Sakarya Üniversitesi **Web Programlama** dersi (2026-2027 Güz) proje ödevi.

VetKlinik; veteriner kliniğinin sunduğu hizmetleri, veteriner hekimleri ve uzmanlık alanlarını,
evcil hayvanların muayene ve aşı geçmişini ve hayvan sahiplerinin randevularını yöneten bir web uygulamasıdır.
Uygulama ayrıca bir yapay zekâ asistanının çağırabileceği araçları sunan bir **MCP (Model Context Protocol)** sunucusu içerir.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration), LINQ – SQLite
- ASP.NET Core Identity (rol bazlı yetkilendirme: Admin, Veteriner, Üye)
- REST API (DTO)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    VETERINER ||--o{ MUSAITLIK_SAATI : "çalışma saatleri"
    VETERINER }o--o{ UZMANLIK_ALANI : "uzmanlıkları"
    VETERINER }o--o{ HIZMET : "verebildiği hizmetler"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : "aşıları"
    EVCIL_HAYVAN ||--o{ RANDEVU : "randevuları"
    VETERINER ||--o{ RANDEVU : "randevuları"
    HIZMET ||--o{ RANDEVU : "hangi hizmet"

    KLINIK {
        int Id PK
        string Ad
        string Adres
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
    }
    HIZMET {
        int Id PK
        string Ad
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
        string KullaniciId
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
        string SahipId
    }
    ASI_KAYDI {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly UygulamaTarihi
        DateOnly SonrakiDozTarihi
    }
    RANDEVU {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime BaslangicZamani
        int SureDakika
        decimal Ucret
        RandevuDurumu Durum
        string MuayeneNotu
    }
```

- Veteriner–Hizmet ve Veteriner–UzmanlikAlani ilişkileri **çoka-çoktur**; EF Core ara tabloları (`VeterinerHizmetleri`, `VeterinerUzmanliklari`) otomatik oluşturur.
- Randevu oluşturulurken hizmetin **süre ve ücreti randevuya kopyalanır**; hizmet fiyatı sonradan değişse de eski randevular etkilenmez.
- Randevusu bulunan veteriner veya hizmet silinemez (`Restrict`); hayvan silinince aşı kayıtları ve randevuları da silinir (`Cascade`).
- Tek klinik ile çalışılmaktadır; `Klinik` tablosu klinik bilgilerini ve çalışma saatlerini tutar.

## Çalıştırma

```bash
dotnet run --project VetKlinik
```

Uygulama ilk açılışta veritabanını (`VetKlinik/vetklinik.db`, SQLite) migration'lar ile otomatik oluşturur.

> Proje geliştirme aşamasındadır. Bu dosya proje ilerledikçe rapor olarak güncellenecektir.
