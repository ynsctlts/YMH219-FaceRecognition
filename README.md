# YMH219 — OpenCV ile Yüz Algılama ve Tanıma

C# / Windows Forms masaüstü uygulaması. Kamera veya yerel görüntüdeki yüzleri algılar; yerel, etiketli örneklerle eğitilen LBPH modeliyle temel tanıma gösterimi yapar.

**Öğrenci:** Yunus Çataltaş · **Öğrenci numarası:** 250541035  
**Ders:** YMH 219 — Nesne Tabanlı Programlama  
**Depo:** YMH219-FaceRecognition

## Teknolojiler

- C#, .NET 10, Windows Forms; Windows x64.
- NuGet: `OpenCvSharp4.Windows` **4.11.0.20250507** (yönetilen API ve Windows yerel OpenCV çalışma zamanı).
- OpenCV Haar Cascade: `haarcascade_frontalface_default.xml`.
- `OpenCvSharp.Face.LBPHFaceRecognizer`: iki veya daha fazla yerel etiketle eğitim, uzaklık tabanlı tahmin.
- Ağ servisi, bulut hesabı veya API anahtarı gerekmez. İlk NuGet geri yüklemesi internet gerektirir.

## Kurulum ve çalıştırma

1. Windows 10/11 x64 ve **.NET 10 SDK** kurun. Visual Studio kullanacaksanız .NET 10 destekleyen sürümde **.NET masaüstü geliştirme** iş yükünü seçin.
2. Depoyu klonlayın ve klasörüne geçin:

   ```powershell
   git clone https://github.com/ynsctlts/YMH219-FaceRecognition.git
   cd YMH219-FaceRecognition
   dotnet restore
   dotnet build -c Release
   dotnet run -c Release
   ```

3. Alternatif olarak `YMH219-FaceRecognition.csproj` dosyasını Visual Studio'da açıp F5 ile çalıştırın.
4. Yerel OpenCV DLL yükleme hatası alırsanız **Microsoft Visual C++ 2015–2022 Redistributable (x64)** kurulumunu kontrol edin. Proje x64 olarak derlenir.

`Assets` klasörü derleme çıktısına otomatik kopyalanır; model dosyasını silmeyin. Uygulamayı başka bilgisayara taşırken yalnızca EXE'yi değil tüm yayımlama klasörünü taşıyın:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -o artifacts/publish
```

## Hızlı demo — kamera gerektirmez

1. **Demo Aç**: paketlenmiş görselde dört yüzün dikdörtgenle algılandığını görün. Eğitim yoksa bu durum sonuç listesinde yazılır.
2. **İki Etiketli Demo Kur**: iki kurgusal etiket için ikişer örnek eklenir, model eğitilir ve demo görseli tekrar analiz edilir.
3. Sonuç listesinde **Demo A (sentetik)** / **Demo B (sentetik)** etiketlerini ve **LBPH uzaklığını** görün. Görseldeki `#1`, `#2` vb. işaretler listedeki yüz numaralarıyla eşleşir.
4. Yan paneli aşağı kaydırıp uzaklık eşiğini düşürerek **Bilinmeyen** sonucunu inceleyin. Daha düşük eşik daha sıkı kabul demektir.

Demo görseli yapay zekâyla üretilmiş iki kurgusal yüzün nötr ve hafif gülümseyen örneklerini içerir; gerçek bir kişinin kimlik bilgisi değildir. Bu gösterim eğitim görselleri üzerinde çalışır ve bağımsız bir doğruluk değerlendirmesi değildir.

## Kendi izinli örneklerinizle eğitim

1. **Görüntü Seç** ile yalnızca kendinize ait veya gönüllü kişinin izniyle kullandığınız bir fotoğraf açın. Alternatif olarak **Kamera Başlat** ile canlı görüntü alın.
2. Karede **tam olarak bir yüz** olmalı. Etiketi yazın, izin onayını işaretleyin ve **Yüz Örneği Ekle** düğmesine basın.
3. Aynı etikete farklı aydınlatma ve ifadelerden birkaç örnek ekleyin. Aynı işlemi en az ikinci bir etiket için tekrarlayın. İsterseniz kendi yüzünüzün farklı örneklerini `Yunus-nötr` ve `Yunus-gülümseme` gibi iki yerel sınıfla kullanabilirsiniz.
4. **Modeli Eğit** düğmesine basın. Yeni örnek ekledikten sonra modeli yeniden eğitin. Model mevcut örneklerle her açılışta yeniden oluşturulur.
5. Eğitimde kullanılmamış, izinli başka fotoğraflarla deneyin. Veri kümenize göre eşiği ayarlayın; varsayılan değer 70'tir.

Kamera numarası varsayılan olarak `0`'dır; başka kamera için 0–9 arasından seçim yapın. Windows **Ayarlar → Gizlilik ve güvenlik → Kamera** altında masaüstü uygulamalarının kamera erişimini kontrol edin. **Durdur** kamerayı serbest bırakır. Başka görüntü açmak da kamerayı durdurur.

## Temel özellikler ve hata yönetimi

- Kamera başlatma/durdurma, görüntü dosyası seçme ve tek karede birden fazla yüz algılama.
- Yüzlere dikdörtgen ve numara; listede tahmin etiketi ve LBPH uzaklığı.
- En az iki etiket kontrolü, boş/geçersiz etiket ve izin onayı kontrolleri.
- Eksik model, bozuk görüntü, kayıp örnek ve kamera erişim hataları durum satırında gösterilir.
- Yüz bulunmayan kare için açık bilgi; eşik üstü tahminde **Bilinmeyen** etiketi.
- Yerel veriyi silme işlemi kullanıcı onayı ister; eğitim modeli de sıfırlanır.

## Sınıf tasarımı

| Sınıf | Görev |
| --- | --- |
| `MainForm` | Form olayları, kamera yaşam döngüsü, görüntü ve durum gösterimi |
| `FaceEngine` | Haar yüz algılama, gri tonlama/eşitleme, 160×160 normalleştirme, LBPH eğitim ve tahmin |
| `FaceMatch` | Yüz koordinatı, etiket ve isteğe bağlı uzaklık sonucu |
| `SampleStore` | PNG örnekleri ve JSON indeksini yerel saklama, etiket doğrulama ve silme |
| `SelfTest` | Gerçek OpenCV ile otomatik işlev ve hata testleri |

Native `Mat`, `VideoCapture`, sınıflandırıcı ve model kaynakları `Dispose`/`using` ile bırakılır. Kamera ve analiz WinForms zamanlayıcısında aynı UI iş parçacığında çalışır; görüntü işlenirken çapraz iş parçacığı erişimi oluşmaz. Büyük görüntülerde analiz sırasında kısa gecikme olabilir.

## Ekran görüntüleri

Aşağıdaki görüntüler çalışan uygulamanın `DrawToBitmap` çıktılarıdır; arayüz taslağı değildir. Demo dosyası ve gerçek OpenCV sonuçları kullanılmıştır.

### Yüz algılama — eğitim öncesi

![Dört yüzün algılanması ve eğitim yok durumu](docs/screenshots/01-yuz-algilama.png)

### İki etiketli yerel tanıma

![İki sentetik etiket ile eğitilmiş LBPH sonuçları](docs/screenshots/02-etiketli-tanima.png)

## Doğrulama

```powershell
dotnet build -c Release
dotnet bin/Release/net10.0-windows/YMH219-FaceRecognition.dll --self-test
Get-Content artifacts/self-test.txt
```

Test çıkış kodu `0` başarıdır; başarısızlık `1` döndürür. Testler geçici ve ayrı bir yerel veri klasörü kullanır. Eksik model, boş görüntü, dört yüz algılama, iki etiketli gerçek LBPH eğitimi/tahmini, sıkı eşikte bilinmeyen sonuç, geçersiz etiket, tek etiketle eğitim reddi, JSON yeniden yükleme, örnek silme ve geçersiz dosya yolu kontrol edilir.

Arayüz doğrulamaları ve iki ekran görüntüsünü yeniden üretmek için:

```powershell
dotnet bin/Release/net10.0-windows/YMH219-FaceRecognition.dll --screenshots
Get-Content artifacts/ui-test.txt
```

Bu komut ayrı bir geçici demo veri klasörü kullanır ve pencereyi otomatik kapatır. Gerçek kamera donanımı veya Windows izinleri bu testlerle doğrulanmaz. GitHub Actions Windows iş akışı derleme ve çekirdek testlerini her push'ta çalıştırır.

## Sınırlamalar ve yerel veri

- Bu bir ders demonstrasyonudur; kimlik doğrulama veya güvenlik sistemi değildir. LBPH uzaklığı **olasılık veya yüzde güven** değildir; düşük değer daha benzer örnek demektir. Eşik veri kümesine göre ayarlanmalıdır. Bilinmeyen kişiler yanlış etiketlenebilir.
- Önden görünen, yeterince büyük ve iyi aydınlatılmış yüzlerde çalışır. Profil, örtülü yüz, düşük ışık ve farklı kamera koşulları başarıyı düşürür.
- Varsayılan demo, iki sentetik etiketi gösterir. Gerçek gönüllü örnekler ve bağımsız değerlendirme kullanıcı tarafından yerelde eklenir; kişisel fotoğraflar GitHub'a yüklenmez.
- Yüz örnekleri `%LOCALAPPDATA%/YMH219-FaceRecognition/Samples` içinde saklanır. **Yerel Veriyi Sil** bu uygulamanın kayıtlı örneklerini siler. Görüntüler otomatik olarak veya ağa kaydedilmez. Eğitim modeli bellekte tutulur.
- Kamera erişimi donanıma, sürücülere ve Windows izinlerine bağlıdır. Görüntü dosyası ile demo için kamera gerekmez.
- Yalnızca yerel, açık ve gönüllü kullanım içindir; arka planda izleme veya izinsiz kimlik takibi yapılmaz.

## Model ve görsel kaynakları

- Haar modeli: [OpenCV 4.11.0 resmî deposu](https://github.com/opencv/opencv/blob/4.11.0/data/haarcascades/haarcascade_frontalface_default.xml). Modelin kendi lisans bildirimi XML dosyasında korunmuştur; OpenCV lisansı `Assets/OpenCV-LICENSE.txt` içinde bulunur.
- C# sarmalayıcı: [OpenCvSharp](https://github.com/shimat/opencvsharp).
- `Assets/demo-faces.png`: bu proje için yapay zekâyla oluşturulmuş kurgusal örnek görsel.

Teslim için Google Classroom'a paylaşılacak profil: **https://github.com/ynsctlts**. Classroom teslimi öğrenci tarafından yapılmalıdır.
