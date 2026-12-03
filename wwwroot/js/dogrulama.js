// İstemci doğrulaması: Türkçe sayı (120,50) ve "büyük harfle başlar" kuralı.
(function ($) {
    if (!$ || !$.validator || !$.validator.unobtrusive) return;

    var trSayi = /^-?(?:\d+|\d{1,3}(?:\.\d{3})+)(?:,\d+)?$/;

    function sayiya(metin) {
        return parseFloat(metin.replace(/\./g, "").replace(",", "."));
    }

    $.validator.methods.number = function (value, element) {
        return this.optional(element) || trSayi.test(value);
    };

    $.validator.methods.range = function (value, element, param) {
        if (this.optional(element)) return true;
        var n = trSayi.test(value) ? sayiya(value) : parseFloat(value);
        return n >= Number(param[0]) && n <= Number(param[1]);
    };

    $.validator.addMethod("buyukharf", function (value, element) {
        if (this.optional(element)) return true;
        return /^[A-ZÇĞİÖŞÜ]/.test(value);
    });
    $.validator.unobtrusive.adapters.addBool("buyukharf");
})(window.jQuery);
