# Graphify incelemesi

İnceleme tabanı GitHub'da yayımlanmış v4.6.1 sürümünün `38346773a8c8b42be5acd2a87dc1ce1c52872d42` kodudur. Karşılama ekranını kaldıran çalışma değişiklikleri haritaya dahildir.

Graphify yerel AST çıkarımı 194 kod dosyasını taradı. Kümeleme sonrası haritada 2103 düğüm, 5493 bağlantı ve 90 topluluk var. Test kodları sayımlara dahildir. Topluluk sayısı uygulama modülü sayısı değildir. Kaynak koddaki bağlantılar üzerinden aşağıdaki akışlar ayrıca incelendi.

## Bulgular

1. **Yüksek öncelik — Geri yükleme uygulamanın açamayacağı kayıtları kabul ediyor.** `ApplicationSafetyService.ValidateExtractedData` dosyaların JSON sözdizimini denetliyor. Kayıt modeline dönüşüm ve desteklenen şema sürümü denetlenmiyor. Geçici veri köklerinde `aktif_islem.json` içeriği `[]` ve şema sürümü 999 olan iki ayrı ZIP başarıyla geri yüklendi. Ardından `StorageService.Load` kaydı açamadı. Önceki arşiv geri yüklenen veriyle değiştirildi. Geri yükleme öncesi güvenlik ZIP'i her iki senaryoda da oluştu. Kaynak dosyalar veri klasörü değiştirilmeden önce ilgili modellere dönüştürülüp şema ve veri kuralları doğrulanmalı.

   Kaynak `DogruTemin.Wpf/Features/Safety/Services/ApplicationSafetyService.cs`, `ValidateExtractedData`, satır 305.

2. **Orta öncelik — Bütünlük kontrolü açılamayan kayda sağlıklı diyebiliyor.** Aynı iki senaryoda `CheckIntegrity().IsHealthy` doğru döndü. Kontrol yalnız `JsonDocument.Parse` kullanıyor. Bu nedenle JSON olarak geçerli fakat uygulama modeliyle uyumsuz dosyalar kullanıcıya sağlıklı gösteriliyor. Geri yükleme ve bütünlük denetimi ortak bir model ve şema doğrulaması kullanmalı.

   Kaynak `DogruTemin.Wpf/Features/Safety/Services/ApplicationSafetyService.cs`, `CheckIntegrity`, satır 85.

3. **Orta öncelik — ZIP yedeği yenilenirken mevcut sağlam yedek kaybedilebiliyor.** Manuel yedek adı saniye hassasiyetinde üretiliyor. Aynı hedef yeniden kullanıldığında `CreateDataBackup` önce mevcut ZIP'i siliyor. Kaynak dosya kilidi veya yazma hatasında önceki ZIP korunmuyor. Geçici kökte var olan hedef ve kilitli kaynak dosyayla yapılan kontrolde işlem hata verdi ve önceki yedeğin baytları korunmadı. Dosya adları benzersiz olmalı. Yeni ZIP geçici hedefte oluşturulup doğrulandıktan sonra yayımlanmalı.

   Kaynak `DogruTemin.Wpf/Features/Safety/Services/ApplicationSafetyService.cs`, satır 126 ve 267.

## Mimari geliştirme alanı

Dokuz özellik modülü `WorkspaceContext` üzerinden birbirlerinin denetleyicilerine, ortak duruma, somut `StorageService` nesnesine ve adla bulunan arayüz elemanlarına erişebiliyor. Bu yapı bir modül değişikliğinin diğer modüllere yayılmasını kolaylaştırıyor. Özellikle belge, arşiv ve çalışma alanı arasındaki işlemlere dar sözleşmeler tanımlanması ve ortak görünüm erişiminin azaltılması geliştirmeyi kolaylaştırır. Bu madde doğrudan gözlenen bir çalışma hatası değildir.

## Kontroller ve değişiklik

- v4.6.1 tabanındaki Release test çalışmasında 156 test geçti, 0 test başarısız oldu.
- Kullanıcı isteğiyle karşılama ekranı, animasyon, ilerleme bildirimleri ve bu ekrana özgü iki test kaldırıldı. Ana pencere doğrudan açılıyor.
- Yukarıdaki hata senaryoları ayrı geçici veri köklerinde çalıştırıldı.
- Bulgular mevcut test takımının kapsamadığı hata koşullarını gösteriyor. Bu inceleme kapsamında raporlanan yedekleme sorunları henüz düzeltilmedi.
- Harita yerel olarak `DAGITIM/GraphifyInceleme461/graphify-out/graph.html` konumunda oluşturuldu. Inno Setup betikleri ve dağıtım dizinleri kod haritasının kapsamı dışındadır.
