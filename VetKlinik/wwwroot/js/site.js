// Başarı bildirimleri birkaç saniye sonra kendiliğinden kapanır (hata mesajları kullanıcı kapatana kadar kalır)
$(function () {
    setTimeout(function () {
        $('.alert.bildirim').each(function () {
            bootstrap.Alert.getOrCreateInstance(this).close();
        });
    }, 5000);
});
