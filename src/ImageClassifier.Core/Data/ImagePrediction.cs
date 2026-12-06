using Microsoft.ML.Data;

namespace ImageClassifier.Core.Data;

/// <summary>
/// Modelin çıktısı. Score dizisindeki her eleman bir kategorinin olasılığıdır.
/// </summary>
public class ImagePrediction
{
    [ColumnName(ModelColumns.PredictedCategory)]
    public string PredictedLabel { get; set; } = string.Empty;

    [ColumnName(ModelColumns.Score)]
    public float[] Score { get; set; } = Array.Empty<float>();
}
