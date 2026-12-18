using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers;

// Giriş, kayıt ve çıkış işlemleri.
// UserManager: kullanıcı oluşturma, rol ekleme. SignInManager: şifre kontrolü ve oturum çerezi.
public class HesapController : Controller
{
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly SignInManager<Kullanici> _girisYoneticisi;

    public HesapController(UserManager<Kullanici> kullaniciYoneticisi, SignInManager<Kullanici> girisYoneticisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _girisYoneticisi = girisYoneticisi;
    }

    // GET: /Hesap/Giris
    [HttpGet]
    public IActionResult Giris(string? donusUrl = null)
    {
        return View(new GirisViewModel { DonusUrl = donusUrl });
    }

    // POST: /Hesap/Giris
    [HttpPost]
    [ValidateAntiForgeryToken] // Sahte form gönderimlerine (CSRF) karşı koruma
    public async Task<IActionResult> Giris(GirisViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Önce e-postaya göre kullanıcıyı bul, sonra şifresini kontrol et.
        var kullanici = await _kullaniciYoneticisi.FindByEmailAsync(model.Eposta);
        if (kullanici is not null)
        {
            var sonuc = await _girisYoneticisi.PasswordSignInAsync(
                kullanici, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);

            if (sonuc.Succeeded)
            {
                // Sadece kendi sitemizin içindeki bir adrese geri dön (açık yönlendirme saldırısını önler).
                if (!string.IsNullOrEmpty(model.DonusUrl) && Url.IsLocalUrl(model.DonusUrl))
                {
                    return Redirect(model.DonusUrl);
                }
                return RedirectToAction("Index", "Home");
            }
        }

        // Hangi bilginin yanlış olduğunu söylemiyoruz (güvenlik için).
        ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        return View(model);
    }

    // GET: /Hesap/Kayit
    [HttpGet]
    public IActionResult Kayit()
    {
        return View();
    }

    // POST: /Hesap/Kayit
    // Kayıt olan herkes "Uye" (hayvan sahibi) rolünü alır. Admin ve veteriner hesaplarını sadece admin açar.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var kullanici = new Kullanici
        {
            UserName = model.Eposta,
            Email = model.Eposta,
            Ad = model.Ad,
            Soyad = model.Soyad,
            PhoneNumber = model.Telefon
        };

        var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre);
        if (sonuc.Succeeded)
        {
            await _kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Uye);
            await _girisYoneticisi.SignInAsync(kullanici, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        // Identity'nin hatalarını (ör. "bu e-posta zaten kayıtlı") forma yaz.
        // Distinct: kullanıcı adı = e-posta olduğu için aynı mesaj iki kez gelebilir, bir kez gösterilir.
        foreach (var mesaj in sonuc.Errors.Select(h => h.Description).Distinct())
        {
            ModelState.AddModelError(string.Empty, mesaj);
        }
        return View(model);
    }

    // POST: /Hesap/Cikis
    // Çıkış POST ile yapılır; böylece başka bir site bir link ile kullanıcıyı çıkış yaptıramaz.
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _girisYoneticisi.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // GET: /Hesap/ErisimEngellendi
    // Giriş yapmış ama rolü yetmeyen kullanıcı buraya gelir.
    [HttpGet]
    public IActionResult ErisimEngellendi()
    {
        return View();
    }
}
