using System.IO.Compression;
using ImageClassifier.Core.Data;

namespace ImageClassifier.Core.Training;

/// <summary>
/// Klasör yapısından etiketli veri seti okur.
/// Beklenen yapı: veriSeti/kategoriAdi/resim.png  (alt klasör adı = etiket)
/// </summary>
public class DatasetLoader
{
    public const int MinimumCategoryCount = 2;

    public IReadOnlyList<ImageData> Load(string datasetFolder)
    {
        ExtractArchiveIfNeeded(datasetFolder);

        if (string.IsNullOrWhiteSpace(datasetFolder) || !Directory.Exists(datasetFolder))
        {
            throw new ClassifierException($"Veri seti klasörü bulunamadı: {datasetFolder}");
        }

        var images = new List<ImageData>();

        foreach (var categoryFolder in Directory.GetDirectories(datasetFolder).OrderBy(d => d))
        {
            var label = Path.GetFileName(categoryFolder);

            foreach (var file in Directory.EnumerateFiles(categoryFolder).Where(ImageFileHelper.IsSupported))
            {
                images.Add(new ImageData { ImagePath = Path.GetFullPath(file), Label = label });
            }
        }

        var categoryCount = images.Select(i => i.Label).Distinct().Count();
        if (categoryCount < MinimumCategoryCount)
        {
            throw new ClassifierException(
                $"Eğitim için en az {MinimumCategoryCount} kategori gerekli, bulunan: {categoryCount}. " +
                "Her kategori için ayrı bir alt klasör oluşturun.");
        }

        return images;
    }

    /// <summary>
    /// Depoda veri seti klasör yerine sıkıştırılmış olarak (örn. data/digits.zip) tutulur.
    /// Klasör yoksa ve aynı isimde .zip varsa ilk çalıştırmada açılır.
    /// </summary>
    private static void ExtractArchiveIfNeeded(string datasetFolder)
    {
        if (string.IsNullOrWhiteSpace(datasetFolder) || Directory.Exists(datasetFolder))
        {
            return;
        }

        var folder = Path.GetFullPath(datasetFolder.TrimEnd('\\', '/'));
        var archivePath = folder + ".zip";
        var parent = Path.GetDirectoryName(folder);
        if (!File.Exists(archivePath) || parent is null)
        {
            return;
        }

        try
        {
            ZipFile.ExtractToDirectory(archivePath, parent, overwriteFiles: true);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            throw new ClassifierException("Veri seti arşivi açılamadı: " + ex.Message, ex);
        }
    }
}
