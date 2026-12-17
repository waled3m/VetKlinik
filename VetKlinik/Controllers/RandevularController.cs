using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Enums;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Klinik tarafının randevu ekranı. Aynı sayfaları iki rol kullanır:
//  - Admin: bütün randevuları görür, bekleyenleri onaylar veya reddeder.
//  - Veteriner: sadece KENDİ randevularını görür, onaylar veya reddeder, muayene notu yazar.
// (Hayvan sahibinin randevu ekranı ayrıdır: RandevularimController.)
// Roles = "Admin,Veteriner": virgül "veya" demektir, iki rolden birine sahip olmak yeterli.
[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
public class RandevularController : Controller
{
    private readonly IRandevuServisi _randevuServisi;
    private readonly AppDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public RandevularController(IRandevuServisi randevuServisi, AppDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _randevuServisi = randevuServisi;
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // GET: /Randevular  veya  /Randevular?durum=Bekliyor  (sayfadaki durum sekmeleri)
    [HttpGet]
    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        var (yetkili, veterinerId) = await IslemKapsami();
        if (!yetkili)
        {
            return Forbid();
        }

        var model = new RandevuListesiViewModel
        {
            SeciliDurum = durum,
            Randevular = await _randevuServisi.ListeleAsync(veterinerId, durum),
            DurumSayilari = await _randevuServisi.DurumSayilariAsync(veterinerId)
        };
        return View(model);
    }

    // POST: /Randevular/Onayla/5?durum=Bekliyor  (durum: işlemden sonra aynı sekmeye dönmek için)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, RandevuDurumu? durum)
    {
        var (yetkili, veterinerId) = await IslemKapsami();
        if (!yetkili)
        {
            return Forbid();
        }

        var sonuc = await _randevuServisi.OnaylaAsync(id, veterinerId);
        SonucuBildir(sonuc, "Randevu onaylandı.");
        return RedirectToAction(nameof(Index), new { durum });
    }

    // POST: /Randevular/Reddet/5?durum=Bekliyor
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, RandevuDurumu? durum)
    {
        var (yetkili, veterinerId) = await IslemKapsami();
        if (!yetkili)
        {
            return Forbid();
        }

        var sonuc = await _randevuServisi.ReddetAsync(id, veterinerId);
        SonucuBildir(sonuc, "Randevu reddedildi.");
        return RedirectToAction(nameof(Index), new { durum });
    }

    // GET: /Randevular/Muayene/5  -> veterinerin muayene notu yazdığı sayfa
    // Sınıftaki [Authorize] (Admin veya Veteriner) ile buradaki [Authorize] (Veteriner) BİRLİKTE geçerlidir:
    // yani bu sayfaya sadece veteriner girebilir. Muayene notu tıbbi bilgidir; onu muayeneyi yapan veteriner yazar.
    [HttpGet]
    [Authorize(Roles = Roller.Veteriner)]
    public async Task<IActionResult> Muayene(int id)
    {
        var veterinerId = await GirisYapanVeterinerinId();
        var model = new MuayeneViewModel();
        if (veterinerId is null || !await MuayeneSayfasiniDoldur(id, veterinerId.Value, model))
        {
            return NotFound();
        }

        // Not daha önce yazılmışsa (düzeltme) kutu dolu gelsin.
        model.MuayeneNotu = model.Randevu.MuayeneNotu;
        return View(model);
    }

    // POST: /Randevular/Muayene/5
    // [Bind]: formdan sadece MuayeneNotu alınır; randevunun diğer bilgileri formla değiştirilemez.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Veteriner)]
    public async Task<IActionResult> Muayene(int id, [Bind("MuayeneNotu")] MuayeneViewModel form)
    {
        var veterinerId = await GirisYapanVeterinerinId();
        if (veterinerId is null || !await MuayeneSayfasiniDoldur(id, veterinerId.Value, form))
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var sonuc = await _randevuServisi.MuayeneNotuKaydetAsync(id, veterinerId.Value, form.MuayeneNotu);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = $"{form.Randevu.EvcilHayvan?.Ad} için muayene notu kaydedildi, randevu tamamlandı.";
                return RedirectToAction(nameof(Index), new { durum = RandevuDurumu.Tamamlandi });
            }

            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        return View(form);
    }

    // GET: /Randevular/Sil/5  -> silmeden önce onay sayfası
    // Sınıftaki [Authorize] (Admin veya Veteriner) + buradaki [Authorize] (Admin) = sadece admin silebilir.
    [HttpGet]
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Sil(int id)
    {
        var randevu = await _randevuServisi.GetirAsync(id);
        if (randevu is null)
        {
            return NotFound();
        }
        return View(randevu);
    }

    // POST: /Randevular/Sil/5
    // ActionName("Sil"): GET ve POST metotlarının parametreleri aynı (int id) olduğu için C#'ta adları farklı,
    // ama adres yine /Randevular/Sil olarak kalır.
    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> SilOnaylandi(int id)
    {
        var sonuc = await _randevuServisi.SilAsync(id);
        SonucuBildir(sonuc, "Randevu silindi.");
        return RedirectToAction(nameof(Index));
    }

    // ==================== Yardımcı metotlar ====================

    // Giriş yapan kullanıcının hesabına bağlı Veteriner kaydının Id'si (bağlı kayıt yoksa null).
    // Bağlantı, admin veterinere hesap açtığında kurulur (Veteriner.KullaniciId).
    private async Task<int?> GirisYapanVeterinerinId()
    {
        var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
        if (kullaniciId is null)
        {
            // Olmamalı ([Authorize] giriş zorunlu tutuyor); yine de null ile arama yapılırsa
            // "hesabı olmayan veteriner" bulunurdu, o yüzden burada duruyoruz.
            return null;
        }

        return await _db.Veterinerler
            .Where(v => v.KullaniciId == kullaniciId)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync();
    }

    // Giriş yapan kişi hangi randevularda işlem yapabilir?
    //   Admin     -> (true, null)       : hepsinde (servis null'ı "bütün randevular" diye anlar)
    //   Veteriner -> (true, kendi Id'si): sadece kendi randevularında
    // Hesabı bir veteriner kaydına bağlı değilse -> (false, null): hiçbirinde.
    // Bu son kontrol önemli: null "hepsi" demek olduğu için bağlı olmayan hesap admin gibi davranmamalı.
    private async Task<(bool Yetkili, int? VeterinerId)> IslemKapsami()
    {
        if (User.IsInRole(Roller.Admin))
        {
            return (true, null);
        }

        var veterinerId = await GirisYapanVeterinerinId();
        return (veterinerId is not null, veterinerId);
    }

    // Muayene sayfasında gösterilenler: randevu, hayvanın önceki muayeneleri ve aşıları.
    // Randevu yoksa veya bu veterinere ait değilse false döner (sayfa 404 verir).
    private async Task<bool> MuayeneSayfasiniDoldur(int randevuId, int veterinerId, MuayeneViewModel model)
    {
        var randevu = await _randevuServisi.GetirAsync(randevuId);
        if (randevu is null || randevu.VeterinerId != veterinerId)
        {
            return false;
        }

        model.Randevu = randevu;

        // Bu randevu zaten tamamlanmışsa (not düzeltiliyorsa) kendisi "önceki muayeneler" listesinde görünmesin.
        var gecmis = await _randevuServisi.MuayeneGecmisiAsync(randevu.EvcilHayvanId);
        model.OncekiMuayeneler = gecmis.Where(r => r.Id != randevu.Id).ToList();

        model.Asilar = await _db.AsiKayitlari
            .AsNoTracking()
            .Where(a => a.EvcilHayvanId == randevu.EvcilHayvanId)
            .OrderByDescending(a => a.UygulamaTarihi)
            .ToListAsync();

        return true;
    }

    // Servisin sonucunu sayfanın üstündeki yeşil (başarı) veya kırmızı (hata) mesaja çevirir.
    private void SonucuBildir(IslemSonucu sonuc, string basariMesaji)
    {
        if (sonuc.Basarili)
        {
            TempData["Basari"] = basariMesaji;
        }
        else
        {
            TempData["Hata"] = sonuc.Hata;
        }
    }
}
