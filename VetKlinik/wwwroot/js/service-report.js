// Rapor sayfası: veriyi REST API'den AJAX ile alır ve tabloya yazar.
$(function () {
    var $rows = $('#reportRows');
    var $msg = $('#reportMessage');
    var money = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' });

    function load() {
        var query = {};
        if ($('#from').val()) { query.from = $('#from').val(); }
        if ($('#to').val()) { query.to = $('#to').val(); }

        $rows.empty();
        $msg.text('Yükleniyor...');
        $.getJSON($rows.data('url'), query)
            .done(function (list) {
                $msg.text(list.length === 0 ? 'Bu aralıkta randevu yok.' : '');
                $.each(list, function (i, r) {
                    // .text() kullanılır: hizmet adı HTML olarak yorumlanmaz (XSS'e karşı).
                    $('<tr>')
                        .append($('<td>').text(r.serviceName))
                        .append($('<td>').text(r.appointmentCount))
                        .append($('<td>').text(r.completedCount))
                        .append($('<td>').text(money.format(r.revenue)))
                        .appendTo($rows);
                });
            })
            .fail(function (xhr) {
                $msg.text(xhr.responseJSON && xhr.responseJSON.detail ? xhr.responseJSON.detail : 'Rapor alınamadı.');
            });
    }

    $('#reportForm').on('submit', function (e) {
        e.preventDefault();
        load();
    });
    load();
});
