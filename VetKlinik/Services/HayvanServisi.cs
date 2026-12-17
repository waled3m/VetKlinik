using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Dtos;

namespace VetKlinik.Services;

// IHayvanServisi'nin EF Core ile çalışan hali. Program.cs'te AddScoped ile kaydedilir.
public class HayvanServisi : IHayvanServisi
{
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

        // Yaklaşan aşılar: sonraki doz tarihi bugün veya ileride olanlar, en yakını en üstte.
        // (Sonraki doz tarihi boş olan aşı burada yer almaz.)
        // DayNumber: tarihin gün sayısı; iki tarihin farkı = aradaki gün sayısı.
        var yaklasan = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new YaklasanAsiDto(
                a.AsiAdi,
                a.SonrakiDozTarihi!.Value,
                a.SonrakiDozTarihi.Value.DayNumber - bugun.DayNumber))
            .ToList();

        return new AsiTakvimiDto(hayvan.Id, hayvan.Ad, gecmis, yaklasan);
    }
}
