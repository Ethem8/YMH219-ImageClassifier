namespace ImageClassifier.Core.Data;

/// <summary>
/// Desteklenen görüntü uzantılarını ve dosya kontrollerini içerir.
/// </summary>
public static class ImageFileHelper
{
    private static readonly HashSet<string> SupportedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".bmp" };

    public const string DialogFilter = "Görüntü dosyaları (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp";

    public static bool IsSupported(string path) =>
        !string.IsNullOrWhiteSpace(path) && SupportedExtensions.Contains(Path.GetExtension(path));

    public static void EnsureValidImageFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ClassifierException("Görüntü yolu boş olamaz.");
        }

        if (!File.Exists(path))
        {
            throw new ClassifierException($"Görüntü dosyası bulunamadı: {path}");
        }

        if (!IsSupported(path))
        {
            throw new ClassifierException(
                $"Desteklenmeyen dosya türü: {Path.GetExtension(path)}. PNG, JPG veya BMP seçin.");
        }
    }
}
