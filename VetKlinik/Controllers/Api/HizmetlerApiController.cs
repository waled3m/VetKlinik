using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// REST API: klinik hizmetleri ve bir hizmet için uygun (boş) saatler. Herkese açık.
[ApiController]
[Route("api/hizmetler")]
public class HizmetlerApiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IRandevuServisi _randevuServisi;

    public HizmetlerApiController(AppDbContext db, IRandevuServisi randevuServisi)
    {
        _db = db;
        _randevuServisi = randevuServisi;
    }

    // GET /api/hizmetler  -> bütün hizmetler (süre ve ücretleriyle)
    [HttpGet]
    public async Task<List<HizmetDto>> Listele()
    {
        return await _db.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret))
            .ToListAsync();
    }

    // GET /api/hizmetler/2/uygun-saatler?tarih=2026-12-21
    // Seçilen tarihte, seçilen hizmet için uygun hekimler ve boş saatleri.
    //   200: liste (boş saati olan hekim yoksa boş liste [])
    //   400: tarih verilmemiş, yanlış biçimde veya geçmişte
    //   404: böyle bir hizmet yok
    [HttpGet("{id:int}/uygun-saatler")]
    public async Task<ActionResult<List<UygunVeterinerDto>>> UygunSaatler(
        int id,
        [Required(ErrorMessage = "tarih parametresi zorunludur (ör. ?tarih=2026-12-21).")] DateOnly? tarih)
    {
        // Adresteki hizmet (kaynak) yoksa 404.
        if (!await _db.Hizmetler.AnyAsync(h => h.Id == id))
        {
            return Problem(detail: "Hizmet bulunamadı.", statusCode: StatusCodes.Status404NotFound);
        }

        // Asıl iş servis katmanında: MCP aracı (uygun_saatler) da aynı metodu çağıracak.
        var sonuc = await _randevuServisi.UygunSaatlerAsync(id, tarih!.Value);
        if (!sonuc.Basarili)
        {
            return Problem(detail: sonuc.Hata, statusCode: StatusCodes.Status400BadRequest);
        }

        return sonuc.Veri!;
    }
}
