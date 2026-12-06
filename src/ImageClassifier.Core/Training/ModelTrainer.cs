using System.Diagnostics;
using ImageClassifier.Core.Data;
using ImageClassifier.Core.Models;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace ImageClassifier.Core.Training;

/// <summary>
/// ML.NET ile görüntü sınıflandırma modelini kodla eğitir ve .zip olarak kaydeder.
/// Pipeline: etiketi anahtara çevir -> görüntüyü yükle -> 32x32 boyutla -> pikselleri özelliğe çevir
/// -> SDCA Maximum Entropy (çok sınıflı) -> tahmin anahtarını tekrar metin etikete çevir.
/// </summary>
public class ModelTrainer
{
    public const int ImageSize = 32;

    private readonly MLContext _mlContext;
    private readonly DatasetLoader _datasetLoader;
    private readonly int _seed;

    public ModelTrainer(int seed = 42)
    {
        _seed = seed;
        _mlContext = new MLContext(seed);
        _datasetLoader = new DatasetLoader();
    }

    public TrainingReport Train(
        string datasetFolder,
        string modelPath,
        double testFraction = 0.2,
        IProgress<string>? progress = null)
    {
        if (testFraction <= 0 || testFraction >= 1)
        {
            throw new ClassifierException("Test oranı 0 ile 1 arasında olmalıdır.");
        }

        var stopwatch = Stopwatch.StartNew();

        var images = _datasetLoader.Load(datasetFolder);
        var labels = images.Select(i => i.Label).Distinct().OrderBy(l => l).ToList();
        progress?.Report($"{images.Count} görüntü, {labels.Count} kategori yüklendi: {string.Join(", ", labels)}");

        IDataView allData = _mlContext.Data.LoadFromEnumerable(images);
        allData = _mlContext.Data.ShuffleRows(allData, seed: _seed);
        var split = _mlContext.Data.TrainTestSplit(allData, testFraction, seed: _seed);

        int trainCount = CountRows(split.TrainSet);
        int testCount = CountRows(split.TestSet);
        progress?.Report($"Eğitim: {trainCount} görüntü, Test: {testCount} görüntü");

        progress?.Report("Model eğitiliyor...");
        ITransformer model;
        try
        {
            model = BuildPipeline().Fit(split.TrainSet);
        }
        catch (Exception ex)
        {
            throw new ClassifierException("Model eğitimi sırasında hata oluştu: " + ex.Message, ex);
        }

        progress?.Report("Test verisiyle değerlendiriliyor...");
        var testPredictions = model.Transform(split.TestSet);
        var metrics = _mlContext.MulticlassClassification.Evaluate(
            testPredictions,
            labelColumnName: ModelColumns.LabelKey,
            scoreColumnName: ModelColumns.Score,
            predictedLabelColumnName: ModelColumns.PredictedLabelKey);

        SaveModel(model, allData.Schema, modelPath);
        progress?.Report($"Model kaydedildi: {Path.GetFullPath(modelPath)}");

        stopwatch.Stop();

        return new TrainingReport(
            images.Count,
            trainCount,
            testCount,
            labels,
            metrics.MicroAccuracy,
            metrics.MacroAccuracy,
            metrics.LogLoss,
            metrics.ConfusionMatrix.GetFormattedConfusionTable(),
            stopwatch.Elapsed,
            Path.GetFullPath(modelPath));
    }

    private IEstimator<ITransformer> BuildPipeline()
    {
        return _mlContext.Transforms.Conversion
            .MapValueToKey(ModelColumns.LabelKey, nameof(ImageData.Label))
            .Append(_mlContext.Transforms.LoadImages(
                outputColumnName: ModelColumns.Image,
                imageFolder: null,
                inputColumnName: nameof(ImageData.ImagePath)))
            .Append(_mlContext.Transforms.ResizeImages(
                outputColumnName: ModelColumns.Image,
                imageWidth: ImageSize,
                imageHeight: ImageSize,
                inputColumnName: ModelColumns.Image))
            .Append(_mlContext.Transforms.ExtractPixels(
                outputColumnName: ModelColumns.Features,
                inputColumnName: ModelColumns.Image,
                scaleImage: 1f / 255f))
            .Append(_mlContext.MulticlassClassification.Trainers.SdcaMaximumEntropy(
                labelColumnName: ModelColumns.LabelKey,
                featureColumnName: ModelColumns.Features,
                maximumNumberOfIterations: 100))
            .Append(_mlContext.Transforms.Conversion.MapKeyToValue(
                outputColumnName: ModelColumns.PredictedCategory,
                inputColumnName: ModelColumns.PredictedLabelKey));
    }

    private void SaveModel(ITransformer model, DataViewSchema inputSchema, string modelPath)
    {
        try
        {
            var folder = Path.GetDirectoryName(Path.GetFullPath(modelPath));
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            _mlContext.Model.Save(model, inputSchema, modelPath);
        }
        catch (Exception ex)
        {
            throw new ClassifierException("Model dosyası kaydedilemedi: " + ex.Message, ex);
        }
    }

    private static int CountRows(IDataView data) =>
        data.GetColumn<string>(nameof(ImageData.Label)).Count();
}
