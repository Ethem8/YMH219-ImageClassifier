namespace ImageClassifier.Core.Models;

/// <summary>
/// Eğitim sonunda üretilen özet: veri sayıları, kategoriler ve test metrikleri.
/// </summary>
public record TrainingReport(
    int ImageCount,
    int TrainCount,
    int TestCount,
    IReadOnlyList<string> Labels,
    double MicroAccuracy,
    double MacroAccuracy,
    double LogLoss,
    string ConfusionTable,
    TimeSpan Duration,
    string ModelPath);
