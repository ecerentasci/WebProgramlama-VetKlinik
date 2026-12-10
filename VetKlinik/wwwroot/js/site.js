// Başarı bildirimleri birkaç saniye sonra kendiliğinden kapanır (hata mesajları kullanıcı kapatana kadar kalır)
$(function () {
    setTimeout(function () {
        $('.alert.bildirim').each(function () {
            bootstrap.Alert.getOrCreateInstance(this).close();
        });
    }, 5000);
});

// ---- Telefon maskesi: data-maske="cep" (05 ile başlar) veya data-maske="sabit" ----
// Yalnızca rakam, en fazla 11 hane, "0XXX XXX XX XX" biçimi. Sunucudaki regex doğrulaması ayrıca çalışır.
(function ($) {
    var GRUPLAR = [4, 3, 2, 2];

    function telefonBicimle(rakamlar) {
        var sonuc = '', i = 0;
        for (var g = 0; g < GRUPLAR.length && i < rakamlar.length; g++) {
            if (sonuc) sonuc += ' ';
            sonuc += rakamlar.substr(i, GRUPLAR[g]);
            i += GRUPLAR[g];
        }
        return sonuc;
    }

    function rakamSayisi(metin) {
        return (metin.match(/\d/g) || []).length;
    }

    // Biçimli metinde n. rakamın hemen sonrasındaki imleç konumu
    function rakamSonrasiKonum(bicimli, n) {
        if (n <= 0) return 0;
        var sayac = 0;
        for (var i = 0; i < bicimli.length; i++) {
            if (/\d/.test(bicimli[i]) && ++sayac === n) return i + 1;
        }
        return bicimli.length;
    }

    function imleciKoy(el, konum) {
        if (document.activeElement !== el) return;
        try { el.setSelectionRange(konum, konum); } catch (e) { /* bazı input türleri imleç desteklemez */ }
    }

    function dogrula(el) {
        if ($(el.form).data('validator')) $(el).valid();
    }

    $(document).on('input', 'input[data-maske]', function (e) {
        var el = this;
        var tur = el.getAttribute('data-maske');
        var girisTuru = (e.originalEvent && e.originalEvent.inputType) || '';
        var onceki = $(el).data('oncekiDeger') || '';
        var imlec = el.selectionStart == null ? el.value.length : el.selectionStart;

        var rakamlar = el.value.replace(/\D/g, '');
        var onceRakam = rakamSayisi(el.value.slice(0, imlec));

        // Backspace / Delete yalnızca bir boşluğu sildiyse, yanındaki rakamı sil (imleç boşlukta takılmasın)
        if (girisTuru.indexOf('delete') === 0 && rakamlar.length === rakamSayisi(onceki)) {
            var silinecek = girisTuru === 'deleteContentBackward' ? onceRakam - 1 : onceRakam;
            if (silinecek >= 0 && silinecek < rakamlar.length) {
                rakamlar = rakamlar.slice(0, silinecek) + rakamlar.slice(silinecek + 1);
                if (girisTuru === 'deleteContentBackward') onceRakam--;
            }
        }

        // Başta 0 yoksa ekle
        if (rakamlar.length && rakamlar[0] !== '0') {
            rakamlar = '0' + rakamlar;
            onceRakam++;
        }

        // Cep numarası 05 ile başlar: ikinci rakam 5 değilse yazılanı kabul etme
        if (tur === 'cep' && girisTuru.indexOf('delete') !== 0 && rakamlar.length >= 2 && rakamlar[1] !== '5') {
            var eklenen = rakamlar.length - rakamSayisi(onceki);
            el.value = onceki;
            imleciKoy(el, rakamSonrasiKonum(onceki, onceRakam - eklenen));
            return;
        }

        rakamlar = rakamlar.slice(0, 11);
        var bicimli = telefonBicimle(rakamlar);
        el.value = bicimli;
        $(el).data('oncekiDeger', bicimli);
        imleciKoy(el, rakamSonrasiKonum(bicimli, Math.min(onceRakam, rakamlar.length)));
        dogrula(el);
    });

    // ---- E-posta: küçük harf, boşluksuz, Türkçe karaktersiz, tek @, alan adı önerileri ----
    var ALAN_ADLARI = ['gmail.com', 'hotmail.com', 'outlook.com', 'icloud.com', 'yahoo.com', 'sakarya.edu.tr', 'ogr.sakarya.edu.tr'];
    var TURKCE = /[çşğıöüÇŞĞİÖÜ]/;

    function epostaTemizle(deger, imlec) {
        var sonuc = '', yeniImlec = null, turkceVar = false;
        for (var i = 0; i < deger.length; i++) {
            if (i === imlec) yeniImlec = sonuc.length;
            var c = deger[i];
            if (/\s/.test(c)) continue;
            if (TURKCE.test(c)) { turkceVar = true; continue; }
            sonuc += c.toLowerCase();
        }
        if (yeniImlec === null) yeniImlec = sonuc.length;
        return { deger: sonuc, imlec: yeniImlec, turkceVar: turkceVar };
    }

    function onerileriGuncelle(el) {
        var liste = document.getElementById(el.getAttribute('list'));
        if (!liste) return;
        liste.innerHTML = '';
        var at = el.value.indexOf('@');
        if (at <= 0) return;
        var yerel = el.value.slice(0, at);
        ALAN_ADLARI.forEach(function (alan) {
            var oneri = yerel + '@' + alan;
            if (oneri !== el.value && oneri.indexOf(el.value) === 0) {
                var secenek = document.createElement('option');
                secenek.value = oneri;
                liste.appendChild(secenek);
            }
        });
    }

    $(document).on('input', 'input[data-eposta]', function () {
        var el = this;
        var onceki = $(el).data('oncekiDeger') || '';
        var imlecVar = el.selectionStart != null; // type="email" imleç konumu vermez
        var imlec = imlecVar ? el.selectionStart : el.value.length;
        var t = epostaTemizle(el.value, imlec);

        // İkinci @ yazılamasın
        if ((t.deger.match(/@/g) || []).length > 1) {
            var geriKonum = imlec - (el.value.length - onceki.length);
            el.value = onceki;
            if (imlecVar) imleciKoy(el, geriKonum);
            return;
        }

        if (t.deger !== el.value) {
            el.value = t.deger;
            if (imlecVar) imleciKoy(el, t.imlec);
        }
        $(el).data('oncekiDeger', el.value);

        if (t.turkceVar) {
            var $uyari = $(el).data('uyari');
            $uyari.removeClass('d-none');
            clearTimeout($(el).data('uyariZamani'));
            $(el).data('uyariZamani', setTimeout(function () { $uyari.addClass('d-none'); }, 4000));
        }
        onerileriGuncelle(el);
    });

    $(document).on('blur', 'input[data-eposta]', function () {
        var temiz = $.trim(this.value);
        if (temiz !== this.value) this.value = temiz;
    });

    // Sayfa açılınca: mevcut telefonları biçimle, e-posta alanlarına öneri listesi ve uyarı satırı ekle
    $(function () {
        $('input[data-maske]').each(function () {
            if (this.value) {
                var rakamlar = this.value.replace(/\D/g, '').slice(0, 11);
                if (rakamlar.length === 10 && rakamlar[0] !== '0') rakamlar = '0' + rakamlar;
                this.value = telefonBicimle(rakamlar);
            }
            $(this).data('oncekiDeger', this.value);
        });

        $('input[data-eposta]').each(function (i) {
            var listeId = 'eposta-onerileri-' + i;
            $('<datalist>', { id: listeId }).insertAfter(this);
            this.setAttribute('list', listeId);
            var $uyari = $('<div class="form-text text-danger d-none">E-postada Türkçe karakter kullanılamaz.</div>').insertAfter(this);
            $(this).data('uyari', $uyari).data('oncekiDeger', this.value);
        });

        $('input[data-sonra]').each(function () { enKucukTarihiAyarla(this); });
    });

    // ---- Sonraki doz tarihi: en erken, yapıldığı tarihin ertesi günü ----
    // jQuery Validation "min" özniteliğini okur; mesaj data-msg-min'den gelir (sunucudaki kuralla aynı)
    function enKucukTarihiAyarla(el) {
        var ilk = $($(el).data('sonra')).val();   // yyyy-MM-dd
        if (!ilk) { el.removeAttribute('min'); return; }
        var ertesi = new Date(ilk + 'T00:00:00');
        ertesi.setDate(ertesi.getDate() + 1);
        var ay = ('0' + (ertesi.getMonth() + 1)).slice(-2), gun = ('0' + ertesi.getDate()).slice(-2);
        el.setAttribute('min', ertesi.getFullYear() + '-' + ay + '-' + gun);
        if (el.value && $(el.form).data('validator')) $(el).valid();
    }

    $(document).on('change', 'input[type=date]', function () {
        var id = '#' + this.id;
        $('input[data-sonra="' + id + '"]').each(function () { enKucukTarihiAyarla(this); });
    });

    // ---- Çift gönderim koruması ----
    // Form gönderilince gönder butonları kilitlenir; doğrulama hatası ya da confirm() iptali varsa dokunulmaz
    $(document).on('submit', 'form', function (e) {
        if (e.isDefaultPrevented()) return;
        var $butonlar = $(this).find('button[type=submit], input[type=submit], button:not([type])');
        // Tıklanan butonun name/value bilgisi gönderilsin diye kilit bir sonraki adımda konur
        setTimeout(function () { $butonlar.not(':disabled').prop('disabled', true).attr('data-kilitlendi', '1'); }, 0);
    });

    // Tarayıcının "geri" tuşuyla sayfa önbellekten açılırsa yalnızca bizim kilitlediğimiz butonlar açılır
    $(window).on('pageshow', function () {
        $('[data-kilitlendi]').prop('disabled', false).removeAttr('data-kilitlendi');
    });
})(jQuery);
