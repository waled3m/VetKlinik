using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Models.Dtos;
using VetKlinik.Models.Enums;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// REST API: hayvan sahibinin (Uye) randevu oluşturması ve randevusunu görmesi.
// Randevu kuralları (çakışma, çalışma saati, hizmet kontrolü) burada YAZILMAZ: "Randevu Al" sayfası
// ile aynı servis metodu (IRandevuServisi.OlusturAsync) çağrılır. Kurallar tek yerde.
[ApiController]
[Route("api/randevular")]
[Authorize(Roles = Roller.Uye)]
public class RandevularApiController : ControllerBase
{
    private readonly IRandevuServisi _randevuServisi;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public RandevularApiController(IRandevuServisi randevuServisi, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _randevuServisi = randevuServisi;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // POST /api/randevular   gövde (JSON): { "evcilHayvanId": 1, "veterinerId": 1, "hizmetId": 2, "baslangicZamani": "2026-12-21T10:00" }
    //   201 Created: randevu "Bekliyor" durumunda oluştu; Location başlığında yeni randevunun adresi var
    //   400 Bad Request: gövde eksik/hatalı veya kural ihlali (çakışma, çalışma saati dışı ...); nedeni "detail" alanında
    [HttpPost]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto istek)
    {
        // Buraya gelindiyse gövde geçerlidir ([ApiController], RandevuOlusturDto'daki kuralları önceden kontrol etti).
        var talep = new RandevuTalebi(istek.EvcilHayvanId, istek.VeterinerId, istek.HizmetId, istek.BaslangicZamani!.Value);
        var sonuc = await _randevuServisi.OlusturAsync(KullaniciId(), talep);

        if (!sonuc.Basarili)
        {
            return Problem(detail: sonuc.Hata, statusCode: StatusCodes.Status400BadRequest);
        }

        // Cevapta hayvan, veteriner ve hizmet adları da olsun diye randevu ilişkileriyle tekrar okunur.
        var randevu = await _randevuServisi.GetirAsync(sonuc.Veri!.Id);

        // CreatedAtAction: 201 durum kodu + Location: /api/randevular/{id} başlığı + randevunun kendisi.
        return CreatedAtAction(nameof(Getir), new { id = randevu!.Id }, DtoyaCevir(randevu));
    }

    // GET /api/randevular/12  -> kendi randevusu; yoksa veya başkasınınsa 404
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await _randevuServisi.GetirAsync(id);
        if (randevu is null || randevu.EvcilHayvan?.SahipId != KullaniciId())
        {
            return Problem(detail: "Randevu bulunamadı.", statusCode: StatusCodes.Status404NotFound);
        }

        return DtoyaCevir(randevu);
    }

    private string KullaniciId() => _kullaniciYoneticisi.GetUserId(User)!;

    private static RandevuDto DtoyaCevir(Randevu r) => new(
        r.Id,
        r.EvcilHayvan?.Ad ?? "",
        r.Veteriner?.AdSoyad ?? "",
        r.Hizmet?.Ad ?? "",
        r.BaslangicZamani,
        r.SureDakika,
        r.Ucret,
        r.Durum.GorunenAd());
}
