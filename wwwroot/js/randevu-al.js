// Randevu alma formu (/Randevu/Al).
// - Hizmet seçilince yalnızca o hizmeti veren hekimler listede kalır.
// - Hizmet, tarih veya hekim değişince sunucudan uygun saatler alınır ve düğme olarak gösterilir.
// - Düğmeye basınca hekim ve saat forma yazılır.
// - Elle yazılan saat uygun saatler arasında yoksa kullanıcı önceden uyarılır.
// Son karar her zaman sunucudadır: kaydederken RandevuService kuralları yeniden kontrol eder.
$(function () {
    var $hizmet = $("#HizmetId");
    var $hekim = $("#VeterinerId");
    var $tarih = $("#Tarih");
    var $saat = $("#Saat");
    var $liste = $("#uygun-saatler");
    var $uyari = $("#saat-uyari");

    var saatler = [];       // son alınan uygun saatler: { veterinerId, veterinerAdi, saat, bitis }
    var yuklendi = false;   // saatler seçili hizmet ve tarih için alındı mı?
    var istekNo = 0;        // son isteğin numarası: geç gelen eski cevaplar yok sayılır

    function hekimleriFiltrele() {
        var hizmetId = $hizmet.val();
        $hekim.find("option[data-hizmetler]").each(function () {
            var hizmetleri = $(this).attr("data-hizmetler").split(",");
            var veriyor = !!hizmetId && hizmetleri.indexOf(hizmetId) >= 0;
            $(this).prop("hidden", !veriyor).prop("disabled", !veriyor);
            if (!veriyor && $(this).is(":selected")) {
                $hekim.val("");
            }
        });
    }

    function mesaj(metin, sinif) {
        $liste.empty().append($("<p>").addClass("mb-0 " + sinif).text(metin));
    }

    function saatleriGetir() {
        var hizmetId = $hizmet.val();
        var tarih = $tarih.val();
        var buIstek = ++istekNo;
        saatler = [];
        yuklendi = false;
        uyariyiGuncelle();

        if (!hizmetId || !tarih) {
            mesaj("Uygun saatleri görmek için hizmet ve tarih seçin.", "text-muted");
            return;
        }

        var parametreler = { hizmetId: hizmetId, tarih: tarih };
        if ($hekim.val()) {
            parametreler.veterinerId = $hekim.val();
        }

        mesaj("Yükleniyor...", "text-muted");
        $.getJSON($liste.data("adres"), parametreler)
            .done(function (veri) {
                // Hizmet veya tarih hızlıca değiştirildiyse önceki isteğin cevabı sonradan gelebilir;
                // ekrandaki seçime ait olmayan cevap gösterilmez.
                if (buIstek !== istekNo) {
                    return;
                }
                saatler = veri;
                yuklendi = true;
                listeyiCiz();
                uyariyiGuncelle();
            })
            .fail(function () {
                if (buIstek !== istekNo) {
                    return;
                }
                mesaj("Uygun saatler alınamadı. Sayfayı yenileyip tekrar deneyin.", "text-danger");
            });
    }

    // Saatler hekime göre gruplanır; her saat bir düğmedir.
    function listeyiCiz() {
        if (saatler.length === 0) {
            mesaj("Bu tarihte uygun saat yok. Başka bir gün veya hekim deneyin.", "text-muted");
            return;
        }

        $liste.empty();
        var hekimler = [];
        saatler.forEach(function (s) {
            if (hekimler.indexOf(s.veterinerId) < 0) {
                hekimler.push(s.veterinerId);
            }
        });

        hekimler.forEach(function (hekimId) {
            var hekiminSaatleri = saatler.filter(function (s) { return s.veterinerId === hekimId; });
            var $grup = $("<div>").addClass("mb-2");
            $grup.append($("<div>").addClass("fw-semibold mb-1").text(hekiminSaatleri[0].veterinerAdi));

            hekiminSaatleri.forEach(function (s) {
                var secili = String(s.veterinerId) === $hekim.val() && s.saat === $saat.val();
                $("<button>")
                    .attr("type", "button")
                    .addClass("btn btn-sm me-1 mb-1 " + (secili ? "btn-success" : "btn-outline-success"))
                    .attr("title", s.saat + " - " + s.bitis)
                    .text(s.saat)
                    .on("click", function () {
                        $hekim.val(String(s.veterinerId));
                        $saat.val(s.saat);
                        listeyiCiz();
                        uyariyiGuncelle();
                    })
                    .appendTo($grup);
            });
            $liste.append($grup);
        });
    }

    // Kayıttan önce uyarı: seçilen hekim + saat uygun saatler listesinde var mı?
    function uyariyiGuncelle() {
        var metin = "";
        if ($saat.val() && yuklendi) {
            var dakika = parseInt($saat.val().split(":")[1], 10);
            if (dakika % 30 !== 0) {
                metin = "Randevular yarım saatlik dilimlerle alınır (ör. 10:00, 10:30).";
            } else if (!$hekim.val()) {
                metin = "Bir veteriner seçin ya da listeden uygun bir saat seçin.";
            } else {
                var uygun = saatler.some(function (s) {
                    return String(s.veterinerId) === $hekim.val() && s.saat === $saat.val();
                });
                if (!uygun) {
                    metin = "Bu saat seçilen veteriner için uygun görünmüyor (müsaitlik dışında veya başka bir randevuyla çakışıyor). Listeden bir saat seçin.";
                }
            }
        }
        $uyari.text(metin).toggle(metin !== "");
    }

    $hizmet.on("change", function () {
        hekimleriFiltrele();
        saatleriGetir();
    });
    $tarih.on("change", saatleriGetir);
    $hekim.on("change", saatleriGetir);
    $saat.on("input change", function () {
        if (yuklendi) {
            listeyiCiz();   // seçili düğmenin rengi güncellensin
        }
        uyariyiGuncelle();
    });

    hekimleriFiltrele();
    saatleriGetir();
});
