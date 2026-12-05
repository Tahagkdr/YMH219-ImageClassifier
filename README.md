# YMH219-ImageClassifier

ML.NET ile görüntü sınıflandırma yapan bir Windows Forms uygulamasıdır. Uygulama kendi veri setini üretir, modeli eğitir ve seçilen görüntünün kategorisini güven skoruyla tahmin eder.

## Kullanılan Teknolojiler / NuGet Paketleri

- C# / .NET (Windows Forms)
- Microsoft.ML 3.0.1
- Microsoft.ML.Vision 3.0.1 (ImageClassification, MobileNetV2 ile transfer öğrenme)
- Microsoft.ML.ImageAnalytics 3.0.1
- SciSharp.TensorFlow.Redist 2.3.1

## Veri Seti ve Eğitim Ortamı

- Veri seti uygulama tarafından üretilir (sentetik): **daire, kare, ucgen** olmak üzere **3 kategori**, kategori başına **40 görüntü** (224x224). Şekillerin renk, boyut, konum ve dönüş açısı rastgeledir.
- Veri setinin %20'si doğrulama için ayrılır, eğitim 20 epoch sürer.
- Eğitim CPU üzerinde yapıldı. Yaklaşık birkaç dakika sürer.
- Doğrulama doğruluğu: %100 (sentetik veri seti basit olduğu için yüksektir).

## Kurulum ve Çalıştırma

1. `git clone https://github.com/Tahagkdr/YMH219-ImageClassifier.git`
2. `ImageClassifier` klasöründeki çözüm dosyasını Visual Studio ile açıp `F5` tuşuna basın.
3. **1) Veri Seti Oluştur** düğmesine basın.
4. **2) Modeli Eğit** düğmesine basın. İlk eğitimde hazır model internetten indirilir, bu yüzden internet gerekir.
5. **3) Görüntü Seç ve Tahmin Et** düğmesiyle `veri\test` klasöründeki bir görüntüyü seçin.

## Temel Özellikler

- Etiketli veri setini kodla üretme
- Modeli eğitme, `model.zip` olarak kaydetme ve açılışta otomatik yükleme
- Seçilen görüntüyü PictureBox'ta gösterme
- Tahmin edilen kategori ve güven skoru, tüm sınıfların olasılıkları
- Model, veri seti veya dosya bulunamadığında kullanıcıya hata mesajı

## Ekran Görüntüleri

![Eğitim sonucu](ekran1.jpng)

![Tahmin](ekran2.jpng)

## Bilinen Sınırlamalar / Geliştirme Notları

- Veri seti sentetik ve basit şekillerden oluşur, gerçek fotoğraflarla doğruluk düşebilir.
- Model, `bin` klasöründe saklanır ve depoya yüklenmez, her kurulumda yeniden eğitilmelidir.
- Toplu tahmin ve sonuçları dosyaya kaydetme yoktur.

## Öğrenci

- **Ad Soyad:** Muhammed Taha Gökdere
- **Öğrenci Numarası:** 250541092