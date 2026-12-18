using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db)
    {
        _db = db;
    }

    // GET: / (ana sayfa, herkese açık)
    public async Task<IActionResult> Index()
    {
        var model = new AnaSayfaViewModel
        {
            // Projede tek klinik var: ilk (ve tek) kaydı alıyoruz.
            // OrderBy olmadan FirstOrDefault "hangi satır gelir belli değil" uyarısı verir.
            Klinik = await _db.Klinikler.AsNoTracking().OrderBy(k => k.Id).FirstOrDefaultAsync(),

            // Ana sayfada en fazla 6 hizmet gösterilir; tamamı "Tüm Hizmetler" sayfasında.
            Hizmetler = await _db.Hizmetler
                .AsNoTracking()
                .OrderBy(h => h.Ad)
                .Take(6)
                .ToListAsync(),

            // Include: veterinerle birlikte uzmanlık alanlarını da tek sorguda getir (kartlarda rozet olarak gösterilir).
            Veterinerler = await _db.Veterinerler
                .AsNoTracking()
                .Include(v => v.UzmanlikAlanlari)
                .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
                .ToListAsync()
        };

        return View(model);
    }

    // GET: /Home/Durum?kod=404
    // 404 (bulunamadı), 400 (geçersiz istek) gibi içi boş cevaplarda gösterilen Türkçe sayfa.
    // Program.cs'teki UseStatusCodePagesWithReExecute isteği buraya yönlendirir; durum kodu (404 ...) aynı kalır.
    public IActionResult Durum(int kod)
    {
        // Sayfa adres çubuğundan doğrudan açılırsa kod gelmez (0): "bulunamadı" gibi davran.
        if (kod == 0)
        {
            kod = StatusCodes.Status404NotFound;
            Response.StatusCode = kod;
        }

        ViewBag.Kod = kod;
        return View();
    }

    // Beklenmeyen bir hata (exception) olunca gösterilen sayfa. Sadece Development dışında kullanılır
    // (Development'ta ASP.NET Core'un ayrıntılı hata sayfası çıkar), bkz. Program.cs UseExceptionHandler.
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
