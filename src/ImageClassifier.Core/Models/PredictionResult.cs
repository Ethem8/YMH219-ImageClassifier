namespace ImageClassifier.Core.Models;

/// <summary>Bir kategorinin olasılık değeri.</summary>
public record ClassScore(string Label, float Probability);

/// <summary>
/// Tek bir görüntü için arayüze döndürülen sonuç.
/// Scores listesi olasılığa göre büyükten küçüğe sıralıdır.
/// </summary>
public record PredictionResult(
    string ImagePath,
    string PredictedLabel,
    float Confidence,
    IReadOnlyList<ClassScore> Scores)
{
    public string FileName => Path.GetFileName(ImagePath);
}
