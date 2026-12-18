// VetKlinik – bütün sayfalarda çalışan küçük arayüz etkileşimleri (_Layout her sayfaya ekler).
//   1) Butona tıklanınca tıklanan noktadan yayılan "dalga" (ripple) efekti
//   2) Form gönderilirken butonda dönen yükleniyor simgesi + çift tıklama koruması
//   3) Başarı mesajlarının birkaç saniye sonra kendiliğinden kapanması
// Görünüm (renk, animasyon) site.css'tedir; burada sadece sınıf ekleyip çıkarıyoruz.
(() => {
    'use strict';

    // ---------- 1) Tıklama dalgası ----------
    // Olayı her butona ayrı ayrı değil, document'e bir kez bağlıyoruz (event delegation):
    // sonradan JavaScript ile eklenen butonlar da (ör. uygun saat düğmeleri) böylece çalışır.
    document.addEventListener('pointerdown', olay => {
        const buton = olay.target.closest('.btn');
        if (!buton || buton.disabled) {
            return;
        }

        // Dalga, butonun uzun kenarı kadar bir daire; merkezi tıklanan nokta.
        const kutu = buton.getBoundingClientRect();
        const boyut = Math.max(kutu.width, kutu.height);
        const dalga = document.createElement('span');
        dalga.className = 'dalga';
        dalga.style.width = dalga.style.height = boyut + 'px';
        dalga.style.left = (olay.clientX - kutu.left - boyut / 2) + 'px';
        dalga.style.top = (olay.clientY - kutu.top - boyut / 2) + 'px';
        buton.appendChild(dalga);

        // CSS animasyonu (dalga-yayil) bitince span'ı sil.
        dalga.addEventListener('animationend', () => dalga.remove());
    });

    // ---------- 2) Form gönderimi ----------
    document.addEventListener('submit', olay => {
        // Gönderim zaten durdurulduysa dokunma:
        //  - onay penceresinde (confirm) "İptal" seçildiyse,
        //  - form kendi JavaScript'iyle çalışıyorsa (ör. admin raporundaki "Filtrele").
        // (jQuery Validation hatalı formda olayı tamamen durdurur; o durumda buraya hiç gelinmez.)
        if (olay.defaultPrevented) {
            return;
        }

        const form = olay.target;

        // Çift tıklama koruması: form bir kez gönderildiyse ikinci gönderimi engelle
        // (ör. aynı randevunun yanlışlıkla iki kez oluşturulmaması için).
        if (form.dataset.gonderiliyor) {
            olay.preventDefault();
            return;
        }
        form.dataset.gonderiliyor = 'evet';

        // Formu gönderen butona dönen simge ekle. (olay.submitter: tıklanan buton;
        // Enter ile gönderildiyse formdaki ilk gönder butonu)
        const buton = olay.submitter ?? form.querySelector('[type="submit"]');
        if (buton) {
            buton.classList.add('yukleniyor');
            buton.insertAdjacentHTML('afterbegin',
                '<span class="spinner-border spinner-border-sm me-1" aria-hidden="true"></span>');
        }
    });

    // Tarayıcının "Geri" tuşuyla sayfaya dönülünce sayfa önbellekten aynen gelir;
    // butonlar yükleniyor durumunda kalmasın diye eski haline getiriyoruz.
    window.addEventListener('pageshow', olay => {
        if (!olay.persisted) {
            return;
        }
        document.querySelectorAll('form[data-gonderiliyor]').forEach(form => delete form.dataset.gonderiliyor);
        document.querySelectorAll('.yukleniyor').forEach(buton => {
            buton.classList.remove('yukleniyor');
            buton.querySelector('.spinner-border')?.remove();
        });
    });

    // ---------- 3) Başarı mesajları 6 saniye sonra kapanır ----------
    // (Hata mesajları kullanıcı okuyup kapatana kadar ekranda kalır.)
    document.querySelectorAll('.alert-success.alert-dismissible').forEach(mesaj => {
        setTimeout(() => bootstrap.Alert.getOrCreateInstance(mesaj).close(), 6000);
    });
})();
