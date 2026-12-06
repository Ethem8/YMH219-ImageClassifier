namespace ImageClassifier.Core.Data;

/// <summary>
/// Modele verilen giriş satırı: görüntünün dosya yolu ve (eğitimde) etiketi.
/// Tahmin sırasında Label boş bırakılır.
/// </summary>
public class ImageData
{
    public string ImagePath { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;
}
