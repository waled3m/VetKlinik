using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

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
    .AddDefaultTokenProviders();

// Giriş yapmamış kullanıcı yetki isteyen bir sayfaya girerse giriş sayfamıza,
// yetkisi yetmezse (ör. Uye, admin sayfasına girerse) erişim engellendi sayfasına yönlendirilir.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    // Girişten sonra dönülecek sayfa adresi bu isimle gönderilir (/Hesap/Giris?donusUrl=/Admin).
    options.ReturnUrlParameter = "donusUrl";
});

builder.Services.AddControllersWithViews();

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
app.UseRouting();

// Sıra önemli: önce "kim olduğun" (Authentication), sonra "neye yetkin var" (Authorization).
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
