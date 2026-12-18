using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Dogrulama;

// Identity (UserManager) hesap oluştururken kendi hata mesajlarını üretir ve bunlar İngilizcedir
// (ör. "Email 'ali@test.com' is already taken."). Bu mesajları üreten sınıf IdentityErrorDescriber'dır;
// burada kullanıcının bizim formlarımızda (Kayıt Ol, veteriner giriş hesabı) görebileceği mesajları
// Türkçe olarak yeniden yazıyoruz (override). Code aynı kalır, sadece Description (ekranda görünen metin) değişir.
// Program.cs'te AddIdentity(...).AddErrorDescriber<TurkceKimlikHataMesajlari>() ile devreye girer.
// Diğer mesajlar (ör. şifrede rakam/büyük harf zorunluluğu, rol ve token hataları) bu projede kapalı veya
// kullanılmayan özelliklere ait olduğu için ezilmedi.
public class TurkceKimlikHataMesajlari : IdentityErrorDescriber
{
    // Bu projede kullanıcı adı = e-posta. Aynı e-posta tekrar kullanılınca Identity iki hata birden verir
    // (kullanıcı adı alınmış + e-posta alınmış). İkisine aynı mesajı veriyoruz; controller tekrarı tek gösterir.
    public override IdentityError DuplicateUserName(string userName) =>
        Hata(nameof(DuplicateUserName), $"'{userName}' adresiyle zaten bir hesap var.");

    public override IdentityError DuplicateEmail(string email) =>
        Hata(nameof(DuplicateEmail), $"'{email}' adresiyle zaten bir hesap var.");

    // Kullanıcı adında (yani e-postada) sadece İngilizce harfler, rakamlar ve - . _ @ + olabilir (Identity'nin kuralı).
    public override IdentityError InvalidUserName(string? userName) =>
        Hata(nameof(InvalidUserName),
            $"'{userName}' kullanılamaz. E-posta adresinde Türkçe harf (ç, ğ, ı, ö, ş, ü) veya boşluk olmamalıdır.");

    public override IdentityError InvalidEmail(string? email) =>
        Hata(nameof(InvalidEmail), $"'{email}' geçerli bir e-posta adresi değil.");

    // Program.cs'teki Password.RequiredLength kuralı.
    public override IdentityError PasswordTooShort(int length) =>
        Hata(nameof(PasswordTooShort), $"Şifre en az {length} karakter olmalıdır.");

    public override IdentityError ConcurrencyFailure() =>
        Hata(nameof(ConcurrencyFailure), "Kayıt bu sırada başka bir işlemle değişti. Lütfen tekrar deneyin.");

    public override IdentityError DefaultError() =>
        Hata(nameof(DefaultError), "Beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.");

    private static IdentityError Hata(string kod, string aciklama) => new() { Code = kod, Description = aciklama };
}
