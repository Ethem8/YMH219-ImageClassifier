using ImageClassifier.Core.Data;
using ImageClassifier.Core.Models;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace ImageClassifier.Core.Prediction;

/// <summary>
/// Eğitilmiş .zip modelini yükler ve tek görüntü için tahmin üretir (model tüketimi / Predict).
/// </summary>
public sealed class ImageClassifierService : IImageClassifier
{
    private readonly MLContext _mlContext = new();
    private readonly PredictionEngine<ImageData, ImagePrediction> _engine;
    private readonly string[] _labels;
    private readonly object _sync = new();
    private bool _disposed;

    public ImageClassifierService(string modelPath)
    {
        if (string.IsNullOrWhiteSpace(modelPath) || !File.Exists(modelPath))
        {
            throw new ClassifierException($"Model dosyası bulunamadı: {modelPath}");
        }

        try
        {
            ITransformer model = _mlContext.Model.Load(modelPath, out _);
            _engine = _mlContext.Model.CreatePredictionEngine<ImageData, ImagePrediction>(model);
        }
        catch (Exception ex)
        {
            throw new ClassifierException("Model yüklenemedi. Dosya bozuk veya bu uygulamayla uyumsuz olabilir.", ex);
        }

        _labels = ReadLabels(_engine.OutputSchema);
        ModelPath = Path.GetFullPath(modelPath);
    }

    public string ModelPath { get; }

    public IReadOnlyList<string> Labels => _labels;

    public PredictionResult Predict(string imagePath)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ImageFileHelper.EnsureValidImageFile(imagePath);

        ImagePrediction prediction;
        try
        {
            // PredictionEngine thread-safe değildir, bu yüzden kilitlenir.
            lock (_sync)
            {
                prediction = _engine.Predict(new ImageData { ImagePath = Path.GetFullPath(imagePath) });
            }
        }
        catch (Exception ex)
        {
            throw new ClassifierException(
                $"Görüntü işlenemedi ({Path.GetFileName(imagePath)}). Dosya bozuk olabilir.", ex);
        }

        var scores = _labels
            .Zip(prediction.Score, (label, score) => new ClassScore(label, score))
            .OrderByDescending(s => s.Probability)
            .ToList();

        float confidence = scores.FirstOrDefault(s => s.Label == prediction.PredictedLabel)?.Probability
                           ?? (prediction.Score.Length > 0 ? prediction.Score.Max() : 0f);

        return new PredictionResult(imagePath, prediction.PredictedLabel, confidence, scores);
    }

    /// <summary>
    /// Score dizisinin hangi indeksinin hangi kategoriye ait olduğunu modelin şemasından okur.
    /// </summary>
    private static string[] ReadLabels(DataViewSchema outputSchema)
    {
        try
        {
            var slotNames = default(VBuffer<ReadOnlyMemory<char>>);
            outputSchema[ModelColumns.Score].GetSlotNames(ref slotNames);
            var labels = slotNames.DenseValues().Select(n => n.ToString()).ToArray();
            if (labels.Length > 0)
            {
                return labels;
            }
        }
        catch (Exception)
        {
            // Slot adı yoksa aşağıdaki yönteme geçilir.
        }

        try
        {
            var keyValues = default(VBuffer<ReadOnlyMemory<char>>);
            outputSchema[ModelColumns.PredictedLabelKey].GetKeyValues(ref keyValues);
            return keyValues.DenseValues().Select(n => n.ToString()).ToArray();
        }
        catch (Exception ex)
        {
            throw new ClassifierException("Model içindeki kategori isimleri okunamadı.", ex);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _engine.Dispose();
        _disposed = true;
    }
}
