using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Hayvan sahibinin (Uye) randevu alma, randevularını görme ve iptal etme sayfaları.
// İş kuralları (çakışma, çalışma saati, hizmet kontrolü) burada DEĞİL, IRandevuServisi'nde.
// Controller'ın işi: formu almak, servisi çağırmak, sonucu ekranda göstermek.
[Authorize(Roles = Roller.Uye)]
public class RandevularimController : Controller
{
    private readonly IRandevuServisi _randevuServisi;
    private readonly AppDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    // Dependency Injection: servis Program.cs'te kaydedildiği için ASP.NET Core onu buraya kendisi verir.
    public RandevularimController(IRandevuServisi randevuServisi, AppDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _randevuServisi = randevuServisi;
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // GET: /Randevularim
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var randevular = await _randevuServisi.SahibinRandevulariAsync(KullaniciId());
        return View(randevular);
    }

    // GET: /Randevularim/Al  veya  /Randevularim/Al?hayvanId=3 (hayvan detay sayfasından gelince hayvan seçili gelir)
    [HttpGet]
    public async Task<IActionResult> Al(int? hayvanId)
    {
        var form = new RandevuAlViewModel { EvcilHayvanId = hayvanId ?? 0 };
        await SecenekleriDoldur(form);

        if (form.Hayvanlar.Count == 0)
        {
            TempData["Hata"] = "Randevu alabilmek için önce bir hayvan eklemelisin.";
            return RedirectToAction("Ekle", "Hayvanlarim");
        }

        return View(form);
    }

    // POST: /Randevularim/Al
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Al([Bind("EvcilHayvanId,VeterinerId,HizmetId,BaslangicZamani")] RandevuAlViewModel form)
    {
        if (ModelState.IsValid)
        {
            var talep = new RandevuTalebi(form.EvcilHayvanId, form.VeterinerId, form.HizmetId, form.BaslangicZamani!.Value);
            var sonuc = await _randevuServisi.OlusturAsync(KullaniciId(), talep);

            if (sonuc.Basarili)
            {
                var randevu = sonuc.Veri!;
                TempData["Basari"] = $"Randevun {randevu.BaslangicZamani:dd.MM.yyyy HH:mm} için oluşturuldu. " +
                                     "Klinik onayladığında durumu \"Onaylandı\" olacak.";
                return RedirectToAction(nameof(Index));
            }

            // Servisin verdiği hata mesajı formun üstünde gösterilir.
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        await SecenekleriDoldur(form);
        return View(form);
    }

    // POST: /Randevularim/Iptal/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await _randevuServisi.IptalEtAsync(id, KullaniciId());

        if (sonuc.Basarili)
        {
            TempData["Basari"] = "Randevu iptal edildi.";
        }
        else
        {
            TempData["Hata"] = sonuc.Hata;
        }
        return RedirectToAction(nameof(Index));
    }

    private string KullaniciId() => _kullaniciYoneticisi.GetUserId(User)!;

    // Açılır menüler için: kullanıcının hayvanları, veterinerler (hizmet + saatleriyle) ve hizmetler.
    private async Task SecenekleriDoldur(RandevuAlViewModel form)
    {
        var sahipId = KullaniciId();
        form.Hayvanlar = await _db.EvcilHayvanlar
            .AsNoTracking()
            .Where(e => e.SahipId == sahipId)
            .OrderBy(e => e.Ad)
            .ToListAsync();

        // Çalışma saati olmayan veterinere randevu alınamayacağı için listede göstermiyoruz.
        form.Veterinerler = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .AsSplitQuery()
            .Where(v => v.MusaitlikSaatleri.Any() && v.Hizmetler.Any())
            .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .ToListAsync();

        form.Hizmetler = await _db.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .ToListAsync();
    }
}
