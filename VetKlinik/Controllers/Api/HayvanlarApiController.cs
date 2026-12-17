using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Dtos;
using VetKlinik.Models.Enums;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// REST API: giriş yapan hayvan sahibinin (Uye) hayvanları ve aşı takvimi.
// Giriş yapılmamışsa 401, rolü Uye değilse 403 döner (bkz. Program.cs, çerez ayarları).
// Her sorgu giriş yapan kullanıcının Id'si ile yapılır: başkasının hayvanı görülemez.
[ApiController]
[Route("api/hayvanlar")]
[Authorize(Roles = Roller.Uye)]
public class HayvanlarApiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IHayvanServisi _hayvanServisi;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public HayvanlarApiController(AppDbContext db, IHayvanServisi hayvanServisi, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _db = db;
        _hayvanServisi = hayvanServisi;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // GET /api/hayvanlar  -> giriş yapan kullanıcının hayvanları
    [HttpGet]
    public async Task<List<HayvanDto>> Listele()
    {
        var sahipId = KullaniciId();

        // Tür, veritabanında sayı olarak tutulur; ekranda görünen adına (Köpek, Kuş ...) bellekte çevrilir.
        var hayvanlar = await _db.EvcilHayvanlar
            .AsNoTracking()
            .Where(e => e.SahipId == sahipId)
            .OrderBy(e => e.Ad)
            .ToListAsync();

        return hayvanlar.Select(e => new HayvanDto(e.Id, e.Ad, e.Tur.GorunenAd(), e.Irk)).ToList();
    }

    // GET /api/hayvanlar/3/asilar  -> hayvanın aşı geçmişi ve yaklaşan aşıları
    // Hayvan yoksa veya başkasınınsa 404: başkasının hayvanının var olduğu bile belli olmaz.
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var takvim = await _hayvanServisi.AsiTakvimiAsync(id, KullaniciId());
        if (takvim is null)
        {
            return Problem(detail: "Hayvan bulunamadı.", statusCode: StatusCodes.Status404NotFound);
        }

        return takvim;
    }

    private string KullaniciId() => _kullaniciYoneticisi.GetUserId(User)!;
}
