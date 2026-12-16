using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

// Klinik bilgileri (ad, adres, telefon, çalışma saatleri).
// Projede tek klinik olduğu için "ekle" ve "sil" yoktur: kayıt migration ile (seed) oluşur,
// admin sadece görüntüler ve düzenler.
[Authorize(Roles = Roller.Admin)]
public class KlinikController : Controller
{
    private readonly AppDbContext _db;

    public KlinikController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /Klinik
    public async Task<IActionResult> Index()
    {
        // Projede tek klinik var: ilk (ve tek) kaydı alıyoruz. Bu sınıftaki üç sorguda da OrderBy var,
        // çünkü OrderBy olmadan FirstOrDefault, EF Core'un "hangi satır gelir belli değil" uyarısını verir.
        var klinik = await _db.Klinikler.AsNoTracking().OrderBy(k => k.Id).FirstOrDefaultAsync();
        if (klinik is null)
        {
            return NotFound();
        }
        return View(klinik);
    }

    // GET: /Klinik/Duzenle
    [HttpGet]
    public async Task<IActionResult> Duzenle()
    {
        var klinik = await _db.Klinikler.OrderBy(k => k.Id).FirstOrDefaultAsync();
        if (klinik is null)
        {
            return NotFound();
        }
        return View(klinik);
    }

    // POST: /Klinik/Duzenle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle([Bind("Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik form)
    {
        // Modeldeki [Required], [Phone] gibi kurallar tek tek alanları kontrol eder.
        // İki alanı birbirine göre kontrol etmek (kapanış > açılış) için kendi kuralımızı ekliyoruz.
        if (form.KapanisSaati <= form.AcilisSaati)
        {
            ModelState.AddModelError(nameof(Klinik.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var klinik = await _db.Klinikler.OrderBy(k => k.Id).FirstOrDefaultAsync();
        if (klinik is null)
        {
            return NotFound();
        }

        klinik.Ad = form.Ad;
        klinik.Adres = form.Adres;
        klinik.Telefon = form.Telefon;
        klinik.AcilisSaati = form.AcilisSaati;
        klinik.KapanisSaati = form.KapanisSaati;
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
