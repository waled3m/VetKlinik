using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Models.Enums;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Admin paneli. [Authorize(Roles = ...)] sayesinde bu controller'daki her sayfaya
// sadece Admin rolündeki kullanıcı girebilir. Panel; hizmet, veteriner, klinik ve randevu yönetimi sayfalarına bağlantı verir
// ve hizmet raporunu gösterir (rapor tablosunu sayfadaki JavaScript, REST API'den doldurur: /api/raporlar/hizmetler).
[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    private readonly IRandevuServisi _randevuServisi;

    public AdminController(IRandevuServisi randevuServisi)
    {
        _randevuServisi = randevuServisi;
    }

    // GET: /Admin
    public async Task<IActionResult> Index()
    {
        // Paneldeki "Randevular" kartında kaç randevunun onay beklediği gösterilir.
        var sayilar = await _randevuServisi.DurumSayilariAsync(veterinerId: null);
        ViewBag.BekleyenRandevuSayisi = sayilar.GetValueOrDefault(RandevuDurumu.Bekliyor);
        return View();
    }
}
