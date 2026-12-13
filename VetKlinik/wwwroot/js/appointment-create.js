// Randevu ekranları (üye randevu alma, admin oluşturma ve düzenleme) için ortak script.
// Üye seçilince hayvanlar, hizmet seçilince hekimler, hekim/tarih/hayvan değişince uygun saatler AJAX ile gelir.
$(function () {
    var $owner = $('#OwnerId');      // yalnızca admin oluşturma ekranında vardır
    var $pet = $('#PetId');
    var $service = $('#ServiceId');
    var $vet = $('#VeterinarianId');
    var $date = $('#Date');
    var $slots = $('#slots');
    var $start = $('#StartTime');
    var $msg = $('#slotMessage');
    var selectedVet = parseInt($vet.data('selected'), 10) || 0;
    var selectedPet = parseInt($pet.val(), 10) || 0;
    var pendingStart = ($start.val() || '').substring(0, 5);  // düzenlemede mevcut saat (ilk yüklemede seçili gelsin), 'HH:mm'
    var excludeId = $slots.data('exclude') || 0;

    // Geçmiş tarih seçilemesin (asıl kontrol sunucudadır).
    var today = new Date();
    var iso = today.getFullYear() + '-' + String(today.getMonth() + 1).padStart(2, '0') + '-' + String(today.getDate()).padStart(2, '0');
    $date.attr('min', iso);

    function clearSlots(message) {
        $slots.empty();
        $start.val('');
        $msg.text(message || '');
    }

    function loadPets() {
        var ownerId = $owner.val();
        $pet.html('<option value="0">Hayvan seçiniz</option>');
        if (!ownerId) { loadSlots(); return; }
        $.getJSON($owner.data('url'), { ownerId: ownerId }, function (pets) {
            $.each(pets, function (i, p) {
                var $o = $('<option>').val(p.id).text(p.name);
                if (p.id === selectedPet) { $o.prop('selected', true); }
                $pet.append($o);
            });
            selectedPet = 0;
            loadSlots();
        });
    }

    function loadVets() {
        $vet.html('<option value="0">Hekim seçiniz</option>');
        clearSlots('');
        var serviceId = $service.val();
        if (!serviceId || serviceId === '0') { return; }
        $.getJSON($vet.data('url'), { serviceId: serviceId }, function (vets) {
            $.each(vets, function (i, v) {
                var $o = $('<option>').val(v.id).text(v.name);
                if (v.id === selectedVet) { $o.prop('selected', true); }
                $vet.append($o);
            });
            selectedVet = 0;
            loadSlots();
        });
    }

    function loadSlots() {
        clearSlots('');
        var vetId = $vet.val(), serviceId = $service.val(), date = $date.val();
        if (!vetId || vetId === '0' || !serviceId || serviceId === '0' || !date) { return; }
        $msg.text('Uygun saatler yükleniyor...');
        var query = { veterinarianId: vetId, serviceId: serviceId, date: date, petId: $pet.val() };
        if (excludeId) { query.excludeId = excludeId; }
        $.getJSON($slots.data('url'), query, function (list) {
            if (list.length === 0) {
                $msg.text('Bu gün için uygun saat yok. Başka bir gün veya hekim deneyin.');
                return;
            }
            $msg.text('');
            $.each(list, function (i, s) {
                var $b = $('<button type="button" class="btn btn-outline-primary btn-sm me-1 mb-1">')
                    .text(s.start + ' - ' + s.end).data('start', s.start);
                if (pendingStart && s.start === pendingStart) {
                    $b.addClass('active');
                    $start.val(s.start);
                }
                $slots.append($b);
            });
            pendingStart = '';
        }).fail(function () { $msg.text('Saatler alınamadı.'); });
    }

    $slots.on('click', 'button', function () {
        $slots.find('button').removeClass('active');
        $(this).addClass('active');
        $start.val($(this).data('start'));
    });

    $owner.on('change', loadPets);
    $pet.on('change', loadSlots);
    $service.on('change', loadVets);
    $vet.on('change', loadSlots);
    $date.on('change', loadSlots);

    if ($vet.data('url')) {
        // Oluşturma ekranları: hekimler hizmete göre AJAX ile gelir.
        if ($service.val() && $service.val() !== '0') { loadVets(); }
    } else {
        // Düzenleme ekranı: hekim listesi sunucudan hazır gelir, yalnızca saatleri yükle.
        loadSlots();
    }
});
