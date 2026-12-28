# DoğruTemin 4.6.2

Yayın tarihi 28/12/2026.

- Yedek geri yükleme kayıt modeli ve desteklenen şema sürümünü doğrular. Geçersiz yedekler mevcut veriler değiştirilmeden reddedilir.
- Bütünlük kontrolü kayıt okumayla aynı doğrulamayı kullanır. Uygulamanın açamayacağı kayıtlar sağlıklı gösterilmez.
- ZIP yedekleri benzersiz geçici dosyada hazırlanıp kontrol edildikten sonra yayımlanır. Başarısız yenilemede önceki sağlam yedek korunur.
- İşlem, gezinme ve teklif düzenleme için modül sözleşmeleri eklendi. Modüller arası iç değişken erişimleri kaldırıldı.
- Karşılama ekranı kaldırıldı. Program doğrudan ana arayüzle açılır.

Windows 10/11 x64 kurulum ve taşınabilir paketleri .NET çalışma zamanını içerir. Dağıtım paketleri kullanıcı kaydı, örnek veri, kurum ayarı, yedek ve PDF çıktısı içermez. Normal güncelleme mevcut kullanıcı verilerini korur.

Doğrulama kapsamında 173 otomatik test geçti. Paketlerin SHA-256 değerleri SHA256SUMS.txt dosyasındadır.

Bu sürüm önceki dağıtımlardaki gibi Authenticode imzası olmadan yayımlanır. Windows SmartScreen bilinmeyen yayıncı uyarısı gösterebilir.
