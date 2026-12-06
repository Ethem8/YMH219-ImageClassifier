using ImageClassifier.Core.Models;

namespace ImageClassifier.Core.Prediction;

/// <summary>
/// Arayüzün bağımlı olduğu soyutlama. Form, ML.NET detaylarını bilmez.
/// </summary>
public interface IImageClassifier : IDisposable
{
    string ModelPath { get; }

    IReadOnlyList<string> Labels { get; }

    PredictionResult Predict(string imagePath);
}
