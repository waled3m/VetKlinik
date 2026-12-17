using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Hayvan sahibinin yapay zekâ asistanını (MCP istemcisi) kendi hesabına bağladığı sayfa:
// kişisel MCP anahtarı oluşturma ve iptal etme.
[Authorize(Roles = Roller.Uye)]
public class McpErisimiController : Controller
{
    private readonly IMcpAnahtarServisi _anahtarServisi;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public McpErisimiController(IMcpAnahtarServisi anahtarServisi, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _anahtarServisi = anahtarServisi;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // GET: /McpErisimi
    public async Task<IActionResult> Index()
    {
        return View(await ModelHazirlaAsync(yeniAnahtar: null));
    }

    // POST: /McpErisimi/AnahtarOlustur
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AnahtarOlustur()
    {
        var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
        var anahtar = await _anahtarServisi.YeniAnahtarOlusturAsync(kullanici!);

        // Başka sayfaya yönlendirme yapılmaz: anahtar sadece bu cevapta, bir kez gösterilir.
        // (Yönlendirseydik anahtarı bir yerde, ör. TempData çerezinde, taşımamız gerekirdi.)
        return View(nameof(Index), await ModelHazirlaAsync(anahtar));
    }

    // POST: /McpErisimi/AnahtarSil
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AnahtarSil()
    {
        var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
        await _anahtarServisi.AnahtariSilAsync(kullanici!);

        TempData["Basari"] = "MCP anahtarınız iptal edildi. Bu anahtarı kullanan asistanlar artık hesabınıza erişemez.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<McpErisimiViewModel> ModelHazirlaAsync(string? yeniAnahtar)
    {
        var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
        return new McpErisimiViewModel
        {
            AnahtarTarihi = await _anahtarServisi.AnahtarTarihiAsync(kullanici!),
            YeniAnahtar = yeniAnahtar,
            // Sitenin açıldığı adres + /mcp (ör. http://localhost:5267/mcp)
            SunucuAdresi = $"{Request.Scheme}://{Request.Host}/mcp"
        };
    }
}
