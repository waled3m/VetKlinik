using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı: SQLite. Bağlantı dizesi appsettings.json içindeki "VetKlinikDb" (sadece dosya yolu, parola yok).
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("VetKlinikDb")));

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Uygulama açılırken bekleyen migration'ları uygula: veritabanı dosyası yoksa oluşturulur.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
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

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
