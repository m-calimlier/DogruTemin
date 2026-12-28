# DoğruTemin Kullanıcı Kılavuzu

DoğruTemin, doğrudan temin sürecindeki mal/hizmet, firma/teklif, komisyon, tarih, belge ve arşiv adımlarını tek uygulamada yönetir.

## Tarih alanları
Bir tarih seçildikten sonra alanın sağındaki **×** düğmesiyle temizlenebilir. Klavyeyle tarih alanına geldiğinizde **Delete** veya **Backspace** de tarihi siler. **Enter / Space / Aşağı ok** takvimi açar.

## Veri güvenliği
Kullanıcı verileri `Masaüstü\DoğruTemin` altında tutulur. Güvenlik yedeği ve geri yükleme araçları **Hakkında / Güvenlik** ekranındadır. Beklenmeyen kapanma algılanırsa sonraki açılışta koruyucu yedek alınır.

## Kayıt ve belge işlemleri
En fazla **10 ürün** ve **5 firma** eklenebilir. Fiyat ve miktar girişlerinde en fazla iki ondalık basamak kullanılır. **Ekle** ve **Güncelle** düğmeleri firma ve mal/hizmet kartlarını listeye aktarır. **Teklifi Kaydet**, bilgileri aktif işlem taslağına yazar.

İşlem tamamlandığında **Çıktılar → Tüm Değişiklikleri Kaydet ve Arşivle** düğmesini kullanın. İşlem arşive kaydedildiğinde veri giriş alanları yeni işlem için temizlenir. Kayıt için önce PDF oluşturmanız gerekmez. Yeni işlemler için kaydettiğiniz kurum ve komisyon varsayılanları tekrar yüklenir.

**PDF** düğmeleri aktif taslaktan belge üretir. Arşivleme tamamlandığında çıkan bildirimi **Tamam** ile kapatabilirsiniz. **İşlem Arşivi** içindeki **Düzenle** seçtiğiniz işlemi açar. Düzeltmeyi arşive kaydettiğinizde aynı satır güncellenir. Arşivdeki **Klasör** düğmesi PDF ve kaynak bilgilerinin bulunduğu işlem klasörünü açar.

İşlem düzeltildikten sonra belge durumunda **yeniden üretin** uyarısı çıkar. Önceki basılı belgeleri yeni bilgilerle tekrar oluşturunuz. Uzun metin belgeye sığmıyorsa eksik çıktı yerine açıklayıcı hata gösterilir.

## Tanılama paketi
**Tanılama Paketi** yalnız uygulama/ortam özeti ve son hata günlüklerini içerir; işlem JSON verileri ve PDF belgeleri eklenmez.

## Klavye
- `Ctrl+F`: arşiv aramasına odaklan
- `Alt+A`: Ana Ekran
- `Alt+V`: Veri Girişi
- `Alt+K`: Kontrol Merkezi
- `Alt+İ`: İstatistikler
- `Alt+R`: Arşiv
- `Alt+H`: Hakkında / Güvenlik
