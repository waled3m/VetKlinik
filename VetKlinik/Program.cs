using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using ModelContextProtocol.Protocol;
using VetKlinik.Data;
using VetKlinik.Dogrulama;
using VetKlinik.Mcp;
using VetKlinik.Models;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı: SQLite. Bağlantı dizesi appsettings.json içindeki "VetKlinikDb" (sadece dosya yolu, parola yok).
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("VetKlinikDb")));

// Kimlik sistemi (Identity): kullanıcılar Kullanici sınıfı, roller IdentityRole.
// Veriler AppDbContext üzerinden aynı SQLite veritabanında tutulur.
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
    {
        // Ödevdeki admin şifresi "sau" (3 karakter) olduğu için şifre kurallarını gevşetiyoruz.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        // Aynı e-posta ile iki hesap açılamaz.
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    // Identity'nin İngilizce hata mesajları yerine Türkçeleri (Dogrulama/TurkceKimlikHataMesajlari.cs).
    .AddErrorDescriber<TurkceKimlikHataMesajlari>();

// Giriş yapmamış kullanıcı yetki isteyen bir sayfaya girerse giriş sayfamıza,
// yetkisi yetmezse (ör. Uye, admin sayfasına girerse) erişim engellendi sayfasına yönlendirilir.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    // Girişten sonra dönülecek sayfa adresi bu isimle gönderilir (/Hesap/Giris?donusUrl=/Admin).
    options.ReturnUrlParameter = "donusUrl";

    // REST API (/api/...) isteklerinde giriş sayfasına yönlendirme yapılmaz, HTTP durum kodu döner:
    // API'yi çağıran program (JavaScript, Postman, MCP istemcisi) HTML sayfa değil, 401 veya 403 bekler.
    options.Events.OnRedirectToLogin = context => ApiIsteginseKodDon(context, StatusCodes.Status401Unauthorized);
    options.Events.OnRedirectToAccessDenied = context => ApiIsteginseKodDon(context, StatusCodes.Status403Forbidden);
});

// TurkceDogrulamaMesajlari: ASP.NET Core'un İngilizce hazır doğrulama mesajlarını Türkçe yapar (Dogrulama klasörü).
builder.Services.AddControllersWithViews(options => TurkceDogrulamaMesajlari.Ekle(options))
    // API cevaplarında Türkçe harfler "ş" gibi kaçış kodlarına çevrilmesin, "ş" olarak yazılsın.
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All));

// Randevu iş kuralları servisi. Scoped: her HTTP isteği için bir örnek (AppDbContext gibi).
// Controller'lar IRandevuServisi ister, ASP.NET Core onlara RandevuServisi verir.
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();

// Evcil hayvan işlemleri (aşı takvimi) servisi; REST API ve MCP aynı servisi kullanır.
builder.Services.AddScoped<IHayvanServisi, HayvanServisi>();

// Evcil hayvan fotoğraflarını kaydetme/silme servisi.
builder.Services.AddScoped<IFotografServisi, FotografServisi>();

// ---------- MCP (Model Context Protocol) sunucusu ----------
// Yapay zekâ asistanları /mcp adresine bağlanır ve Mcp/VetKlinikMcpAraclari.cs'teki araçları çağırır.

// Kişisel MCP anahtarı oluşturma/doğrulama servisi.
builder.Services.AddScoped<IMcpAnahtarServisi, McpAnahtarServisi>();

// İkinci kimlik doğrulama yöntemi: MCP istemcisi çerez kullanamaz, "Authorization: Bearer <anahtar>" başlığı gönderir.
// (Web sitesinin varsayılan yöntemi yine çerezdir; bu yöntem sadece aşağıdaki politikayla /mcp'de kullanılır.)
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarDogrulayici>(McpAnahtarDogrulayici.SemaAdi, null);

// /mcp ucunun kuralı (policy): MCP anahtarıyla gelmiş ve rolü Uye (hayvan sahibi) olan kullanıcı.
builder.Services.AddAuthorization(options =>
    options.AddPolicy(McpAnahtarDogrulayici.PolitikaAdi, politika => politika
        .AddAuthenticationSchemes(McpAnahtarDogrulayici.SemaAdi)
        .RequireRole(Roller.Uye)));

builder.Services.AddMcpServer(options =>
    {
        options.ServerInfo = new Implementation { Name = "VetKlinik", Version = "1.0.0" };
        // Bağlanan asistana verilen kısa kullanım bilgisi.
        options.ServerInstructions =
            "VetKlinik veteriner kliniği. Araçlar, MCP anahtarının sahibi olan hayvan sahibi adına çalışır. " +
            "Randevu için sıra: hizmetleri_listele -> uygun_saatler -> randevu_olustur. " +
            "Tarihler yyyy-MM-dd, saatler 24 saat biçimindedir (ör. 2026-12-21T14:30).";
    })
    // Streamable HTTP: istemci her mesajı POST /mcp ile gönderir.
    // Stateless: sunucu istekler arasında oturum tutmaz, her istek kendi başına (kendi kimliğiyle) işlenir.
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<VetKlinikMcpAraclari>();

// Uygulama dili/kültürü: Türkçe (tr-TR). Bilgisayarın Windows dili ne olursa olsun aynı çalışsın diye sabitliyoruz.
// Tek değişiklik: ondalık ayırıcı nokta (.). Çünkü tarayıcının sayı kutusu (input type="number")
// ücreti her zaman "1500.50" diye gönderir; Türkçe kültürde nokta binlik ayırıcı olduğundan
// bu değer 150050 olarak okunurdu.
var uygulamaKulturu = (CultureInfo)CultureInfo.GetCultureInfo("tr-TR").Clone();
uygulamaKulturu.NumberFormat.NumberDecimalSeparator = ".";
uygulamaKulturu.NumberFormat.NumberGroupSeparator = ",";
uygulamaKulturu.NumberFormat.CurrencyDecimalSeparator = ".";
uygulamaKulturu.NumberFormat.CurrencyGroupSeparator = ",";
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture(uygulamaKulturu);
    options.SupportedCultures = new[] { uygulamaKulturu };
    options.SupportedUICultures = new[] { uygulamaKulturu };
});

var app = builder.Build();

// Uygulama açılırken:
// 1) bekleyen migration'ları uygula (veritabanı dosyası yoksa oluşturulur),
// 2) rolleri ve admin hesabını oluştur (yoksa).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    await KimlikTohumlayici.TohumlaAsync(scope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Durum kodu sayfaları: içi boş bir 404 (bulunamadı) veya 400 cevabında tarayıcının boş sayfası yerine
// bizim Türkçe sayfamız gösterilir (HomeController.Durum). Örn: üye, adresteki id'yi değiştirip başkasının
// hayvanını açmaya çalışırsa "Sayfa bulunamadı" görür. Durum kodu değişmez, cevap yine 404 olur.
// /api ve /mcp hariç (UseWhen): onları çağıran programlar HTML sayfa değil, durum kodu ve JSON bekler.
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api") && !context.Request.Path.StartsWithSegments("/mcp"),
    dal => dal.UseStatusCodePagesWithReExecute("/Home/Durum", "?kod={0}"));

// Kullanıcıların yüklediği hayvan fotoğrafları (wwwroot/uploads) "/uploads/..." adresinden sunulur.
// Neden ayrıca gerekli: aşağıdaki MapStaticAssets sadece derleme anında wwwroot'ta olan dosyaları (css, js) sunar;
// uygulama çalışırken yüklenen fotoğrafları tanımaz.
var yuklemeKlasoru = Path.Combine(app.Environment.WebRootPath, "uploads");
Directory.CreateDirectory(yuklemeKlasoru); // PhysicalFileProvider klasörün var olmasını ister
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(yuklemeKlasoru),
    RequestPath = "/uploads"
});

// Her istekte yukarıdaki Türkçe kültürü uygula (formdan gelen sayıları okuma ve tarih/sayı gösterme).
app.UseRequestLocalization();
app.UseRouting();

// Sıra önemli: önce "kim olduğun" (Authentication), sonra "neye yetkin var" (Authorization).
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP ucu: /mcp. Anahtarsız veya geçersiz anahtarlı istek 401, Uye olmayan kullanıcı 403 alır.
app.MapMcp("/mcp").RequireAuthorization(McpAnahtarDogrulayici.PolitikaAdi);

app.Run();

// İstek /api ile başlıyorsa sadece durum kodunu (401/403) ayarla; değilse normal sayfa yönlendirmesini yap.
static Task ApiIsteginseKodDon(RedirectContext<CookieAuthenticationOptions> context, int durumKodu)
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.StatusCode = durumKodu;
    }
    else
    {
        context.Response.Redirect(context.RedirectUri);
    }
    return Task.CompletedTask;
}
