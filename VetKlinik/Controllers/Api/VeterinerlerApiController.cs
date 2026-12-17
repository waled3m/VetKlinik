using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Dtos;

namespace VetKlinik.Controllers.Api;

// REST API: veteriner hekimler. Herkese açık (giriş gerekmez).
// [ApiController]: gelen veriyi otomatik doğrular, geçersizse 400 döner; cevaplar JSON olur.
// ControllerBase: View (HTML sayfa) desteği olmayan, sadece veri döndüren controller.
// [Route]: bu controller'ın adresleri /api/veterinerler ile başlar.
[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly AppDbContext _db;

    public VeterinerlerApiController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/veterinerler                         -> bütün veteriner hekimler
    // GET /api/veterinerler?hizmetId=3              -> sadece 3 numaralı hizmeti verenler
    // GET /api/veterinerler?hizmetId=3&uzmanlikId=1 -> hem o hizmeti veren hem o alanda uzman olanlar
    // Parametreler adresteki "?..." kısmından (query string) okunur; verilmezse null olur.
    [HttpGet]
    public async Task<List<VeterinerDto>> Listele(int? hizmetId, int? uzmanlikId)
    {
        // LINQ ile filtreleme: sorgu adım adım kurulur, filtre sadece parametre verildiyse eklenir.
        // ToListAsync çağrılana kadar veritabanına gidilmez; filtreler SQL'deki WHERE kısmına çevrilir.
        IQueryable<Veteriner> sorgu = _db.Veterinerler.AsNoTracking();

        if (hizmetId is not null)
        {
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
        }

        if (uzmanlikId is not null)
        {
            sorgu = sorgu.Where(v => v.UzmanlikAlanlari.Any(u => u.Id == uzmanlikId));
        }

        // Metot List döndürdüğü için ASP.NET Core cevabı 200 OK + JSON olarak gönderir.
        return await DtoyaCevir(sorgu.OrderBy(v => v.Ad).ThenBy(v => v.Soyad)).ToListAsync();
    }

    // GET /api/veterinerler/5  -> tek veteriner; yoksa 404 Not Found
    // {id:int}: adresteki değer sayı olmalı (/api/veterinerler/abc bu metoda gelmez).
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var veteriner = await DtoyaCevir(_db.Veterinerler.AsNoTracking().Where(v => v.Id == id))
            .FirstOrDefaultAsync();

        if (veteriner is null)
        {
            // Problem(): hata cevabının standart JSON biçimi (ProblemDetails): status, title, detail ...
            return Problem(detail: "Veteriner bulunamadı.", statusCode: StatusCodes.Status404NotFound);
        }

        return veteriner; // ActionResult<T>: nesne döndürülünce 200 OK
    }

    // Veteriner sorgusunu DTO sorgusuna çevirir. Select SQL'e çevrildiği için veritabanından
    // sadece gereken sütunlar (ad, soyad, uzmanlık ve hizmet adları) gelir; KullaniciId gibi alanlar gelmez.
    // AsSplitQuery: iki liste (uzmanlıklar, hizmetler) tek dev sorgu yerine ayrı sorgularla getirilir.
    private static IQueryable<VeterinerDto> DtoyaCevir(IQueryable<Veteriner> sorgu)
    {
        return sorgu
            .AsSplitQuery()
            .Select(v => new VeterinerDto(
                v.Id,
                v.Ad + " " + v.Soyad,
                v.UzmanlikAlanlari.OrderBy(u => u.Ad).Select(u => u.Ad).ToList(),
                v.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad).ToList()));
    }
}
