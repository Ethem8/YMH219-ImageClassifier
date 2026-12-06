namespace ImageClassifier.Core.Data;

/// <summary>
/// ML.NET pipeline'ında kullanılan kolon adları tek yerde toplanır.
/// </summary>
public static class ModelColumns
{
    public const string LabelKey = "LabelKey";
    public const string Image = "Image";
    public const string Features = "Features";
    public const string PredictedLabelKey = "PredictedLabel";
    public const string PredictedCategory = "PredictedCategory";
    public const string Score = "Score";
}
