using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Dtos;
using VetKlinik.Models.Enums;

namespace VetKlinik.Services;

// IRandevuServisi'nin EF Core ile çalışan gerçek hali.
// Program.cs'te AddScoped ile kaydedilir; her HTTP isteğinde yeni bir örnek oluşur
// ve o isteğin AppDbContext'ini kullanır.
public class RandevuServisi : IRandevuServisi
{
    // Sadece bu durumdaki randevular saati "dolu" sayar. İptal edilen / reddedilen randevunun saati tekrar boşalır.
    private static readonly RandevuDurumu[] AktifDurumlar = { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };

    // Aynı anda iki kişi aynı saate randevu almaya çalışırsa ikisi de "boş" görüp kaydedebilirdi.
    // Bu kilit, randevu oluşturma işlemini sırayla (birer birer) yaptırır. Tek sunucu için yeterli.
    private static readonly SemaphoreSlim OlusturmaKilidi = new(1, 1);

    // Boş saatler kaç dakikada bir listelenir: 09:00, 09:15, 09:30 ...
    private const int SaatAraligiDakika = 15;

    private readonly AppDbContext _db;

    public RandevuServisi(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IslemSonucu<Randevu>> OlusturAsync(string sahipId, RandevuTalebi talep)
    {
        // Saniye ve salise kısmını at: 10:30:45 -> 10:30:00
        var baslangic = new DateTime(talep.BaslangicZamani.Year, talep.BaslangicZamani.Month, talep.BaslangicZamani.Day,
                                     talep.BaslangicZamani.Hour, talep.BaslangicZamani.Minute, 0);

        // Kural 1: geçmişe randevu alınamaz; en fazla 1 yıl sonrasına alınabilir
        // (çok uzak bir tarih, ör. 9999 yılı, aşağıdaki gün hesaplarında taşmaya ve hataya yol açmasın).
        if (baslangic <= DateTime.Now)
        {
            return IslemSonucu<Randevu>.Hatali("Geçmiş bir saate randevu alınamaz.");
        }
        if (baslangic.Date > DateTime.Today.AddYears(1))
        {
            return IslemSonucu<Randevu>.Hatali("Randevu en fazla 1 yıl sonrası için alınabilir.");
        }

        // Kural 2: hayvan, randevuyu alan kişiye ait olmalı.
        var hayvan = await _db.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == talep.EvcilHayvanId && e.SahipId == sahipId);
        if (hayvan is null)
        {
            return IslemSonucu<Randevu>.Hatali("Seçilen hayvan bulunamadı.");
        }

        // Kural 3: veteriner var olmalı ve seçilen hizmeti veriyor olmalı.
        var veteriner = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.Id == talep.VeterinerId);
        if (veteriner is null)
        {
            return IslemSonucu<Randevu>.Hatali("Seçilen veteriner bulunamadı.");
        }

        var hizmet = veteriner.Hizmetler.FirstOrDefault(h => h.Id == talep.HizmetId);
        if (hizmet is null)
        {
            return IslemSonucu<Randevu>.Hatali($"{veteriner.AdSoyad} seçilen hizmeti vermiyor.");
        }

        // Randevunun bitişi hizmetin süresine göre hesaplanır. Örn: 10:00 + 45 dk = 10:45
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

        // Kural 4: randevu, veterinerin o günkü çalışma aralıklarından birinin TAMAMEN içinde olmalı.
        // Örn: çalışma 09:00-12:00 ise 11:30'a 45 dakikalık randevu alınamaz (12:15'te biter).
        if (bitis.Date != baslangic.Date || !CalismaSaatineUyuyor(veteriner, baslangic, bitis))
        {
            return IslemSonucu<Randevu>.Hatali(
                $"{veteriner.AdSoyad}, {baslangic:dd.MM.yyyy} {Gunler.TurkceAd(baslangic.DayOfWeek)} " +
                $"{baslangic:HH:mm}-{bitis:HH:mm} arasında çalışmıyor. Lütfen çalışma saatleri içinde bir saat seçin.");
        }

        await OlusturmaKilidi.WaitAsync();
        try
        {
            // Kural 5: veterinerin o saatte başka aktif randevusu olmamalı.
            var veterinerinRandevulari = await GunlukAktifRandevular(baslangic.Date, r => r.VeterinerId == veteriner.Id);
            var veterinerCakisma = veterinerinRandevulari.FirstOrDefault(r => Cakisiyor(r, baslangic, bitis));
            if (veterinerCakisma is not null)
            {
                return IslemSonucu<Randevu>.Hatali(
                    $"{veteriner.AdSoyad} {veterinerCakisma.BaslangicZamani:HH:mm}-{veterinerCakisma.BitisZamani:HH:mm} " +
                    "arasında dolu. Lütfen başka bir saat seçin.");
            }

            // Kural 6: aynı hayvanın aynı saatte başka bir randevusu olmamalı (başka veterinerde bile).
            var hayvaninRandevulari = await GunlukAktifRandevular(baslangic.Date, r => r.EvcilHayvanId == hayvan.Id);
            if (hayvaninRandevulari.Any(r => Cakisiyor(r, baslangic, bitis)))
            {
                return IslemSonucu<Randevu>.Hatali($"{hayvan.Ad} için bu saatlerde zaten bir randevu var.");
            }

            // Bütün kurallar geçti: randevuyu oluştur.
            // Süre ve ücret hizmetten KOPYALANIR (hizmet fiyatı sonradan değişirse eski randevu etkilenmez).
            var randevu = new Randevu
            {
                EvcilHayvanId = hayvan.Id,
                VeterinerId = veteriner.Id,
                HizmetId = hizmet.Id,
                BaslangicZamani = baslangic,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                OlusturmaTarihi = DateTime.Now
            };

            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();
            return IslemSonucu<Randevu>.Tamam(randevu);
        }
        finally
        {
            // Hata olsa bile kilidi mutlaka bırak, yoksa sonraki herkes sonsuza kadar bekler.
            OlusturmaKilidi.Release();
        }
    }

    public async Task<List<Randevu>> SahibinRandevulariAsync(string sahipId)
    {
        return await _db.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .Where(r => r.EvcilHayvan!.SahipId == sahipId)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();
    }

    public async Task<IslemSonucu> IptalEtAsync(int randevuId, string sahipId)
    {
        // Randevu, iptal eden kişinin hayvanına ait olmalı.
        var randevu = await _db.Randevular
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == sahipId);
        if (randevu is null)
        {
            return IslemSonucu.Hatali("Randevu bulunamadı.");
        }

        if (!AktifDurumlar.Contains(randevu.Durum))
        {
            return IslemSonucu.Hatali($"Bu randevu zaten \"{randevu.Durum.GorunenAd()}\" durumunda, iptal edilemez.");
        }

        if (randevu.BaslangicZamani <= DateTime.Now)
        {
            return IslemSonucu.Hatali("Saati geçmiş bir randevu iptal edilemez.");
        }

        // Kayıt silinmez, durumu değişir: geçmişte ne olduğu görülebilsin.
        randevu.Durum = RandevuDurumu.IptalEdildi;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu<List<UygunVeterinerDto>>> UygunSaatlerAsync(int hizmetId, DateOnly tarih)
    {
        // Randevu almadaki tarih kuralıyla aynı: geçmiş olamaz, en fazla 1 yıl sonrası.
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (tarih < bugun)
        {
            return IslemSonucu<List<UygunVeterinerDto>>.Hatali("Geçmiş bir tarih için uygun saat aranamaz.");
        }
        if (tarih > bugun.AddYears(1))
        {
            return IslemSonucu<List<UygunVeterinerDto>>.Hatali("En fazla 1 yıl sonrası için uygun saat aranabilir.");
        }

        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet is null)
        {
            return IslemSonucu<List<UygunVeterinerDto>>.Hatali("Hizmet bulunamadı.");
        }

        var gun = tarih.ToDateTime(TimeOnly.MinValue); // seçilen günün 00:00'ı
        var haftaGunu = gun.DayOfWeek;                 // ör. Pazartesi

        // LINQ: bu hizmeti veren VE o haftanın gününde çalışma saati olan veterinerler.
        var veterinerler = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.MusaitlikSaatleri)
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId)
                        && v.MusaitlikSaatleri.Any(m => m.Gun == haftaGunu))
            .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .ToListAsync();

        // Bu veterinerlerin o günkü aktif (bekleyen + onaylı) randevuları tek sorguda gelir.
        var veterinerIdleri = veterinerler.Select(v => v.Id).ToList();
        var gununRandevulari = await GunlukAktifRandevular(gun, r => veterinerIdleri.Contains(r.VeterinerId));

        var sonuc = new List<UygunVeterinerDto>();
        foreach (var veteriner in veterinerler)
        {
            var veterinerinRandevulari = gununRandevulari.Where(r => r.VeterinerId == veteriner.Id).ToList();
            var bosSaatler = new List<string>();

            // Veterinerin o günkü her çalışma aralığında 15'er dakika ilerleyerek aday saatleri dene.
            // Örn: 09:00-12:00 aralığı ve 45 dakikalık hizmet -> 09:00, 09:15 ... 11:15 (11:15 + 45 dk = 12:00).
            foreach (var aralik in veteriner.MusaitlikSaatleri.Where(m => m.Gun == haftaGunu).OrderBy(m => m.BaslangicSaati))
            {
                var aday = gun.Add(aralik.BaslangicSaati.ToTimeSpan());
                var aralikSonu = gun.Add(aralik.BitisSaati.ToTimeSpan());

                while (aday.AddMinutes(hizmet.SureDakika) <= aralikSonu)
                {
                    var bitis = aday.AddMinutes(hizmet.SureDakika);

                    // Randevu almadaki kuralların aynısı: saat geçmemiş olmalı ve başka randevuyla çakışmamalı.
                    if (aday > DateTime.Now && !veterinerinRandevulari.Any(r => Cakisiyor(r, aday, bitis)))
                    {
                        bosSaatler.Add(aday.ToString("HH:mm"));
                    }

                    aday = aday.AddMinutes(SaatAraligiDakika);
                }
            }

            // Hiç boş saati olmayan veteriner listede gösterilmez.
            if (bosSaatler.Count > 0)
            {
                sonuc.Add(new UygunVeterinerDto(veteriner.Id, veteriner.AdSoyad, bosSaatler));
            }
        }

        return IslemSonucu<List<UygunVeterinerDto>>.Tamam(sonuc);
    }

    // ==================== Klinik tarafı (Admin / Veteriner) ====================

    public async Task<List<Randevu>> ListeleAsync(int? veterinerId, RandevuDurumu? durum)
    {
        // Sorgu adım adım kurulur; ToListAsync çağrılana kadar veritabanına gidilmez.
        // Böylece filtreler sadece gerekiyorsa SQL'deki WHERE kısmına eklenir.
        IQueryable<Randevu> sorgu = _db.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan!).ThenInclude(e => e.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet);

        if (veterinerId is not null)
        {
            sorgu = sorgu.Where(r => r.VeterinerId == veterinerId);
        }

        if (durum is not null)
        {
            sorgu = sorgu.Where(r => r.Durum == durum);
        }

        // Bekleyen ve onaylı randevular yapılacak işlerdir: en yakın tarihli en üstte.
        // Diğerleri (tamamlanan, reddedilen, iptal) geçmiş kayıtlardır: en yenisi en üstte.
        if (durum == RandevuDurumu.Bekliyor || durum == RandevuDurumu.Onaylandi)
        {
            sorgu = sorgu.OrderBy(r => r.BaslangicZamani);
        }
        else
        {
            sorgu = sorgu.OrderByDescending(r => r.BaslangicZamani);
        }

        return await sorgu.ToListAsync();
    }

    public async Task<Dictionary<RandevuDurumu, int>> DurumSayilariAsync(int? veterinerId)
    {
        IQueryable<Randevu> sorgu = _db.Randevular;
        if (veterinerId is not null)
        {
            sorgu = sorgu.Where(r => r.VeterinerId == veterinerId);
        }

        // GroupBy: randevuları durumlarına göre gruplar, her grubu sayar.
        // SQL karşılığı: SELECT Durum, COUNT(*) FROM Randevular GROUP BY Durum
        // Hiç randevusu olmayan durum sözlükte yer almaz (sayfada 0 gösterilir).
        return await sorgu
            .GroupBy(r => r.Durum)
            .Select(g => new { Durum = g.Key, Sayi = g.Count() })
            .ToDictionaryAsync(x => x.Durum, x => x.Sayi);
    }

    public async Task<Randevu?> GetirAsync(int randevuId)
    {
        return await _db.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan!).ThenInclude(e => e.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == randevuId);
    }

    public Task<IslemSonucu> OnaylaAsync(int randevuId, int? veterinerId)
    {
        return BekleyenRandevuyuSonuclandir(randevuId, veterinerId, RandevuDurumu.Onaylandi);
    }

    public Task<IslemSonucu> ReddetAsync(int randevuId, int? veterinerId)
    {
        return BekleyenRandevuyuSonuclandir(randevuId, veterinerId, RandevuDurumu.Reddedildi);
    }

    public async Task<IslemSonucu> MuayeneNotuKaydetAsync(int randevuId, int veterinerId, string? muayeneNotu)
    {
        // Web formundaki [Required] ve [StringLength] sadece o form içindir. API ve MCP de bu metodu
        // çağıracağı için aynı kontrolleri burada da yapıyoruz.
        var not = muayeneNotu?.Trim();
        if (string.IsNullOrEmpty(not))
        {
            return IslemSonucu.Hatali("Muayene notu boş olamaz.");
        }
        if (not.Length > 2000)
        {
            return IslemSonucu.Hatali("Muayene notu en fazla 2000 karakter olabilir.");
        }

        // Notu sadece randevunun kendi veterineri yazabilir; başka veterinerin randevusu "bulunamadı" görünür.
        var randevu = await _db.Randevular
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.VeterinerId == veterinerId);
        if (randevu is null)
        {
            return IslemSonucu.Hatali("Randevu bulunamadı.");
        }

        // Bekleyen, reddedilen veya iptal edilen randevuda muayene yapılmamıştır.
        if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
        {
            return IslemSonucu.Hatali(
                $"Bu randevu \"{randevu.Durum.GorunenAd()}\" durumunda. Muayene notu sadece onaylanmış randevuya yazılabilir.");
        }

        // İleri bir günün randevusu henüz yapılmamıştır.
        // Aynı gün içinde ise saatinden önce de yazılabilir (hayvan erken gelip muayene edilmiş olabilir).
        if (randevu.BaslangicZamani.Date > DateTime.Today)
        {
            return IslemSonucu.Hatali(
                $"Randevu günü ({randevu.BaslangicZamani:dd.MM.yyyy}) gelmeden muayene notu yazılamaz.");
        }

        randevu.MuayeneNotu = not;
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<List<Randevu>> MuayeneGecmisiAsync(int evcilHayvanId)
    {
        // Hayvan hangi veterinerde muayene olduysa olsun hepsi gelir: hayvanın sağlık geçmişi bir bütündür.
        return await _db.Randevular
            .AsNoTracking()
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .Where(r => r.EvcilHayvanId == evcilHayvanId && r.Durum == RandevuDurumu.Tamamlandi)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();
    }

    public async Task<IslemSonucu> SilAsync(int randevuId)
    {
        var randevu = await _db.Randevular.FindAsync(randevuId);
        if (randevu is null)
        {
            return IslemSonucu.Hatali("Randevu bulunamadı.");
        }

        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Onaylama ve reddetmenin ortak kuralları: randevu, işlemi yapanın yetkisinde ve "Bekliyor" durumunda olmalı.
    private async Task<IslemSonucu> BekleyenRandevuyuSonuclandir(int randevuId, int? veterinerId, RandevuDurumu yeniDurum)
    {
        var randevu = await _db.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId);

        // Veteriner başka bir veterinerin randevusunda işlem yapamaz; o randevu ona "bulunamadı" görünür.
        // (veterinerId null ise işlemi admin yapıyordur, her randevuda yetkisi var.)
        if (randevu is null || (veterinerId is not null && randevu.VeterinerId != veterinerId))
        {
            return IslemSonucu.Hatali("Randevu bulunamadı.");
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return IslemSonucu.Hatali(
                $"Bu randevu \"{randevu.Durum.GorunenAd()}\" durumunda. Sadece bekleyen randevular onaylanabilir veya reddedilebilir.");
        }

        // Saati geçmiş randevuyu onaylamanın anlamı yok. Reddetmek ise serbest (bekleyen listesini temizlemek için).
        if (yeniDurum == RandevuDurumu.Onaylandi && randevu.BaslangicZamani <= DateTime.Now)
        {
            return IslemSonucu.Hatali("Saati geçmiş bir randevu onaylanamaz.");
        }

        randevu.Durum = yeniDurum;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Veterinerin randevu gününe ait çalışma aralıklarından biri, randevuyu baştan sona kapsıyor mu?
    private static bool CalismaSaatineUyuyor(Veteriner veteriner, DateTime baslangic, DateTime bitis)
    {
        var baslangicSaati = TimeOnly.FromDateTime(baslangic);
        var bitisSaati = TimeOnly.FromDateTime(bitis);

        return veteriner.MusaitlikSaatleri.Any(m =>
            m.Gun == baslangic.DayOfWeek &&
            m.BaslangicSaati <= baslangicSaati &&
            bitisSaati <= m.BitisSaati);
    }

    // Verilen günün (00:00 - ertesi gün 00:00) aktif randevuları, ek bir filtreyle (veteriner veya hayvan).
    // Çakışma hesabı C# tarafında yapılır; veritabanından sadece o günün birkaç randevusu gelir.
    private async Task<List<Randevu>> GunlukAktifRandevular(DateTime gun,
        System.Linq.Expressions.Expression<Func<Randevu, bool>> filtre)
    {
        var ertesiGun = gun.AddDays(1);
        return await _db.Randevular
            .AsNoTracking()
            .Where(filtre)
            .Where(r => r.BaslangicZamani >= gun && r.BaslangicZamani < ertesiGun)
            .Where(r => AktifDurumlar.Contains(r.Durum))
            .ToListAsync();
    }

    // İki zaman aralığı çakışıyor mu?
    // [A başlangıç, A bitiş) ile [B başlangıç, B bitiş): A, B bitmeden başlar VE B, A bitmeden başlarsa çakışır.
    // Örn: 10:00-10:30 ile 10:30-11:00 ÇAKIŞMAZ (biri bittiği an diğeri başlar).
    private static bool Cakisiyor(Randevu mevcut, DateTime baslangic, DateTime bitis)
    {
        return mevcut.BaslangicZamani < bitis && baslangic < mevcut.BitisZamani;
    }
}
