// Hizmet ve tarih değişince boş saatleri REST API'den doldurur.
(function ($) {
    var $hizmet = $("#HizmetId");
    var $tarih = $("#Tarih");
    var $liste = $("#saatListesi");
    if (!$hizmet.length) return;

    function secimiYaz() {
        var $secili = $liste.find("option:selected");
        $("#HekimId").val($secili.attr("data-hekim") || "");
        $("#Baslangic").val($secili.val() && $secili.attr("data-hekim") ? $secili.val() : "");
    }

    function saatleriGetir() {
        var hizmetId = $hizmet.val();
        var tarih = $tarih.val();
        $liste.empty();
        $("#HekimId, #Baslangic").val("");
        if (!hizmetId || !tarih) {
            $liste.append($("<option>").text("Önce hizmet ve tarih seçin"));
            return;
        }
        $liste.append($("<option>").text("Saatler yükleniyor..."));
        $.getJSON("/api/uygun-saatler", { hizmetId: hizmetId, tarih: tarih })
            .done(function (data) {
                $liste.empty();
                if (!data.length) {
                    $liste.append($("<option>").text("Bu tarihte boş saat yok"));
                    return;
                }
                $.each(data, function (_, satir) {
                    $liste.append(
                        $("<option>")
                            .val(satir.baslangic)
                            .attr("data-hekim", satir.hekimId)
                            .text(satir.hekimAdi + " — " + satir.saat)
                    );
                });
                secimiYaz();
            })
            .fail(function (xhr) {
                $liste.empty().append($("<option>").text("Saatler alınamadı (" + xhr.status + ")"));
            });
    }

    $hizmet.add($tarih).on("change", saatleriGetir);
    $liste.on("change", secimiYaz);
    saatleriGetir();
})(window.jQuery);
