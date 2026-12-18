using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Dtos;
using VetKlinik.Models.Enums;

namespace VetKlinik.Controllers.Api;

// REST API: yönetim raporları. Sadece Admin.
[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarApiController : ControllerBase
{
    private readonly AppDbContext _db;

    public RaporlarApiController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/raporlar/hizmetler                                       -> bütün zamanlar
    // GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31 -> sadece bu tarihler arası
    // Hizmet türüne göre randevu sayısı ve ciro raporu.
    [HttpGet("hizmetler")]
    public async Task<ActionResult<List<HizmetRaporDto>>> Hizmetler(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic is not null && bitis is not null && bitis < baslangic)
        {
            return Problem(detail: "Bitiş tarihi başlangıç tarihinden önce olamaz.", statusCode: StatusCodes.Status400BadRequest);
        }

        // İptal edilen ve reddedilen randevular rapora girmez (gerçekleşmeyecek randevular).
        IQueryable<Randevu> sorgu = _db.Randevular
            .AsNoTracking()
            .Where(r => r.Durum != RandevuDurumu.IptalEdildi && r.Durum != RandevuDurumu.Reddedildi);

        // Tarih filtreleri sadece verildiyse eklenir.
        if (baslangic is not null)
        {
            var ilkAn = baslangic.Value.ToDateTime(TimeOnly.MinValue); // başlangıç gününün 00:00'ı
            sorgu = sorgu.Where(r => r.BaslangicZamani >= ilkAn);
        }

        // bitis takvimin son günü (9999-12-31) ise "ertesi gün" hesaplanamaz (hata verir);
        // zaten her randevuyu kapsar, o yüzden bu durumda filtre eklenmez.
        if (bitis is not null && bitis < DateOnly.MaxValue)
        {
            var sonrakiGun = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue); // bitiş günü dahil
            sorgu = sorgu.Where(r => r.BaslangicZamani < sonrakiGun);
        }

        // LINQ GroupBy: randevuları hizmete göre gruplar; her grup için sayı ve toplam hesaplanır.
        // Bütün bu hesap veritabanında yapılır. SQL karşılığı (özet):
        //   SELECT HizmetId, Ad, COUNT(*), COUNT(CASE WHEN Durum = 3 ...), SUM(CASE WHEN Durum = 3 THEN Ucret END)
        //   FROM Randevular JOIN Hizmetler ... WHERE ... GROUP BY HizmetId, Ad
        var rapor = await sorgu
            .GroupBy(r => new { r.HizmetId, r.Hizmet!.Ad })
            .Select(g => new HizmetRaporDto(
                g.Key.HizmetId,
                g.Key.Ad,
                g.Count(),                                         // randevu sayısı
                g.Count(r => r.Durum == RandevuDurumu.Tamamlandi), // tamamlanan randevu sayısı
                // Ciro: sadece tamamlanan randevuların ücreti (bekleyen/onaylı randevunun ücreti henüz alınmadı).
                g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)))
            .ToListAsync();

        // Sıralama (ciroya göre çoktan aza) bellekte yapılır: SQLite'ta decimal türü olmadığı için EF Core
        // decimal'a göre ORDER BY yapamaz. Satır sayısı hizmet sayısı kadar (birkaç satır), sorun değil.
        return rapor
            .OrderByDescending(r => r.Ciro)
            .ThenByDescending(r => r.RandevuSayisi)
            .ToList();
    }
}
