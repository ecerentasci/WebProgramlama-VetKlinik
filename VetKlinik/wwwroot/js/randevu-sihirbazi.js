// Randevu sihirbazı: hizmet seçilince o hizmeti veren hekimler, hekim + tarih seçilince uygun saatler
// jQuery AJAX ile REST API'den alınır:
//   GET /api/veterinerler?hizmetId=1                                → [{ id, tamAd, ... }]
//   GET /api/uygunluk?hizmetId=1&tarih=2026-12-08&veterinerId=2     → [{ veterinerId, tamAd, saatler: ["09:00", ...] }]
// Kayıt sırasında sunucu bütün kuralları yeniden kontrol eder.
$(function () {
    var $form = $('#randevuFormu');
    if ($form.length === 0) return;

    var veterinerUrl = $form.data('veteriner-url');
    var saatUrl = $form.data('saat-url');
    var haricRandevuId = $form.data('haric-randevu') || null; // admin: saati değiştirilen randevu

    var $hayvan = $('#EvcilHayvanId');
    var $hizmet = $('#HizmetId');
    var $veteriner = $('#VeterinerId');
    var $tarih = $('#Tarih');
    var $saat = $('#Saat');
    var $saatler = $('#saatler');
    var $bilgi = $('#saatBilgi');
    var $ozet = $('#ozet');

    // Form hata ile geri döndüyse önceki seçimler korunur
    var seciliVeteriner = String($veteriner.data('secili') || '');
    var seciliSaat = $saat.val();

    function seciliMetin($select) {
        return $select.is('select') ? $select.find('option:selected').text() : '';
    }

    function ozetiGuncelle() {
        if (!$saat.val()) { $ozet.addClass('d-none'); return; }
        var parcalar = [seciliMetin($hayvan), seciliMetin($hizmet), seciliMetin($veteriner),
            $tarih.val().split('-').reverse().join('.') + ' ' + $saat.val()];
        $ozet.text('Özet: ' + parcalar.filter(Boolean).join(' • ')).removeClass('d-none');
    }

    function saatSec(saat) {
        $saatler.find('button').removeClass('btn-primary').addClass('btn-outline-primary');
        var $buton = $saatler.find('button[data-saat="' + saat + '"]');
        if ($buton.length === 0) { $saat.val(''); ozetiGuncelle(); return; }
        $buton.removeClass('btn-outline-primary').addClass('btn-primary');
        $saat.val(saat);
        ozetiGuncelle();
    }

    function saatleriYukle() {
        $saatler.empty();
        $saat.val('');
        ozetiGuncelle();

        var veterinerId = $veteriner.val();
        var tarih = $tarih.val();
        if (!veterinerId || veterinerId === '0' || !tarih) {
            $bilgi.text('Saatleri görmek için hizmet, veteriner ve tarih seçin.');
            return;
        }

        var parametreler = { veterinerId: veterinerId, hizmetId: $hizmet.val(), tarih: tarih };
        if ($hayvan.val() && $hayvan.val() !== '0') parametreler.evcilHayvanId = $hayvan.val();
        if (haricRandevuId) parametreler.haricRandevuId = haricRandevuId;

        $bilgi.text('Uygun saatler yükleniyor...');
        $.getJSON(saatUrl, parametreler)
            .done(function (hekimler) {
                // Hekim filtresi verildiği için en fazla bir kayıt döner; boş saat yoksa liste boştur
                var saatler = hekimler.length > 0 ? hekimler[0].saatler : [];
                if (saatler.length === 0) {
                    $bilgi.text('Bu tarihte uygun saat yok (klinik kapalı, hekim çalışmıyor ya da tüm saatler dolu). Başka bir gün deneyin.');
                    return;
                }
                $bilgi.text(saatler.length + ' uygun saat bulundu. Birini seçin:');
                $.each(saatler, function (_, saat) {
                    $('<button type="button" class="btn btn-outline-primary btn-sm me-1 mb-1"></button>')
                        .text(saat).attr('data-saat', saat).appendTo($saatler);
                });
                if (seciliSaat) { saatSec(seciliSaat); seciliSaat = null; }
            })
            .fail(function () { $bilgi.text('Saatler alınamadı. Sayfayı yenileyip tekrar deneyin.'); });
    }

    function veterinerleriYukle() {
        var hizmetId = $hizmet.val();
        $veteriner.empty().append('<option value="0">-- Önce hizmet seçin --</option>');
        if (!hizmetId || hizmetId === '0') { saatleriYukle(); return; }

        $.getJSON(veterinerUrl, { hizmetId: hizmetId })
            .done(function (liste) {
                $veteriner.empty().append('<option value="0">-- Veteriner seçin --</option>');
                $.each(liste, function (_, v) {
                    $('<option></option>').val(v.id).text(v.tamAd).appendTo($veteriner);
                });
                if (seciliVeteriner && seciliVeteriner !== '0') { $veteriner.val(seciliVeteriner); seciliVeteriner = null; }
                saatleriYukle();
            });
    }

    $saatler.on('click', 'button', function () { saatSec($(this).attr('data-saat')); });
    $hizmet.on('change', veterinerleriYukle);
    $veteriner.on('change', saatleriYukle);
    $tarih.on('change', saatleriYukle);
    $hayvan.on('change', saatleriYukle);

    veterinerleriYukle();
});
