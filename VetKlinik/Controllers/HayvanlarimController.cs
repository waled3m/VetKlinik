using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Enums;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Hayvan sahibinin (Uye) kendi evcil hayvanlarını ve aşı kayıtlarını yönettiği controller.
// Sınıfın üstündeki [Authorize] yüzünden sadece Uye rolündeki kullanıcılar girebilir.
// Her işlemde hayvanın gerçekten giriş yapan kişiye ait olduğu kontrol edilir:
// başkasının hayvanına adresini bilse bile erişemez (bkz. SahipliHayvanlar).
[Authorize(Roles = Roller.Uye)]
public class HayvanlarimController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly IRandevuServisi _randevuServisi;
    private readonly IFotografServisi _fotografServisi;

    public HayvanlarimController(AppDbContext db, UserManager<Kullanici> kullaniciYoneticisi,
                                 IRandevuServisi randevuServisi, IFotografServisi fotografServisi)
    {
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _randevuServisi = randevuServisi;
        _fotografServisi = fotografServisi;
    }

    // GET: /Hayvanlarim
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var hayvanlar = await SahipliHayvanlar()
            .AsNoTracking()
            .OrderBy(e => e.Ad)
            .ToListAsync();

        return View(hayvanlar);
    }

    // GET: /Hayvanlarim/Detay/5  -> hayvanın bilgileri + muayene geçmişi + aşı kayıtları
    [HttpGet]
    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await SahipliHayvanlar()
            .AsNoTracking()
            .Include(e => e.AsiKayitlari.OrderByDescending(a => a.UygulamaTarihi))
            .FirstOrDefaultAsync(e => e.Id == id);

        if (hayvan is null)
        {
            return NotFound();
        }

        // Hayvanın sahibine ait olduğu yukarıda kontrol edildi; artık muayene geçmişini gösterebiliriz.
        // Veterinerin muayene sayfası da aynı servis metodunu kullanır.
        ViewBag.Muayeneler = await _randevuServisi.MuayeneGecmisiAsync(hayvan.Id);
        return View(hayvan);
    }

    // GET: /Hayvanlarim/Ekle
    [HttpGet]
    public IActionResult Ekle()
    {
        return View(new EvcilHayvan { Tur = HayvanTuru.Kedi, DogumTarihi = BugunTarihi() });
    }

    // POST: /Hayvanlarim/Ekle
    // [Bind]: SahipId ve FotografYolu formdan alınmaz; sahibi sunucu kendisi, giriş yapan kullanıcıdan belirler,
    // fotoğraf adresini de fotoğrafı kaydettikten sonra kendisi yazar.
    // fotograf: formdaki dosya kutusu (name="fotograf"); dosya seçilmediyse null gelir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle([Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan, IFormFile? fotograf)
    {
        SahipAlaniniDogrulamadanCikar();
        DogumTarihiKontrolu(hayvan);
        FotografKontrolu(fotograf);

        if (!ModelState.IsValid)
        {
            return View(hayvan);
        }

        // Fotoğraf, bütün kontroller geçtikten sonra kaydedilir (hatalı formda boşuna dosya oluşmasın).
        if (fotograf is not null)
        {
            hayvan.FotografYolu = await _fotografServisi.KaydetAsync(fotograf);
        }

        hayvan.SahipId = _kullaniciYoneticisi.GetUserId(User)!;
        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"\"{hayvan.Ad}\" eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Hayvanlarim/Duzenle/5
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await SahipliHayvanlar().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan is null)
        {
            return NotFound();
        }
        return View(hayvan);
    }

    // POST: /Hayvanlarim/Duzenle/5
    // fotograf: yeni fotoğraf seçildiyse dosya, seçilmediyse null.
    // fotografiKaldir: "Fotoğrafı kaldır" kutusu işaretliyse true.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan,
                                             IFormFile? fotograf, bool fotografiKaldir)
    {
        // Adresteki id ile formdaki id aynı olmalı.
        if (id != hayvan.Id)
        {
            return BadRequest();
        }

        var mevcut = await SahipliHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
        if (mevcut is null)
        {
            return NotFound();
        }

        SahipAlaniniDogrulamadanCikar();
        DogumTarihiKontrolu(hayvan);
        FotografKontrolu(fotograf);

        if (!ModelState.IsValid)
        {
            // Form hatalarla tekrar gösterilirken mevcut fotoğraf da görünsün.
            hayvan.FotografYolu = mevcut.FotografYolu;
            return View(hayvan);
        }

        mevcut.Ad = hayvan.Ad;
        mevcut.Tur = hayvan.Tur;
        mevcut.Irk = hayvan.Irk;
        mevcut.DogumTarihi = hayvan.DogumTarihi;
        mevcut.Kilo = hayvan.Kilo;

        // Fotoğraf: yeni dosya seçildiyse eskisinin yerine geçer; "kaldır" işaretliyse fotoğraf silinir.
        var eskiFotograf = mevcut.FotografYolu;
        if (fotograf is not null)
        {
            mevcut.FotografYolu = await _fotografServisi.KaydetAsync(fotograf);
        }
        else if (fotografiKaldir)
        {
            mevcut.FotografYolu = null;
        }

        await _db.SaveChangesAsync();

        // Eski dosya, veritabanı güncellendikten SONRA silinir (kayıt başarısız olursa fotoğraf kaybolmasın).
        if (eskiFotograf != mevcut.FotografYolu)
        {
            _fotografServisi.Sil(eskiFotograf);
        }

        TempData["Basari"] = $"\"{mevcut.Ad}\" güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Hayvanlarim/Sil/5  -> silmeden önce onay sayfası
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await SahipliHayvanlar().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan is null)
        {
            return NotFound();
        }

        // Hayvan silinince bağlı randevular ve aşı kayıtları da silinir; kullanıcıyı bilgilendirmek için sayıları gösteriyoruz.
        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.EvcilHayvanId == id);
        ViewBag.AsiSayisi = await _db.AsiKayitlari.CountAsync(a => a.EvcilHayvanId == id);
        return View(hayvan);
    }

    // POST: /Hayvanlarim/Sil/5
    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnaylandi(int id)
    {
        var hayvan = await SahipliHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan is null)
        {
            return NotFound();
        }

        // AppDbContext'te EvcilHayvan -> AsiKaydi ve Randevu ilişkileri Cascade olduğu için
        // bağlı kayıtlar veritabanı tarafından otomatik silinir.
        _db.EvcilHayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();

        // Hayvanın fotoğrafı varsa diskten de silinir.
        _fotografServisi.Sil(hayvan.FotografYolu);

        TempData["Basari"] = $"\"{hayvan.Ad}\" silindi.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Hayvanlarim/AsiEkle  (form, hayvanId gizli alanıyla gelir)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiEkle(int hayvanId, [Bind("AsiAdi,UygulamaTarihi,SonrakiDozTarihi,Not")] AsiKaydi asi)
    {
        var hayvan = await SahipliHayvanlar().FirstOrDefaultAsync(e => e.Id == hayvanId);
        if (hayvan is null)
        {
            return NotFound();
        }

        AsiTarihleriKontrolu(asi);

        if (!ModelState.IsValid)
        {
            // Formda tek bir yer olduğu için hataları tek mesajda gösteriyoruz.
            TempData["Hata"] = string.Join(" ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Detay), new { id = hayvanId });
        }

        asi.EvcilHayvanId = hayvan.Id;
        _db.AsiKayitlari.Add(asi);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"\"{asi.AsiAdi}\" aşı kaydı eklendi.";
        return RedirectToAction(nameof(Detay), new { id = hayvanId });
    }

    // GET: /Hayvanlarim/AsiDuzenle/5
    [HttpGet]
    public async Task<IActionResult> AsiDuzenle(int id)
    {
        // Include: sayfanın başlığında hayvanın adı da gösterilir.
        var asi = await SahibinAsiKayitlari()
            .AsNoTracking()
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asi is null)
        {
            return NotFound();
        }
        return View(asi);
    }

    // POST: /Hayvanlarim/AsiDuzenle/5
    // [Bind]: formdan sadece bu alanlar alınır; aşının hangi hayvana ait olduğu (EvcilHayvanId) formla değiştirilemez.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiDuzenle(int id, [Bind("Id,AsiAdi,UygulamaTarihi,SonrakiDozTarihi,Not")] AsiKaydi form)
    {
        // Adresteki id ile formdaki id aynı olmalı.
        if (id != form.Id)
        {
            return BadRequest();
        }

        var asi = await SahibinAsiKayitlari()
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asi is null)
        {
            return NotFound();
        }

        AsiTarihleriKontrolu(form);

        if (!ModelState.IsValid)
        {
            // Form hatalarla tekrar gösterilirken hayvanın adı ve "Vazgeç" bağlantısı için.
            form.EvcilHayvanId = asi.EvcilHayvanId;
            form.EvcilHayvan = asi.EvcilHayvan;
            return View(form);
        }

        // Veritabanından gelen kaydı formdaki değerlerle güncelle; SaveChanges sadece değişen alanları yazar.
        asi.AsiAdi = form.AsiAdi;
        asi.UygulamaTarihi = form.UygulamaTarihi;
        asi.SonrakiDozTarihi = form.SonrakiDozTarihi;
        asi.Not = form.Not;
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"\"{asi.AsiAdi}\" aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Detay), new { id = asi.EvcilHayvanId });
    }

    // POST: /Hayvanlarim/AsiSil/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiSil(int id)
    {
        // Aşının hayvanı, giriş yapan kullanıcıya ait mi? Tek sorguda kontrol ediyoruz.
        var asi = await SahibinAsiKayitlari().FirstOrDefaultAsync(a => a.Id == id);

        if (asi is null)
        {
            return NotFound();
        }

        var hayvanId = asi.EvcilHayvanId;
        _db.AsiKayitlari.Remove(asi);
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Detay), new { id = hayvanId });
    }

    // Sadece giriş yapan kullanıcının hayvanlarını döndüren sorgu.
    // Bütün işlemler bunu kullanır, böylece "başkasının hayvanı" kontrolü tek yerde yapılır.
    private IQueryable<EvcilHayvan> SahipliHayvanlar()
    {
        var sahipId = _kullaniciYoneticisi.GetUserId(User);
        return _db.EvcilHayvanlar.Where(e => e.SahipId == sahipId);
    }

    // Sadece giriş yapan kullanıcının hayvanlarına ait aşı kayıtları (aşı düzenleme ve silme bunu kullanır).
    private IQueryable<AsiKaydi> SahibinAsiKayitlari()
    {
        var sahipId = _kullaniciYoneticisi.GetUserId(User);
        return _db.AsiKayitlari.Where(a => a.EvcilHayvan!.SahipId == sahipId);
    }

    private static DateOnly BugunTarihi() => DateOnly.FromDateTime(DateTime.Today);

    // SahipId formdan gelmez ([Bind] listesinde yok, sahibi sunucu belirler) ama modelde zorunlu alan.
    // Boş geldiği için ModelState.IsValid her zaman false olurdu ve hayvan hiç kaydedilmezdi
    // (hata, formda bu alan olmadığı için ekranda da görünmüyordu). Bu alanın doğrulamasını yok sayıyoruz.
    private void SahipAlaniniDogrulamadanCikar()
    {
        ModelState.Remove(nameof(EvcilHayvan.SahipId));
    }

    // Doğum tarihi bugünden sonra olamaz.
    private void DogumTarihiKontrolu(EvcilHayvan hayvan)
    {
        if (hayvan.DogumTarihi > BugunTarihi())
        {
            ModelState.AddModelError(nameof(EvcilHayvan.DogumTarihi), "Doğum tarihi bugünden sonra olamaz.");
        }
    }

    // Fotoğraf seçildiyse türü ve boyutu uygun mu? Değilse hata, formda dosya kutusunun altında görünür.
    private void FotografKontrolu(IFormFile? fotograf)
    {
        if (fotograf is null)
        {
            return;
        }

        var hata = _fotografServisi.KontrolEt(fotograf);
        if (hata is not null)
        {
            ModelState.AddModelError("fotograf", hata);
        }
    }

    // Aşı tarihi bugünden sonra olamaz; sonraki doz tarihi uygulama tarihinden önce olamaz.
    private void AsiTarihleriKontrolu(AsiKaydi asi)
    {
        if (asi.UygulamaTarihi > BugunTarihi())
        {
            ModelState.AddModelError(nameof(AsiKaydi.UygulamaTarihi), "Aşı tarihi bugünden sonra olamaz.");
        }

        if (asi.SonrakiDozTarihi is not null && asi.SonrakiDozTarihi < asi.UygulamaTarihi)
        {
            ModelState.AddModelError(nameof(AsiKaydi.SonrakiDozTarihi), "Sonraki doz tarihi, uygulama tarihinden önce olamaz.");
        }
    }
}
