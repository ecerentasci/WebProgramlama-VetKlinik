// Hizmet raporu: GET /api/raporlar/hizmet-ozet?baslangic=&bitis= ucunu jQuery AJAX ile çağırır,
// sonucu tabloya yazar ve (Chart.js yüklüyse) sütun grafiği çizer.
// Cevap: [{ hizmetId, hizmetAdi, toplamRandevu, gerceklesenRandevu, ciro }]
$(function () {
    var $rapor = $('#hizmetRaporu');
    if ($rapor.length === 0) return;

    var url = $rapor.data('url');
    var $satirlar = $('#raporSatirlari');
    var $toplam = $('#raporToplam');
    var $bilgi = $('#raporBilgi');
    var grafik = null;

    function para(deger) {
        return deger.toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + ' ₺';
    }

    function tabloyuDoldur(liste) {
        $satirlar.empty();
        $toplam.empty();
        var toplamRandevu = 0, toplamGerceklesen = 0, toplamCiro = 0;

        $.each(liste, function (_, s) {
            // .text() kullanılır: hizmet adı HTML olarak yorumlanmaz (XSS'e karşı)
            $('<tr></tr>')
                .append($('<td></td>').text(s.hizmetAdi))
                .append($('<td class="text-end"></td>').text(s.toplamRandevu))
                .append($('<td class="text-end"></td>').text(s.gerceklesenRandevu))
                .append($('<td class="text-end"></td>').text(para(s.ciro)))
                .appendTo($satirlar);
            toplamRandevu += s.toplamRandevu;
            toplamGerceklesen += s.gerceklesenRandevu;
            toplamCiro += s.ciro;
        });

        $('<tr></tr>')
            .append('<td>Toplam</td>')
            .append($('<td class="text-end"></td>').text(toplamRandevu))
            .append($('<td class="text-end"></td>').text(toplamGerceklesen))
            .append($('<td class="text-end"></td>').text(para(toplamCiro)))
            .appendTo($toplam);
    }

    function grafigiCiz(liste) {
        if (typeof Chart === 'undefined') return; // CDN'e ulaşılamadıysa yalnızca tablo
        if (grafik) grafik.destroy();

        // Renkler koyu temanın CSS değişkenlerinden okunur (site.css)
        var stil = getComputedStyle(document.documentElement);
        Chart.defaults.color = stil.getPropertyValue('--bs-secondary-color').trim();
        Chart.defaults.borderColor = stil.getPropertyValue('--bs-border-color').trim();

        grafik = new Chart(document.getElementById('raporGrafigi'), {
            type: 'bar',
            data: {
                labels: liste.map(function (s) { return s.hizmetAdi; }),
                datasets: [
                    { label: 'Ciro (₺)', data: liste.map(function (s) { return s.ciro; }), backgroundColor: stil.getPropertyValue('--bs-primary').trim(), yAxisID: 'ciro' },
                    { label: 'Randevu sayısı', data: liste.map(function (s) { return s.toplamRandevu; }), backgroundColor: '#6c757d', yAxisID: 'adet' }
                ]
            },
            options: {
                responsive: true,
                scales: {
                    ciro: { position: 'left', beginAtZero: true, title: { display: true, text: '₺' } },
                    adet: { position: 'right', beginAtZero: true, ticks: { precision: 0 }, grid: { drawOnChartArea: false }, title: { display: true, text: 'Adet' } }
                }
            }
        });
    }

    function yukle() {
        var parametreler = {};
        var baslangic = $('#raporBaslangic').val();
        var bitis = $('#raporBitis').val();
        if (baslangic) parametreler.baslangic = baslangic;
        if (bitis) parametreler.bitis = bitis;

        $bilgi.removeClass('text-danger').addClass('text-muted').text('Rapor yükleniyor...');
        $.getJSON(url, parametreler)
            .done(function (liste) {
                tabloyuDoldur(liste);
                grafigiCiz(liste);
                var aralik = (baslangic || bitis)
                    ? (baslangic || '…') + ' / ' + (bitis || '…')
                    : 'tüm zamanlar';
                $bilgi.text(liste.length === 0 ? 'Bu aralıkta randevu yok.' : 'Aralık: ' + aralik);
            })
            .fail(function (xhr) {
                // 400 ValidationProblem / 401 / 403 → ProblemDetails gövdesindeki mesaj gösterilir
                var p = xhr.responseJSON || {};
                var mesaj = p.errors ? Object.values(p.errors).flat().join(' ') : (p.title || 'Rapor alınamadı.');
                $bilgi.removeClass('text-muted').addClass('text-danger').text(mesaj);
            });
    }

    $('#raporFiltre').on('submit', function (e) { e.preventDefault(); yukle(); });
    $('#raporTemizle').on('click', function () { $('#raporBaslangic, #raporBitis').val(''); yukle(); });

    yukle();
});
