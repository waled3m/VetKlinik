using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers;

// Veteriner yönetimi: listele, ekle, düzenle, sil + her veterinerin haftalık çalışma saatleri.
// Hizmetler sayfasındaki gibi her işlem sadece Admin'e açık; sadece liste herkese açık
// (ziyaretçiler veterinerleri, uzmanlıklarını ve çalışma saatlerini görebilsin).
[Authorize(Roles = Roller.Admin)]
public class VeterinerlerController : Controller
{
    private readonly AppDbContext _db;

    public VeterinerlerController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /Veterinerler
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        // Include: ilişkili tabloları da getir (uzmanlıklar, hizmetler, çalışma saatleri).
        // AsSplitQuery: üç listeyi tek büyük JOIN yerine ayrı ayrı sorgularla getirir.
        // Tek sorguda her veteriner satırı (uzmanlık x hizmet x saat) kadar tekrarlanırdı.
        var veterinerler = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .AsSplitQuery()
            .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .ToListAsync();

        return View(veterinerler);
    }

    // GET: /Veterinerler/Ekle
    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        var form = new VeterinerFormViewModel();
        await SecenekleriDoldur(form);
        return View(form);
    }

    // POST: /Veterinerler/Ekle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle([Bind("Ad,Soyad,Telefon,SeciliUzmanlikIdleri,SeciliHizmetIdleri")] VeterinerFormViewModel form)
    {
        var uzmanliklar = await SeciliUzmanliklariGetir(form.SeciliUzmanlikIdleri);
        var hizmetler = await SeciliHizmetleriGetir(form.SeciliHizmetIdleri);
        HizmetSecimiKontrolu(hizmetler);

        if (!ModelState.IsValid)
        {
            // Sayfa tekrar gösterileceği için onay kutusu seçeneklerini yeniden yükle.
            await SecenekleriDoldur(form);
            return View(form);
        }

        var veteriner = new Veteriner
        {
            Ad = form.Ad,
            Soyad = form.Soyad,
            Telefon = form.Telefon,
            // Çoka-çok: listeye eklenen kayıtlar için EF ara tabloya (VeterinerUzmanliklari,
            // VeterinerHizmetleri) satırları kendisi yazar.
            UzmanlikAlanlari = uzmanliklar,
            Hizmetler = hizmetler
        };

        _db.Veterinerler.Add(veteriner);
        await _db.SaveChangesAsync();

        // Yeni veterinerin henüz çalışma saati yok; admini doğrudan o sayfaya götürüyoruz.
        TempData["Basari"] = $"{veteriner.AdSoyad} eklendi. Şimdi çalışma saatlerini ekleyin.";
        return RedirectToAction(nameof(Musaitlik), new { id = veteriner.Id });
    }

    // GET: /Veterinerler/Duzenle/5
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        // LINQ Select (projeksiyon): veterineri doğrudan form modeline çeviriyoruz.
        // Uzmanlık ve hizmetlerin tamamını değil, sadece Id'lerini çekiyoruz.
        var form = await _db.Veterinerler
            .AsNoTracking()
            .Where(v => v.Id == id)
            .Select(v => new VeterinerFormViewModel
            {
                Id = v.Id,
                Ad = v.Ad,
                Soyad = v.Soyad,
                Telefon = v.Telefon,
                SeciliUzmanlikIdleri = v.UzmanlikAlanlari.Select(u => u.Id).ToList(),
                SeciliHizmetIdleri = v.Hizmetler.Select(h => h.Id).ToList()
            })
            .AsSplitQuery()
            .FirstOrDefaultAsync();

        if (form is null)
        {
            return NotFound();
        }

        await SecenekleriDoldur(form);
        return View(form);
    }

    // POST: /Veterinerler/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,Soyad,Telefon,SeciliUzmanlikIdleri,SeciliHizmetIdleri")] VeterinerFormViewModel form)
    {
        if (id != form.Id)
        {
            return BadRequest();
        }

        // Mevcut seçimleri de yüklüyoruz ki EF hangi ara tablo satırlarının silinip hangilerinin
        // ekleneceğini hesaplayabilsin.
        var veteriner = await _db.Veterinerler
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is null)
        {
            return NotFound();
        }

        var uzmanliklar = await SeciliUzmanliklariGetir(form.SeciliUzmanlikIdleri);
        var hizmetler = await SeciliHizmetleriGetir(form.SeciliHizmetIdleri);
        HizmetSecimiKontrolu(hizmetler);

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldur(form);
            return View(form);
        }

        veteriner.Ad = form.Ad;
        veteriner.Soyad = form.Soyad;
        veteriner.Telefon = form.Telefon;

        // Çoka-çok güncelleme: listeyi boşaltıp yeni seçimleri ekliyoruz.
        // SaveChanges sırasında EF eski ve yeni listeyi karşılaştırır: kaldırılan seçimlerin ara tablo
        // satırlarını siler, yeni seçimleri ekler, değişmeyenlere dokunmaz.
        veteriner.UzmanlikAlanlari.Clear();
        foreach (var uzmanlik in uzmanliklar)
        {
            veteriner.UzmanlikAlanlari.Add(uzmanlik);
        }

        veteriner.Hizmetler.Clear();
        foreach (var hizmet in hizmetler)
        {
            veteriner.Hizmetler.Add(hizmet);
        }

        await _db.SaveChangesAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Veterinerler/Sil/5  -> silmeden önce onay sayfası
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var veteriner = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is null)
        {
            return NotFound();
        }

        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.VeterinerId == id);
        return View(veteriner);
    }

    // POST: /Veterinerler/Sil/5
    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnaylandi(int id)
    {
        var veteriner = await _db.Veterinerler.FindAsync(id);
        if (veteriner is null)
        {
            return NotFound();
        }

        // AppDbContext'te Randevu -> Veteriner ilişkisi Restrict: randevusu olan veteriner silinemez.
        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = $"{veteriner.AdSoyad} adına randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        // Çalışma saatleri (Cascade) ve ara tablolardaki uzmanlık/hizmet bağlantıları
        // veritabanı tarafından otomatik silinir. Uzmanlık alanlarının ve hizmetlerin kendisi silinmez.
        _db.Veterinerler.Remove(veteriner);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ==================== Çalışma saatleri (müsaitlik) ====================

    // GET: /Veterinerler/Musaitlik/5
    [HttpGet]
    public async Task<IActionResult> Musaitlik(int id)
    {
        var model = new MusaitlikViewModel();
        if (!await MusaitlikSayfasiniDoldur(id, model))
        {
            return NotFound();
        }

        // Form ilk açıldığında saat kutuları klinik saatleriyle dolu gelsin.
        model.BaslangicSaati = model.KlinikAcilis;
        model.BitisSaati = model.KlinikKapanis;
        return View(model);
    }

    // POST: /Veterinerler/Musaitlik/5  -> seçilen günlere yeni çalışma aralığı ekler
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Musaitlik(int id, [Bind("SeciliGunler,BaslangicSaati,BitisSaati")] MusaitlikViewModel form)
    {
        if (!await MusaitlikSayfasiniDoldur(id, form))
        {
            return NotFound();
        }

        // Aynı gün iki kez gönderilmişse (formla oynanırsa) bir kez say.
        form.SeciliGunler = form.SeciliGunler.Distinct().ToList();

        // Saatler hiç okunamadıysa (ör. boş bırakıldıysa) zaten hata var; kuralları kontrol etmeye gerek yok.
        if (ModelState.IsValid)
        {
            AralikKurallariniKontrolEt(form);
        }

        if (!ModelState.IsValid)
        {
            return View(form);
        }

        // Seçilen her gün için ayrı bir kayıt (ör. Pzt-Cuma seçildiyse 5 kayıt).
        foreach (var gun in form.SeciliGunler)
        {
            _db.MusaitlikSaatleri.Add(new MusaitlikSaati
            {
                VeterinerId = id,
                Gun = gun,
                BaslangicSaati = form.BaslangicSaati,
                BitisSaati = form.BitisSaati
            });
        }
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"{form.SeciliGunler.Count} gün için {form.BaslangicSaati:HH:mm} - {form.BitisSaati:HH:mm} aralığı eklendi.";
        return RedirectToAction(nameof(Musaitlik), new { id });
    }

    // POST: /Veterinerler/MusaitlikSil/12  (12 = çalışma aralığının Id'si)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var saat = await _db.MusaitlikSaatleri.FindAsync(id);
        if (saat is null)
        {
            return NotFound();
        }

        _db.MusaitlikSaatleri.Remove(saat);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"{Gunler.TurkceAd(saat.Gun)} {saat.BaslangicSaati:HH:mm} - {saat.BitisSaati:HH:mm} aralığı silindi.";
        return RedirectToAction(nameof(Musaitlik), new { id = saat.VeterinerId });
    }

    // ==================== Yardımcı metotlar ====================

    // Formdaki onay kutuları için tüm uzmanlık alanlarını ve hizmetleri yükler.
    private async Task SecenekleriDoldur(VeterinerFormViewModel form)
    {
        form.TumUzmanliklar = await _db.UzmanlikAlanlari.AsNoTracking().OrderBy(u => u.Ad).ToListAsync();
        form.TumHizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
    }

    // Formdan gelen Id'lere karşılık gelen kayıtları veritabanından getirir.
    // Var olmayan bir Id gönderilirse (formla oynanırsa) o Id sessizce yok sayılır.
    private async Task<List<UzmanlikAlani>> SeciliUzmanliklariGetir(List<int> idler)
    {
        return await _db.UzmanlikAlanlari.Where(u => idler.Contains(u.Id)).ToListAsync();
    }

    private async Task<List<Hizmet>> SeciliHizmetleriGetir(List<int> idler)
    {
        return await _db.Hizmetler.Where(h => idler.Contains(h.Id)).ToListAsync();
    }

    // Hiç hizmet vermeyen veterinere randevu alınamaz; en az bir hizmet zorunlu.
    // Uzmanlık alanı ise sadece bilgi amaçlı olduğu için seçmek zorunlu değil.
    private void HizmetSecimiKontrolu(List<Hizmet> hizmetler)
    {
        if (hizmetler.Count == 0)
        {
            ModelState.AddModelError(nameof(VeterinerFormViewModel.SeciliHizmetIdleri), "En az bir hizmet seçmelisiniz.");
        }
    }

    // Çalışma saatleri sayfasının gösterim bilgilerini (veteriner adı, klinik saatleri, mevcut aralıklar) doldurur.
    // Veteriner bulunamazsa false döner.
    private async Task<bool> MusaitlikSayfasiniDoldur(int veterinerId, MusaitlikViewModel model)
    {
        var veteriner = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.MusaitlikSaatleri)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);

        if (veteriner is null)
        {
            return false;
        }

        // Klinik kaydı migration ile (seed) oluşur; her zaman tek satır vardır.
        // OrderBy olmadan First kullanılınca EF "sonuç belirsiz olabilir" uyarısı verir.
        var klinik = await _db.Klinikler.AsNoTracking().OrderBy(k => k.Id).FirstAsync();

        model.VeterinerId = veteriner.Id;
        model.VeterinerAdSoyad = veteriner.AdSoyad;
        model.KlinikAcilis = klinik.AcilisSaati;
        model.KlinikKapanis = klinik.KapanisSaati;

        // Sıralama bellekte yapılıyor: Gunler.Sira bizim C# metodumuz, SQL'e çevrilemez.
        // Bir veterinerin en fazla birkaç aralığı olduğu için bu sorun değil.
        model.Saatler = veteriner.MusaitlikSaatleri
            .OrderBy(s => Gunler.Sira(s.Gun))
            .ThenBy(s => s.BaslangicSaati)
            .ToList();

        return true;
    }

    // Yeni çalışma aralığının kuralları:
    // 1) en az bir gün seçilmeli, 2) bitiş başlangıçtan sonra olmalı,
    // 3) klinik çalışma saatleri içinde kalmalı, 4) aynı gündeki başka bir aralıkla çakışmamalı.
    private void AralikKurallariniKontrolEt(MusaitlikViewModel form)
    {
        if (form.SeciliGunler.Count == 0)
        {
            ModelState.AddModelError(nameof(MusaitlikViewModel.SeciliGunler), "En az bir gün seçmelisiniz.");
        }

        if (form.BitisSaati <= form.BaslangicSaati)
        {
            ModelState.AddModelError(nameof(MusaitlikViewModel.BitisSaati), "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            return;
        }

        if (form.BaslangicSaati < form.KlinikAcilis || form.BitisSaati > form.KlinikKapanis)
        {
            ModelState.AddModelError(string.Empty,
                $"Çalışma aralığı klinik çalışma saatleri ({form.KlinikAcilis:HH:mm} - {form.KlinikKapanis:HH:mm}) içinde olmalıdır.");
            return;
        }

        // İki aralık çakışır <=> biri bitmeden diğeri başlamışsa:
        // yeniBaslangic < mevcutBitis VE mevcutBaslangic < yeniBitis
        // (Uç uca eklenen aralıklar çakışma sayılmaz: 09:00-12:00 ve 12:00-17:00 olabilir.)
        var cakisanGunler = form.Saatler
            .Where(s => form.SeciliGunler.Contains(s.Gun)
                        && form.BaslangicSaati < s.BitisSaati
                        && s.BaslangicSaati < form.BitisSaati)
            .Select(s => s.Gun)
            .Distinct()
            .OrderBy(Gunler.Sira)
            .Select(Gunler.TurkceAd)
            .ToList();

        if (cakisanGunler.Count > 0)
        {
            ModelState.AddModelError(string.Empty,
                $"Bu aralık şu günlerdeki mevcut bir aralıkla çakışıyor: {string.Join(", ", cakisanGunler)}.");
        }
    }
}
