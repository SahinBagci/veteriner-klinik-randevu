// jQuery validation varsayılan olarak yalnızca "4.5" biçimini sayı kabul eder.
// Uygulama tr-TR çalıştığı için ondalık ayırıcı virgül, binlik ayırıcı noktadır.
//   Geçerli:   4,5   450,50   1250,75   1.250,75
//   Geçersiz:  450.50  (nokta ondalık gibi kullanılmış; sunucu bunu 45050 okur)
//              1.25,0  (binlik grubu 3 haneli değil)

// Tam sayı kısmı ya düz rakamlardır (1250) ya da noktayla 3'erli gruplanır (1.250);
// ardından isteğe bağlı virgül ve ondalık kısım gelir.
var turkceSayiDeseni = /^-?(\d+|\d{1,3}(\.\d{3})+)(,\d+)?$/;

// "1.250,75" -> 1250.75 (JavaScript sayısı)
function turkceSayiyaCevir(deger) {
    return parseFloat(deger.replace(/\./g, "").replace(",", "."));
}

$.validator.methods.number = function (value, element) {
    return this.optional(element) || turkceSayiDeseni.test(value);
};

// [Range] kuralı da değeri sayıya çevirerek karşılaştırır; virgüllü değer için ayrıca tanımlanır.
$.validator.methods.range = function (value, element, param) {
    var sayi = turkceSayiyaCevir(value);
    return this.optional(element) || (sayi >= Number(param[0]) && sayi <= Number(param[1]));
};
