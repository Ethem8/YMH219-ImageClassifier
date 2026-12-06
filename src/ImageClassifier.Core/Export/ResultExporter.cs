using System.Globalization;
using System.Text;
using ImageClassifier.Core.Models;

namespace ImageClassifier.Core.Export;

/// <summary>
/// Tahmin sonuçlarını CSV dosyasına yazar (Excel'de Türkçe karakterler için UTF-8 BOM, ayraç ';').
/// </summary>
public class ResultExporter
{
    private const char Separator = ';';

    public void ExportCsv(IEnumerable<PredictionResult> results, string filePath)
    {
        ArgumentNullException.ThrowIfNull(results);

        var list = results.ToList();
        if (list.Count == 0)
        {
            throw new ClassifierException("Kaydedilecek tahmin sonucu yok.");
        }

        var builder = new StringBuilder();
        builder.AppendLine(string.Join(Separator, "Dosya", "TahminEdilenEtiket", "GuvenSkoru", "TumSkorlar"));

        foreach (var result in list)
        {
            var allScores = string.Join(" | ", result.Scores
                .OrderBy(s => s.Label)
                .Select(s => $"{s.Label}={s.Probability.ToString("0.0000", CultureInfo.InvariantCulture)}"));

            builder.AppendLine(string.Join(Separator,
                Escape(result.FileName),
                Escape(result.PredictedLabel),
                result.Confidence.ToString("0.0000", CultureInfo.InvariantCulture),
                Escape(allScores)));
        }

        try
        {
            File.WriteAllText(filePath, builder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ClassifierException("Dosya kaydedilemedi: " + ex.Message, ex);
        }
    }

    private static string Escape(string value)
    {
        if (value.IndexOfAny(new[] { Separator, '"', '\n', '\r' }) < 0)
        {
            return value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
