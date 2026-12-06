using ImageClassifier.Core;
using ImageClassifier.Core.Training;

// Kullanım:
//   dotnet run --project src/ImageClassifier.Trainer                      (varsayılan: data/digits -> model/model.zip)
//   dotnet run --project src/ImageClassifier.Trainer -- <veriSeti> <model.zip>

Console.OutputEncoding = System.Text.Encoding.UTF8;

string repoRoot = FindRepoRoot();
string datasetFolder = args.Length > 0 ? args[0] : Path.Combine(repoRoot, "data", "digits");
string modelPath = args.Length > 1 ? args[1] : Path.Combine(repoRoot, "model", "model.zip");

Console.WriteLine("=== YMH219 ML.NET Görüntü Sınıflandırma - Model Eğitimi ===");
Console.WriteLine($"Veri seti : {datasetFolder}");
Console.WriteLine($"Model     : {modelPath}");
Console.WriteLine();

try
{
    var trainer = new ModelTrainer();
    var report = trainer.Train(datasetFolder, modelPath, progress: new ConsoleProgress());

    Console.WriteLine();
    Console.WriteLine($"Kategoriler     : {string.Join(", ", report.Labels)}");
    Console.WriteLine($"Toplam / Eğitim / Test : {report.ImageCount} / {report.TrainCount} / {report.TestCount}");
    Console.WriteLine($"Doğruluk (micro): {report.MicroAccuracy:P2}");
    Console.WriteLine($"Doğruluk (macro): {report.MacroAccuracy:P2}");
    Console.WriteLine($"LogLoss         : {report.LogLoss:0.####}");
    Console.WriteLine($"Süre            : {report.Duration.TotalSeconds:0.0} sn");
    Console.WriteLine();
    Console.WriteLine(report.ConfusionTable);
    return 0;
}
catch (ClassifierException ex)
{
    Console.Error.WriteLine("HATA: " + ex.Message);
    return 1;
}

static string FindRepoRoot()
{
    var directory = new DirectoryInfo(AppContext.BaseDirectory);
    while (directory != null)
    {
        if (File.Exists(Path.Combine(directory.FullName, "YMH219-ImageClassifier.sln")))
        {
            return directory.FullName;
        }

        directory = directory.Parent;
    }

    return Directory.GetCurrentDirectory();
}

internal sealed class ConsoleProgress : IProgress<string>
{
    public void Report(string value) => Console.WriteLine("> " + value);
}
