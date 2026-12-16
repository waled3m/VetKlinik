using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

// Klinik hizmetlerinin yönetimi (CRUD: listele, ekle, düzenle, sil).
// Sınıfın üstündeki [Authorize] yüzünden her işlem sadece Admin'e açıktır;
// sadece hizmet listesi [AllowAnonymous] ile herkese açılmıştır (ziyaretçiler fiyatları görebilsin).
[Authorize(Roles = Roller.Admin)]
public class HizmetlerController : Controller
{
    private readonly AppDbContext _db;

    // Hizmet adlarını Türkçe harf kurallarıyla karşılaştırmak için (bkz. AyniAdKontrolu).
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    // AppDbContext'i biz oluşturmuyoruz; Program.cs'de kaydettiğimiz için
    // ASP.NET Core onu constructor'a kendisi verir (Dependency Injection).
    public HizmetlerController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /Hizmetler
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        // LINQ: hizmetleri ada göre sıralayıp listeye çevir.
        // AsNoTracking: sadece okuyacağımız için EF değişiklik takibi yapmasın (daha hızlı).
        var hizmetler = await _db.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .ToListAsync();

        return View(hizmetler);
    }

    // GET: /Hizmetler/Ekle
    [HttpGet]
    public IActionResult Ekle()
    {
        return View(new Hizmet { SureDakika = 30 });
    }

    // POST: /Hizmetler/Ekle
    // [Bind]: formdan sadece bu alanları al. Kötü niyetli biri forma başka alan eklese bile
    // (ör. Id) dikkate alınmaz. Bu saldırının adı "overposting"tir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle([Bind("Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
    {
        await AyniAdKontrolu(hizmet);

        if (!ModelState.IsValid)
        {
            return View(hizmet);
        }

        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();

        // TempData: bir sonraki sayfaya (yönlendirme sonrası) tek seferlik mesaj taşır.
        TempData["Basari"] = $"\"{hizmet.Ad}\" hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Hizmetler/Duzenle/5
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null)
        {
            return NotFound();
        }
        return View(hizmet);
    }

    // POST: /Hizmetler/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
    {
        // Adresteki id ile formdaki id aynı olmalı.
        if (id != hizmet.Id)
        {
            return BadRequest();
        }

        await AyniAdKontrolu(hizmet);

        if (!ModelState.IsValid)
        {
            return View(hizmet);
        }

        var mevcut = await _db.Hizmetler.FindAsync(id);
        if (mevcut is null)
        {
            return NotFound();
        }

        // Veritabanından gelen kaydın alanlarını formdaki değerlerle güncelle.
        // Not: eski randevuların ücreti değişmez, çünkü randevu oluşurken ücret randevuya kopyalanır.
        mevcut.Ad = hizmet.Ad;
        mevcut.Aciklama = hizmet.Aciklama;
        mevcut.SureDakika = hizmet.SureDakika;
        mevcut.Ucret = hizmet.Ucret;
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"\"{mevcut.Ad}\" hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Hizmetler/Sil/5  -> silmeden önce onay sayfası
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet is null)
        {
            return NotFound();
        }

        // Onay sayfasında uyarı gösterebilmek için bu hizmete bağlı randevu sayısı.
        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    // POST: /Hizmetler/Sil/5
    // ActionName("Sil"): C#'ta aynı parametreli iki Sil metodu olamayacağı için metodun adı farklı,
    // ama adres yine /Hizmetler/Sil olarak kalır.
    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnaylandi(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null)
        {
            return NotFound();
        }

        // AppDbContext'te Randevu -> Hizmet ilişkisi Restrict: randevusu olan hizmet silinemez.
        // Veritabanı hatası almadan önce kendimiz kontrol edip anlaşılır bir mesaj veriyoruz.
        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = $"\"{hizmet.Ad}\" hizmetine ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"\"{hizmet.Ad}\" hizmeti silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Aynı adda ikinci bir hizmet olmasın (büyük/küçük harf farkı gözetmeden).
    // Düzenlemede kaydın kendisi hariç tutulur (h.Id != hizmet.Id).
    private async Task AyniAdKontrolu(Hizmet hizmet)
    {
        // Ad boş gönderildiyse zaten [Required] hatası verilecek; burada kontrol etmeye gerek yok.
        if (string.IsNullOrWhiteSpace(hizmet.Ad))
        {
            return;
        }

        // Karşılaştırma SQLite'ta değil, C#'ta yapılır. Çünkü SQLite'ın lower() fonksiyonu sadece İngilizce
        // harfleri (A-Z) küçültür; Ç, Ş, İ, Ö, Ü, Ğ olduğu gibi kalır. Eskiden karşılaştırma SQLite'ta yapıldığı için
        // "Çip Uygulaması" adı iki kez eklenebiliyordu. Hizmet sayısı az olduğu için adları çekmek sorun değil.
        var digerAdlar = await _db.Hizmetler
            .Where(h => h.Id != hizmet.Id)
            .Select(h => h.Ad)
            .ToListAsync();

        // Türkçe kurallarıyla, büyük/küçük harf farkı gözetmeden karşılaştır: "ÇİP" = "çip", "KISA" = "kısa".
        var ad = hizmet.Ad.Trim();
        var varMi = digerAdlar.Any(a => string.Compare(a.Trim(), ad, Turkce, CompareOptions.IgnoreCase) == 0);

        if (varMi)
        {
            ModelState.AddModelError(nameof(Hizmet.Ad), "Bu adda bir hizmet zaten var.");
        }
    }
}
