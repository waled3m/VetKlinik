// jQuery Validation'ın kendi (İngilizce) varsayılan mesajları yerine Türkçe mesajlar.
// Sunucudan gelen kuralların mesajları zaten Türkçe (data-val-* özellikleri, bkz. Dogrulama/TurkceDogrulamaMesajlari.cs).
// Bu dosya, mesajı sunucudan gelmeyen kurallar içindir. Örnek: <input type="number" min="0.01" step="0.01">
// kutusundaki min ve step kurallarını jQuery Validation kendisi ekler ve mesajını buradan alır.
// {0}, {1}: kuralın değerleri (ör. min="0.01" ise {0} = 0.01).
// _ValidationScriptsPartial.cshtml'de jquery.validate.js'ten SONRA yüklenir.
$.extend($.validator.messages, {
    required: "Bu alan zorunludur.",
    remote: "Lütfen bu alanı düzeltin.",
    email: "Lütfen geçerli bir e-posta adresi giriniz.",
    url: "Lütfen geçerli bir web adresi giriniz.",
    date: "Lütfen geçerli bir tarih giriniz.",
    dateISO: "Lütfen geçerli bir tarih giriniz.",
    number: "Lütfen geçerli bir sayı giriniz.",
    digits: "Lütfen sadece rakam giriniz.",
    equalTo: "Lütfen aynı değeri tekrar giriniz.",
    maxlength: $.validator.format("Lütfen en fazla {0} karakter giriniz."),
    minlength: $.validator.format("Lütfen en az {0} karakter giriniz."),
    rangelength: $.validator.format("Lütfen {0} ile {1} karakter arasında bir değer giriniz."),
    range: $.validator.format("Lütfen {0} ile {1} arasında bir değer giriniz."),
    max: $.validator.format("Lütfen {0} veya daha küçük bir değer giriniz."),
    min: $.validator.format("Lütfen {0} veya daha büyük bir değer giriniz."),
    step: $.validator.format("Lütfen {0} değerinin katı olan bir sayı giriniz.")
});
