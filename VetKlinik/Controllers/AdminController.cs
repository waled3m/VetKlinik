using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

// Admin paneli. [Authorize(Roles = ...)] sayesinde bu controller'daki her sayfaya
// sadece Admin rolündeki kullanıcı girebilir. Hizmet/veteriner yönetimi sonraki adımlarda buraya eklenecek.
[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    // GET: /Admin
    public IActionResult Index()
    {
        return View();
    }
}
