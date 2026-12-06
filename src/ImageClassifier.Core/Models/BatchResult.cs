namespace ImageClassifier.Core.Models;

/// <summary>
/// Klasör bazlı toplu tahmin sonucu. İşlenemeyen dosyalar Errors listesinde tutulur.
/// </summary>
public record BatchResult(IReadOnlyList<PredictionResult> Results, IReadOnlyList<string> Errors);
