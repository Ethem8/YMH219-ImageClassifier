using ImageClassifier.Core.Data;
using ImageClassifier.Core.Models;

namespace ImageClassifier.Core.Prediction;

/// <summary>
/// Bir klasördeki tüm görüntüleri sırayla tahmin eder.
/// Hatalı dosya tüm işlemi durdurmaz, hata listesine eklenir.
/// </summary>
public class BatchPredictor
{
    private readonly IImageClassifier _classifier;

    public BatchPredictor(IImageClassifier classifier)
    {
        _classifier = classifier ?? throw new ArgumentNullException(nameof(classifier));
    }

    public BatchResult PredictFolder(
        string folder,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
        {
            throw new ClassifierException($"Klasör bulunamadı: {folder}");
        }

        var files = Directory.EnumerateFiles(folder)
            .Where(ImageFileHelper.IsSupported)
            .OrderBy(f => f)
            .ToList();

        if (files.Count == 0)
        {
            throw new ClassifierException("Seçilen klasörde desteklenen bir görüntü (PNG, JPG, BMP) yok.");
        }

        var results = new List<PredictionResult>(files.Count);
        var errors = new List<string>();

        for (int i = 0; i < files.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                results.Add(_classifier.Predict(files[i]));
            }
            catch (ClassifierException ex)
            {
                errors.Add($"{Path.GetFileName(files[i])}: {ex.Message}");
            }

            progress?.Report((i + 1) * 100 / files.Count);
        }

        return new BatchResult(results, errors);
    }
}
