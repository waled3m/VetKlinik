using System.ComponentModel;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

// MCP (Model Context Protocol) araçları: yapay zekâ asistanının (MCP istemcisi: VS Code, MCP Inspector vb.)
// çağırabildiği fonksiyonlar. Asistan, [Description] metinlerini okuyarak hangi aracı ne zaman ve hangi
// değerlerle çağıracağına kendisi karar verir; bu yüzden açıklamalar önemlidir.
//
// Kurallar burada YAZILMAZ: araçlar, MVC sayfalarının ve REST API'nin kullandığı servisleri çağırır
// (IRandevuServisi, IHayvanServisi). Çakışma, çalışma saati gibi kurallar tek yerde kalır.
//
// Güvenlik: /mcp ucuna sadece geçerli MCP anahtarıyla gelen Uye girebilir (Program.cs).
// "ClaimsPrincipal kullanici" parametresini MCP kütüphanesi doldurur: anahtarın sahibi olan kullanıcı.
// Asistan bu parametreyi göremez ve değiştiremez; araçlar her zaman bu kullanıcının verisiyle çalışır.
[McpServerToolType]
public class VetKlinikMcpAraclari
{
    // Araç cevaplarındaki JSON: REST API ile aynı biçim (camelCase) ve Türkçe harfler kaçış koduna çevrilmeden.
    private static readonly JsonSerializerOptions JsonAyarlari = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    private readonly AppDbContext _db;
    private readonly IRandevuServisi _randevuServisi;
    private readonly IHayvanServisi _hayvanServisi;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public VetKlinikMcpAraclari(
        AppDbContext db,
        IRandevuServisi randevuServisi,
        IHayvanServisi hayvanServisi,
        UserManager<Kullanici> kullaniciYoneticisi)
    {
        _db = db;
        _randevuServisi = randevuServisi;
        _hayvanServisi = hayvanServisi;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // Yardımcı araç: uygun_saatler ve randevu_olustur hizmetId ister; asistan Id'leri buradan öğrenir.
    [McpServerTool(Name = "hizmetleri_listele", Title = "Klinik hizmetleri", ReadOnly = true, OpenWorld = false)]
    [Description("Kliniğin sunduğu hizmetleri Id, ad, açıklama, süre (dakika) ve ücret (TL) bilgileriyle listeler. " +
                 "uygun_saatler ve randevu_olustur araçlarının istediği hizmetId buradan öğrenilir.")]
    public async Task<CallToolResult> HizmetleriListele()
    {
        var hizmetler = await _db.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret))
            .ToListAsync();

        return Basarili(hizmetler);
    }

    [McpServerTool(Name = "uygun_saatler", Title = "Uygun randevu saatleri", ReadOnly = true, OpenWorld = false)]
    [Description("Seçilen hizmet için, verilen günde boş saati olan veteriner hekimleri ve boş başlangıç saatlerini listeler. " +
                 "Liste boşsa o gün uygun saat yoktur.")]
    public async Task<CallToolResult> UygunSaatler(
        [Description("Hizmetin Id'si (hizmetleri_listele aracından öğrenilir).")] int hizmetId,
        [Description("Gün, yyyy-MM-dd biçiminde (ör. 2026-12-21). Bugün veya ileri bir tarih olmalı.")] DateOnly tarih)
    {
        // REST API'deki GET /api/hizmetler/{id}/uygun-saatler ile aynı servis metodu.
        var sonuc = await _randevuServisi.UygunSaatlerAsync(hizmetId, tarih);
        return sonuc.Basarili ? Basarili(sonuc.Veri) : Hatali(sonuc.Hata!);
    }

    [McpServerTool(Name = "asi_takvimi", Title = "Aşı takvimi", ReadOnly = true, OpenWorld = false)]
    [Description("Kullanıcının evcil hayvanının geçmiş aşılarını ve yaklaşan aşılarını (kaç gün kaldığıyla birlikte) döner. " +
                 "Örnek soru: \"Pamuk'un bir sonraki aşısı ne zaman?\"")]
    public async Task<CallToolResult> AsiTakvimi(
        ClaimsPrincipal kullanici,
        [Description("Evcil hayvanın adı (ör. Pamuk). Büyük/küçük harf fark etmez.")] string hayvanAdi)
    {
        var sahipId = SahipId(kullanici);

        // Ad -> Id, sadece bu kullanıcının hayvanları arasında (başkasının hayvanı "bulunamadı" olur).
        var hayvan = await _hayvanServisi.AdlaHayvanBulAsync(sahipId, hayvanAdi);
        if (!hayvan.Basarili)
        {
            return Hatali(hayvan.Hata!);
        }

        // REST API'deki GET /api/hayvanlar/{id}/asilar ile aynı servis metodu.
        var takvim = await _hayvanServisi.AsiTakvimiAsync(hayvan.Veri, sahipId);
        return Basarili(takvim);
    }

    [McpServerTool(Name = "randevu_olustur", Title = "Randevu oluştur",
        ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Kullanıcının evcil hayvanı için \"Bekliyor\" durumunda randevu oluşturur; randevu klinik onaylayınca kesinleşir. " +
                 "Saat dolu (çakışma), hekimin çalışma saati dışında veya hekim bu hizmeti vermiyorsa randevu oluşmaz ve " +
                 "nedeni açıklanır. Boş saatleri önce uygun_saatler aracıyla bulun.")]
    public async Task<CallToolResult> RandevuOlustur(
        ClaimsPrincipal kullanici,
        [Description("Evcil hayvanın adı (ör. Pamuk).")] string hayvanAdi,
        [Description("Hizmetin Id'si (hizmetleri_listele aracından).")] int hizmetId,
        [Description("Veteriner hekimin Id'si (uygun_saatler sonucundaki veterinerId).")] int veterinerId,
        [Description("Randevunun başlangıcı, yyyy-MM-ddTHH:mm biçiminde (ör. 2026-12-21T10:00).")] DateTime baslangicZamani)
    {
        var sahipId = SahipId(kullanici);

        var hayvan = await _hayvanServisi.AdlaHayvanBulAsync(sahipId, hayvanAdi);
        if (!hayvan.Basarili)
        {
            return Hatali(hayvan.Hata!);
        }

        // "Randevu Al" sayfası ve POST /api/randevular ile AYNI servis metodu: kurallar tek yerde.
        var talep = new RandevuTalebi(hayvan.Veri, veterinerId, hizmetId, baslangicZamani);
        var sonuc = await _randevuServisi.OlusturAsync(sahipId, talep);
        if (!sonuc.Basarili)
        {
            return Hatali("Randevu oluşturulamadı: " + sonuc.Hata);
        }

        // Cevapta hayvan, hekim ve hizmet adları olsun diye randevu ilişkileriyle tekrar okunur.
        var randevu = await _randevuServisi.GetirAsync(sonuc.Veri!.Id);
        return Basarili(RandevuDto.Randevudan(randevu!));
    }

    // Anahtarın sahibi olan kullanıcının Id'si (web sitesindeki controller'larla aynı yöntem).
    private string SahipId(ClaimsPrincipal kullanici) => _kullaniciYoneticisi.GetUserId(kullanici)!;

    // Servis sonucunu MCP cevabına çevirir (REST API'de Ok() / Problem() neyse, burada bunlar):
    // başarılıysa veri JSON metni olarak döner; hatalıysa "isError: true" ile nedeni döner.
    // Asistan hatanın nedenini (ör. "Ayşe Yılmaz 10:00-10:20 arasında dolu") okuyup kullanıcıya anlatır.
    private static CallToolResult Basarili<T>(T veri) => new()
    {
        Content = [new TextContentBlock { Text = JsonSerializer.Serialize(veri, JsonAyarlari) }]
    };

    private static CallToolResult Hatali(string mesaj) => new()
    {
        IsError = true,
        Content = [new TextContentBlock { Text = mesaj }]
    };
}
