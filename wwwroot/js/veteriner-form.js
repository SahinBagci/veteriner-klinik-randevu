// Veteriner formu: yalnızca seçili kliniğin hizmetleri gösterilir.
// Klinik değişince diğer kliniklerin hizmetleri gizlenir ve işaretleri kaldırılır
// (sunucu da veterinerin yalnızca kendi kliniğinin hizmetlerini verebildiğini kontrol eder).
$(function () {
    function hizmetleriFiltrele() {
        var klinikId = $("#KlinikId").val();

        $(".hizmet-secenek").each(function () {
            var uygun = klinikId && $(this).data("klinik").toString() === klinikId;
            $(this).toggle(!!uygun);
            if (!uygun) {
                $(this).find("input").prop("checked", false);
            }
        });

        var gorunenSayisi = $(".hizmet-secenek:visible").length;
        if (!klinikId) {
            $("#hizmet-uyari").text("Hizmetleri görmek için klinik seçin.").show();
        } else if (gorunenSayisi === 0) {
            $("#hizmet-uyari").text("Bu kliniğe henüz hizmet eklenmemiş.").show();
        } else {
            $("#hizmet-uyari").hide();
        }
    }

    $("#KlinikId").on("change", hizmetleriFiltrele);
    hizmetleriFiltrele();
});
