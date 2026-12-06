# YMH219 · ML.NET Görüntü Sınıflandırıcı

ML.NET ile kodla eğitilen bir modelin, Windows Forms uygulamasına entegre edilerek seçilen bir görüntünün hangi kategoriye ait olduğunu tahmin ettiği proje. Veri seti olarak el yazısı rakam görüntüleri (0–9, 10 kategori) kullanıldı. Kullanıcı bir görüntü seçer, görüntü arayüzde gösterilir ve tahmin edilen rakam, güven skoru ve tüm kategorilerin olasılıkları listelenir.

**Öğrenci:** _Ad Soyad_ · **Öğrenci No:** _..........._
**Ders:** Nesne Tabanlı Programlama (YMH 219)

## Kullanılan Teknolojiler

| Bileşen | Sürüm / Açıklama |
|---|---|
| C# / .NET | .NET 8 (`net8.0`, `net8.0-windows`) |
| Arayüz | Windows Forms |
| `Microsoft.ML` | 3.0.1 · eğitim, değerlendirme, model kaydetme/yükleme |
| `Microsoft.ML.ImageAnalytics` | 3.0.1 · görüntü yükleme, yeniden boyutlandırma, piksel çıkarma |
| Algoritma | SDCA Maximum Entropy (çok sınıflı sınıflandırma) |

## Proje Yapısı

```
YMH219-ImageClassifier/
├─ YMH219-ImageClassifier.sln
├─ data/digits.zip             # Etiketli eğitim verisi; ilk eğitimde data/digits/0 ... 9/ olarak açılır (alt klasör adı = etiket)
├─ samples/                    # Eğitimde kullanılmayan deneme görüntüleri (30 adet)
├─ model/model.zip             # Eğitilmiş model (Trainer çalıştırılınca oluşur)
├─ docs/screenshots/           # README ekran görüntüleri
└─ src/
   ├─ ImageClassifier.Core/    # Sınıf kütüphanesi: veri sınıfları, eğitim, tahmin, CSV dışa aktarma
   │  ├─ Data/                 # ImageData, ImagePrediction, ModelColumns, ImageFileHelper
   │  ├─ Models/               # PredictionResult, ClassScore, BatchResult, TrainingReport
   │  ├─ Training/             # DatasetLoader, ModelTrainer
   │  ├─ Prediction/           # IImageClassifier, ImageClassifierService, BatchPredictor
   │  └─ Export/               # ResultExporter
   ├─ ImageClassifier.Trainer/ # Konsol: modeli kodla eğitir, metrikleri yazdırır
   └─ ImageClassifier.App/     # Windows Forms arayüzü
```

Arayüz yalnızca `IImageClassifier` arayüzüne bağlıdır. ML.NET ayrıntıları `Core` kütüphanesinde kalır, böylece model veya algoritma değişse bile form kodu değişmez.

## Kurulum ve Çalıştırma

Gereksinimler: Windows 10/11, .NET 8 veya üzeri SDK (8, 9 ve 10 ile çalışır) ya da Visual Studio 2022 · ".NET masaüstü geliştirme" iş yükü.

1. Depoyu klonlayın ve klasöre girin. Windows'ta tüm adımlar için `calistir.bat` dosyasına çift tıklamak da yeterli: model eğitilir, arayüz derlenir ve uygulama açılır.
2. Modeli eğitin (ilk seferde NuGet paketleri otomatik indirilir):
   ```
   dotnet run --project src/ImageClassifier.Trainer
   ```
   Model `model/model.zip` olarak kaydedilir ve test doğruluğu ekrana yazılır.
3. Uygulamayı çalıştırın:
   ```
   dotnet run --project src/ImageClassifier.App
   ```
   Visual Studio'da: `YMH219-ImageClassifier.sln` açılır, önce **ImageClassifier.Trainer** başlangıç projesi yapılıp çalıştırılır, ardından **ImageClassifier.App** başlangıç projesi yapılıp F5 ile çalıştırılır.
4. **Görüntü Seç...** ile `samples/` klasöründen bir resim seçin.

Farklı bir veri setiyle eğitmek için: `dotnet run --project src/ImageClassifier.Trainer -- <veriSetiKlasörü> <model.zip>` (her kategori ayrı alt klasörde olmalı, en az 2 kategori).

## Model ve Eğitim Ortamı

- **Veri seti:** UCI Optical Recognition of Handwritten Digits (scikit-learn `load_digits`, CC BY 4.0). 1797 görüntü, 8x8 orijinal boyut, 64x64 PNG'ye büyütüldü. 1767 görüntü eğitim/test için `data/digits.zip` içinde (depo boyutunu küçük tutmak için sıkıştırıldı, Trainer ilk çalıştırmada otomatik açar), her kategoriden 3 tane olmak üzere 30 görüntü ise eğitime hiç girmeden `samples/` klasöründe tutuldu.
- **Kategori sayısı:** 10 (0–9)
- **Eğitim / test ayrımı:** %80 / %20 (sabit seed = 42)
- **Pipeline:** `MapValueToKey` → `LoadImages` → `ResizeImages (32x32)` → `ExtractPixels (RGB, 0–1 ölçek)` → `SdcaMaximumEntropy` → `MapKeyToValue`
- **Eğitim ortamı:** CPU, GPU kullanılmadı. Eğitim birkaç saniye sürer.
- **Test doğruluğu:** Trainer konsol çıktısındaki micro/macro doğruluk: _..........._
- **Eğitime girmeyen örnekler:** `samples/` klasöründeki 30 görüntünün 29'u doğru tahmin edildi (%96,7). Hatalı olan bir adet 8 görüntüsü 3 olarak tahmin edildi.

## Temel Özellikler

- Görüntü seçme ve PictureBox'ta gösterme (dosya kilitlenmeden belleğe kopyalanır)
- Tahmin edilen etiket ve güven skoru (yüzde + ilerleme çubuğu)
- Tüm kategorilerin olasılıklarının listelenmesi
- Bir klasördeki tüm görüntülerin toplu tahmini (ilerleme çubuğuyla, arka planda)
- Tahmin geçmişi; listeden bir satıra tıklayınca görüntü ve skorlar yeniden gösterilir
- Sonuçların CSV dosyasına kaydedilmesi
- Farklı bir model dosyasının (`.zip`) yüklenebilmesi
- Hata yönetimi: model bulunamadı/bozuk, görüntü bulunamadı/bozuk/desteklenmeyen tür, boş klasör, kaydetme hatası

## Ekran Görüntüleri

![Tek görüntü tahmini](docs/screenshots/tek-tahmin.png)

![Toplu tahmin ve tahmin geçmişi](docs/screenshots/toplu-tahmin.png)

## Bilinen Sınırlamalar / Geliştirme Notları

- Model ham piksel özellikleriyle çalışan doğrusal bir sınıflandırıcıdır. Veri setine benzeyen görüntülerde (beyaz zemin, ortalanmış koyu rakam) iyi sonuç verir, fotoğraf veya farklı arka planlı görüntülerde doğruluk düşer.
- Daha karmaşık görüntüler için ML.NET'in `ImageClassificationTrainer` (ResNet tabanlı transfer learning) yöntemi veya Model Builder kullanılabilir.
- Arayüz yalnızca Windows'ta çalışır (Windows Forms). `Core` ve `Trainer` projeleri platformdan bağımsızdır.
