// Randevu sihirbazı: hizmet seçilince o hizmeti veren hekimler, hekim + tarih seçilince uygun saatler
// jQuery AJAX ile REST API'den alınır:
//   GET /api/veterinerler?hizmetId=1                                → [{ id, tamAd, ... }]
//   GET /api/uygunluk?hizmetId=1&tarih=2026-12-08&veterinerId=2&doluSaatler=true
//       → [{ veterinerId, tamAd, saatler: ["09:00", ...], doluSaatler: [{ saat: "10:00", mesaj: "..." }] }]
// Dolu saatler soluk ve üstü çizili gösterilir; tıklanınca seçilmez, sunucunun verdiği çakışma mesajı gösterilir.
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
    var $uyari = $('#saatUyari');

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
        $uyari.addClass('d-none');
        $saatler.find('button').not('.saat-dolu').removeClass('btn-primary').addClass('btn-outline-primary');
        var $buton = $saatler.find('button[data-saat="' + saat + '"]');
        if ($buton.length === 0) { $saat.val(''); ozetiGuncelle(); return; }
        $buton.removeClass('btn-outline-primary').addClass('btn-primary');
        $saat.val(saat);
        ozetiGuncelle();
    }

    // Dolu saat: seçim değişmez, nedeni sihirbazın içinde gösterilir. text() ile yazılır (HTML olarak yorumlanmaz).
    function doluUyarisi(mesaj) {
        $uyari.text(mesaj).removeClass('d-none');
    }

    function saatleriYukle() {
        $saatler.empty();
        $uyari.addClass('d-none');
        $saat.val('');
        ozetiGuncelle();

        var veterinerId = $veteriner.val();
        var tarih = $tarih.val();
        if (!veterinerId || veterinerId === '0' || !tarih) {
            $bilgi.text('Saatleri görmek için hizmet, veteriner ve tarih seçin.');
            return;
        }

        var parametreler = { veterinerId: veterinerId, hizmetId: $hizmet.val(), tarih: tarih, doluSaatler: true };
        if ($hayvan.val() && $hayvan.val() !== '0') parametreler.evcilHayvanId = $hayvan.val();
        if (haricRandevuId) parametreler.haricRandevuId = haricRandevuId;

        $bilgi.text('Uygun saatler yükleniyor...');
        $.getJSON(saatUrl, parametreler)
            .done(function (hekimler) {
                // Hekim filtresi verildiği için en fazla bir kayıt döner
                var hekim = hekimler.length > 0 ? hekimler[0] : { saatler: [], doluSaatler: [] };
                var dolular = hekim.doluSaatler || [];

                // Boş ve dolu saatler tek listede, saat sırasıyla ("HH:mm" metin olarak doğru sıralanır)
                var tumu = $.map(hekim.saatler, function (saat) { return { saat: saat }; })
                    .concat($.map(dolular, function (d) { return { saat: d.saat, mesaj: d.mesaj }; }))
                    .sort(function (a, b) { return a.saat < b.saat ? -1 : 1; });

                if (tumu.length === 0) {
                    $bilgi.text('Bu tarihte saat yok (klinik kapalı, hekim çalışmıyor ya da gün geçmişte). Başka bir gün deneyin.');
                    return;
                }
                $bilgi.text(hekim.saatler.length === 0
                    ? 'Bu tarihte boş saat kalmadı. Dolu saatlere tıklayarak nedenini görebilirsiniz.'
                    : hekim.saatler.length + ' boş, ' + dolular.length + ' dolu saat. Boş bir saat seçin:');

                $.each(tumu, function (_, s) {
                    if (s.mesaj) {
                        $('<button type="button" class="btn btn-outline-secondary btn-sm me-1 mb-1 saat-dolu" aria-disabled="true"></button>')
                            .append($('<span class="saat-metni"></span>').text(s.saat))
                            .append(' <small>Dolu</small>')
                            .attr('data-dolu-saat', s.saat).data('mesaj', s.mesaj)
                            .attr('title', 'Dolu')
                            .appendTo($saatler);
                    } else {
                        $('<button type="button" class="btn btn-outline-primary btn-sm me-1 mb-1"></button>')
                            .text(s.saat).attr('data-saat', s.saat).appendTo($saatler);
                    }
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

    $saatler.on('click', 'button', function () {
        if ($(this).hasClass('saat-dolu')) { doluUyarisi($(this).data('mesaj')); return; }
        saatSec($(this).attr('data-saat'));
    });
    $hizmet.on('change', veterinerleriYukle);
    $veteriner.on('change', saatleriYukle);
    $tarih.on('change', saatleriYukle);
    $hayvan.on('change', saatleriYukle);

    veterinerleriYukle();
});
