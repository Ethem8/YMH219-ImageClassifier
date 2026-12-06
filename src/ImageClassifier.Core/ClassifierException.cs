namespace ImageClassifier.Core;

/// <summary>
/// Uygulamanın kendi hata tipi. Arayüz bu hatayı yakalayıp kullanıcıya anlaşılır mesaj gösterir.
/// </summary>
public class ClassifierException : Exception
{
    public ClassifierException(string message) : base(message)
    {
    }

    public ClassifierException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
