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

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
