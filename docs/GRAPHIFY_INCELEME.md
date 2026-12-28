# Graphify incelemesi ve düzeltmeler

Çalışma GitHub main dalındaki ff58c56 kodu üzerinden yapıldı. Bu taban, yayımlanmış v4.6.1 sürümünü ve karşılama ekranının kaldırılmasını içerir.

## Tamamlanan düzeltmeler

1. Geri yükleme ve kayıt okuma artık ortak StoredDataValidator doğrulamasını kullanır. Model türü, desteklenen şema, kayıt kapasitesi, boş koleksiyon satırları ve fiyat hassasiyeti denetlenir. Geçersiz yedek veri klasörü değiştirilmeden reddedilir. Eski sürümün eksik alanlı taslakları desteklenmeye devam eder. Doğrulama kaynak dosyalarını değiştirmez.
2. Bütünlük kontrolü aynı doğrulayıcıyı kullanır. JSON olarak geçerli fakat uygulamanın açamayacağı kayıtlar sağlıklı gösterilmez. Kurum ve uygulama ayarı dosyaları da kendi modelleriyle denetlenir.
3. ZIP üretimi Core modülündeki ArchiveBackupService içinde birleştirildi. Yeni ZIP aynı klasörde benzersiz geçici dosyada tamamlanır, girdileri okunarak kontrol edilir ve diske yazılır. Ardından hedefe atomik olarak taşınır. Kaynak dosya kilidi veya üretim hatasında mevcut ZIP korunur. Manuel, sürüm geçişi ve geri yükleme öncesi yedek adlarına benzersiz kimlik eklendi.

## Modül sınırları

- Çalışma alanı işlemleri IWorkspaceOperations sözleşmesiyle sunulur.
- Gezinme IWorkspaceNavigation üzerinden yapılır.
- Teklif düzenleme IOfferEditor üzerinden sunulur. Diğer modüller seçili firma nesnesini ve olay bastırma bayraklarını doğrudan değiştiremez. Sıfırlama ve seçim geri yükleme teklif modülünde yönetilir.
- Firma ve ürün editörünün durum alanları özel erişimlidir.
- Kayıt normalleştirme ProcurementDataNormalizer içine çıkarıldı. Kayıt okuma ve güvenlik denetimi aynı kuralları kullanır.
- Önceki kodda dış modülün iç değişkenine Context üzerinden 18 doğrudan erişim vardı. Güncel kodda bu kullanım sayısı 0 oldu. Bu ölçüm toplam modül bağımlılığı sayısını ifade etmez.

WorkspaceContext ortak durum ve bileşen oluşturma görevini sürdürüyor. Diğer özellik modüllerinin bütün bağlantıları bu çalışma kapsamında kaldırılmadı.

## Doğrulama

Release test çalışmasında 173 test geçti, 0 test başarısız oldu. Önceki testlere 16 güvenlik regresyon senaryosu ve bir modül sınırı testi eklendi. Güvenlik senaryolarının ilk çalışması mevcut hataları yeniden üretti.

Kontroller ayrı geçici veri köklerinde yapıldı. Geçersiz model ve şema, boş ürün/teklif/komisyon satırları, eski sürüm taslağı, başarısız ZIP yenileme, mevcut arşiv yedeğinin korunması ve hızlı ardışık yedekleme kontrol edildi. Mevcut arayüz, PDF ve arşiv testleri de geçti.

Son kod haritası yerel olarak DAGITIM/SafetyRefactor/Map/graphify-out/graph.html konumunda üretilir. Harita kaynak kodları ve testleri kapsar. Inno Setup betikleri ve dağıtım klasörleri bu kod haritasının kapsamı dışındadır.
