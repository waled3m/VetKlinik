using Microsoft.AspNetCore.Identity;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Uygulama ilk açıldığında rolleri ve admin hesabını oluşturur.
// Rol ve kullanıcı oluşturma Identity'nin RoleManager / UserManager servisleriyle yapılır
// (şifre hash'lenmesi gibi işleri bu servisler yaptığı için HasData ile seed etmiyoruz).
// Kayıtlar zaten varsa tekrar oluşturmaz; yani her açılışta güvenle çalıştırılabilir.
public static class KimlikTohumlayici
{
    // Ödev kuralı: admin girişi "ogrencinumarasi@sakarya.edu.tr" / "sau".
    // Bu bir demo hesabıdır; şifre ödev metninde zaten açıkça verilmiştir.
    private const string AdminEposta = "b231210585@sakarya.edu.tr";
    private const string AdminSifre = "sau";

    public static async Task TohumlaAsync(IServiceProvider servisler)
    {
        var rolYoneticisi = servisler.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYoneticisi = servisler.GetRequiredService<UserManager<Kullanici>>();

        // 1) Rolleri oluştur: Admin, Veteriner, Uye
        foreach (var rol in Roller.Hepsi)
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
            {
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));
            }
        }

        // 2) Admin kullanıcısını oluştur ve Admin rolüne ekle
        var admin = await kullaniciYoneticisi.FindByEmailAsync(AdminEposta);
        if (admin is null)
        {
            admin = new Kullanici
            {
                UserName = AdminEposta,
                Email = AdminEposta,
                EmailConfirmed = true,
                Ad = "Sistem",
                Soyad = "Yöneticisi"
            };

            var sonuc = await kullaniciYoneticisi.CreateAsync(admin, AdminSifre);
            if (!sonuc.Succeeded)
            {
                var hatalar = string.Join(", ", sonuc.Errors.Select(h => h.Description));
                throw new InvalidOperationException($"Admin hesabı oluşturulamadı: {hatalar}");
            }
        }

        if (!await kullaniciYoneticisi.IsInRoleAsync(admin, Roller.Admin))
        {
            await kullaniciYoneticisi.AddToRoleAsync(admin, Roller.Admin);
        }
    }
}
