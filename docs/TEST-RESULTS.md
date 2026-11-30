# Doğrulama kaydı

Tarih: 30 Kasım 2026. Ortam: Windows x64, .NET SDK 10.0.401, OpenCvSharp 4.11.0.20250507.

## Derleme

`dotnet build -c Release --no-restore --warnaserror`: **0 hata, 0 uyarı**.

## Gerçek OpenCV testleri

`--self-test` başarıyla tamamlandı (çıkış kodu 0):

- Eksik model anlaşılır hata ile reddedildi.
- Boş görüntüde yüz bulunmadı; paketlenmiş demo görseli okunabildi.
- Demo görselinde dört yüz ve her hücrede tek yüz algılandı.
- Eğitim öncesi sonuçlar açıkça “Eğitim yok” olarak gösterildi.
- Dört örnek diske yazıldı, JSON indeksinden yeniden yüklendi.
- Boş etiket ve tek etiketle eğitim reddedildi.
- İki farklı etiketle LBPH modeli eğitildi.
- Dört yüz kendi demo etiketine atandı. LBPH uzaklıkları yaklaşık 34,74 / 35,84 / 38,87 / 35,14 bulundu (algılama sırası değişebilir).
- Eşik 0,001 yapıldığında bilinmeyen sonucu üretildi.
- Silme sonrası örnek dosyaları ve indeks temizlendi.
- Yerel veri klasörü dışına çıkan örnek yolu reddedildi.

Bu, paketlenmiş sentetik eğitim görsellerinin işlenmesini doğrular; bağımsız yüz tanıma doğruluğu ölçümü değildir.

## Arayüz kontrolleri

Çalışan Windows Forms penceresinde `--screenshots` modu tamamlandı:

- Örneksiz eğitim, onaysız örnek ekleme ve görüntü olmadan örnek ekleme reddedildi.
- Eksik ve bozuk görüntü açma işlemleri hata üretti.
- Eğitim öncesi ve iki etiketli eğitim sonrası iki gerçek arayüz görüntüsü kaydedildi ve görsel olarak incelendi.
- Dört yüzün dikdörtgenleri ile sonuç listesi eşleşti; dört tahmin de okunabildi.

## Test sınırı

Fiziksel kamera akışı bu doğrulamada denenmedi. Kamera erişimi sürücü ve Windows izinlerine bağlıdır; görüntü dosyası ve demo akışı kamera gerektirmez. Başka fiziksel bilgisayarda çalıştırma testi yapılmadı. Bu sınırlar README'de de belirtilmiştir.

Testler yeniden çalıştırıldığında ham çıktılar `artifacts/self-test.txt` ve `artifacts/ui-test.txt` içinde oluşur; geçici çıktılar Git'e eklenmez.
