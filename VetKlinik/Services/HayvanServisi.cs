using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Dtos;

namespace VetKlinik.Services;

// IHayvanServisi'nin EF Core ile çalışan hali. Program.cs'te AddScoped ile kaydedilir.
public class HayvanServisi : IHayvanServisi
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly AppDbContext _db;

    public HayvanServisi(AppDbContext db)
    {
        _db = db;
    }

    public async Task<AsiTakvimiDto?> AsiTakvimiAsync(int hayvanId, string sahipId)
    {
        // Hayvan, sahibiyle birlikte aranır: başkasının hayvanının Id'si verilse bile bulunamaz.
        var hayvan = await _db.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Id == hayvanId && e.SahipId == sahipId);

        if (hayvan is null)
        {
            return null;
        }

        var bugun = DateOnly.FromDateTime(DateTime.Today);

        // Geçmiş aşılar: yapılan bütün aşılar, en yenisi en üstte.
        var gecmis = hayvan.AsiKayitlari
            .OrderByDescending(a => a.UygulamaTarihi)
            .Select(a => new AsiDto(a.AsiAdi, a.UygulamaTarihi, a.SonrakiDozTarihi, a.Not))
            .ToList();

        // Yaklaşan aşılar: her aşının SADECE en son yapılan kaydına bakılır. Örn: kuduz aşısı yenilendiyse eski kaydın
        // "sonraki doz" tarihi artık geçersizdir (o doz yapıldı); geçerli olan yeni kaydın tarihidir.
        // Sonra: sonraki doz tarihi bugün veya ileride olanlar, en yakını en üstte. (Sonraki doz tarihi boş olan aşı yer almaz.)
        // DayNumber: tarihin gün sayısı; iki tarihin farkı = aradaki gün sayısı.
        var yaklasan = hayvan.AsiKayitlari
            .GroupBy(a => a.AsiAdi.Trim().ToLower(Turkce)) // aynı aşının kayıtları bir grupta ("Kuduz" = "kuduz")
            .Select(g => g.MaxBy(a => a.UygulamaTarihi)!)   // her gruptan en son yapılan kayıt
            .Where(a => a.SonrakiDozTarihi >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new YaklasanAsiDto(
                a.AsiAdi,
                a.SonrakiDozTarihi!.Value,
                a.SonrakiDozTarihi.Value.DayNumber - bugun.DayNumber))
            .ToList();

        return new AsiTakvimiDto(hayvan.Id, hayvan.Ad, gecmis, yaklasan);
    }

    public async Task<IslemSonucu<int>> AdlaHayvanBulAsync(string sahipId, string hayvanAdi)
    {
        var aranan = (hayvanAdi ?? "").Trim();
        if (aranan.Length == 0)
        {
            return IslemSonucu<int>.Hatali("Hayvan adı boş olamaz.");
        }

        // Sahibin hayvanları (az sayıda) çekilir ve karşılaştırma C#'ta yapılır:
        // SQLite'ın lower() fonksiyonu Türkçe harfleri (Ç, Ş, İ ...) küçültmez.
        var hayvanlar = await _db.EvcilHayvanlar
            .AsNoTracking()
            .Where(e => e.SahipId == sahipId)
            .Select(e => new { e.Id, e.Ad })
            .ToListAsync();

        if (hayvanlar.Count == 0)
        {
            return IslemSonucu<int>.Hatali("Kayıtlı hayvanınız yok. Önce web sitesindeki \"Hayvanlarım\" sayfasından hayvan ekleyin.");
        }

        // Türkçe kurallarıyla, büyük/küçük harf farkı gözetmeden: "pamuk" = "PAMUK", "karabaş" = "KARABAŞ".
        var eslesenler = hayvanlar
            .Where(h => string.Compare(h.Ad.Trim(), aranan, Turkce, CompareOptions.IgnoreCase) == 0)
            .ToList();

        if (eslesenler.Count == 1)
        {
            return IslemSonucu<int>.Tamam(eslesenler[0].Id);
        }

        if (eslesenler.Count > 1)
        {
            return IslemSonucu<int>.Hatali(
                $"\"{aranan}\" adında birden fazla hayvanınız var. Lütfen web sitesinden birinin adını değiştirin.");
        }

        var adlar = hayvanlar.Select(h => h.Ad).Order(StringComparer.Create(Turkce, ignoreCase: true));
        return IslemSonucu<int>.Hatali(
            $"\"{aranan}\" adında bir hayvanınız bulunamadı. Kayıtlı hayvanlarınız: {string.Join(", ", adlar)}.");
    }
}
