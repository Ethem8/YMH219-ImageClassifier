using System.Globalization;
using ImageClassifier.Core;
using ImageClassifier.Core.Data;
using ImageClassifier.Core.Export;
using ImageClassifier.Core.Models;
using ImageClassifier.Core.Prediction;

namespace ImageClassifier.App.Forms;

/// <summary>
/// Ana pencere: görüntü seçme, tahmin gösterme, toplu tahmin ve sonuç kaydetme.
/// ML işlemleri arka planda (Task.Run) çalışır, arayüz donmaz.
/// </summary>
public partial class MainForm : Form
{
    private static readonly string DefaultModelPath =
        Path.Combine(AppContext.BaseDirectory, "Model", "model.zip");

    private readonly ResultExporter _exporter = new();
    private readonly List<PredictionResult> _history = new();
    private IImageClassifier? _classifier;

    public MainForm()
    {
        BuildLayout();
        UpdateButtons(isBusy: false);
        Load += OnFormLoad;
        FormClosed += (_, _) =>
        {
            _classifier?.Dispose();
            _pictureBox.Image?.Dispose();
        };
    }

    private void OnFormLoad(object? sender, EventArgs e)
    {
        if (File.Exists(DefaultModelPath))
        {
            TryLoadModel(DefaultModelPath);
        }
        else
        {
            SetStatus("Model bulunamadı. Önce Trainer projesiyle modeli eğitin veya 'Model Yükle' ile bir model seçin.");
            MessageBox.Show(
                $"Varsayılan model bulunamadı:\n{DefaultModelPath}\n\n" +
                "Modeli eğitmek için ImageClassifier.Trainer projesini çalıştırın ya da 'Model Yükle...' ile model.zip seçin.",
                "Model Yok", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // ---------------- Model ----------------

    private void OnLoadModelClick(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Model dosyasını seçin",
            Filter = "ML.NET modeli (*.zip)|*.zip"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            TryLoadModel(dialog.FileName);
        }
    }

    private void TryLoadModel(string modelPath)
    {
        try
        {
            var newClassifier = new ImageClassifierService(modelPath);
            _classifier?.Dispose();
            _classifier = newClassifier;

            _modelLabel.Text = $"Model: {Path.GetFileName(modelPath)} · {_classifier.Labels.Count} kategori";
            SetStatus($"Model yüklendi. Kategoriler: {string.Join(", ", _classifier.Labels)}");
        }
        catch (ClassifierException ex)
        {
            ShowError(ex.Message, "Model Yüklenemedi");
        }
        finally
        {
            UpdateButtons(isBusy: false);
        }
    }

    // ---------------- Tek görüntü ----------------

    private async void OnSelectImageClick(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Sınıflandırılacak görüntüyü seçin",
            Filter = ImageFileHelper.DialogFilter
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        await PredictSingleAsync(dialog.FileName);
    }

    private async Task PredictSingleAsync(string imagePath)
    {
        if (_classifier is null)
        {
            ShowError("Önce bir model yükleyin.", "Model Yok");
            return;
        }

        try
        {
            ImageFileHelper.EnsureValidImageFile(imagePath);
            ShowImage(imagePath);

            UpdateButtons(isBusy: true);
            SetStatus("Tahmin yapılıyor...");

            var classifier = _classifier;
            var result = await Task.Run(() => classifier.Predict(imagePath));

            ShowPrediction(result);
            AddToHistory(result);
            SetStatus($"Tahmin tamamlandı: {result.FileName} → {result.PredictedLabel}");
        }
        catch (ClassifierException ex)
        {
            ShowError(ex.Message, "Tahmin Yapılamadı");
            SetStatus("Tahmin başarısız.");
        }
        finally
        {
            UpdateButtons(isBusy: false);
        }
    }

    // ---------------- Toplu tahmin ----------------

    private async void OnBatchPredictClick(object? sender, EventArgs e)
    {
        if (_classifier is null)
        {
            ShowError("Önce bir model yükleyin.", "Model Yok");
            return;
        }

        using var dialog = new FolderBrowserDialog
        {
            Description = "Tahmin edilecek görüntülerin bulunduğu klasörü seçin",
            UseDescriptionForTitle = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var folder = dialog.SelectedPath;
        var classifier = _classifier;
        var progress = new Progress<int>(percent => _progressBar.Value = Math.Clamp(percent, 0, 100));

        try
        {
            UpdateButtons(isBusy: true);
            _progressBar.Value = 0;
            _progressBar.Visible = true;
            SetStatus("Toplu tahmin yapılıyor...");

            var batch = await Task.Run(() => new BatchPredictor(classifier).PredictFolder(folder, progress));

            foreach (var result in batch.Results)
            {
                AddToHistory(result);
            }

            if (batch.Results.Count > 0)
            {
                ShowImage(batch.Results[^1].ImagePath);
                ShowPrediction(batch.Results[^1]);
            }

            SetStatus($"Toplu tahmin bitti: {batch.Results.Count} başarılı, {batch.Errors.Count} hatalı.");

            if (batch.Errors.Count > 0)
            {
                MessageBox.Show(
                    "Bazı dosyalar işlenemedi:\n\n" + string.Join("\n", batch.Errors.Take(10)),
                    "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (ClassifierException ex)
        {
            ShowError(ex.Message, "Toplu Tahmin Yapılamadı");
            SetStatus("Toplu tahmin başarısız.");
        }
        finally
        {
            _progressBar.Visible = false;
            UpdateButtons(isBusy: false);
        }
    }

    // ---------------- Kaydetme ----------------

    private void OnSaveResultsClick(object? sender, EventArgs e)
    {
        if (_history.Count == 0)
        {
            ShowError("Kaydedilecek tahmin sonucu yok.", "Bilgi");
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Tahmin sonuçlarını kaydet",
            Filter = "CSV dosyası (*.csv)|*.csv",
            FileName = $"tahminler_{DateTime.Now:yyyyMMdd_HHmm}.csv"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _exporter.ExportCsv(_history, dialog.FileName);
            SetStatus($"{_history.Count} sonuç kaydedildi: {dialog.FileName}");
            MessageBox.Show("Sonuçlar kaydedildi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (ClassifierException ex)
        {
            ShowError(ex.Message, "Kaydetme Hatası");
        }
    }

    // ---------------- Arayüz güncelleme ----------------

    private void OnHistorySelectionChanged(object? sender, EventArgs e)
    {
        if (_historyList.SelectedItems.Count == 0 || _historyList.SelectedItems[0].Tag is not PredictionResult result)
        {
            return;
        }

        try
        {
            ShowImage(result.ImagePath);
        }
        catch (ClassifierException)
        {
            _pictureBox.Image = null;
        }

        ShowPrediction(result);
    }

    private void ShowImage(string imagePath)
    {
        try
        {
            // Dosyayı kilitlememek için önce belleğe kopyalanır.
            using var stream = new FileStream(imagePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var original = Image.FromStream(stream);
            var copy = new Bitmap(original);

            var old = _pictureBox.Image;
            _pictureBox.Image = copy;
            old?.Dispose();

            _fileNameLabel.Text = $"{Path.GetFileName(imagePath)}  ({original.Width}x{original.Height})";
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            throw new ClassifierException($"Görüntü açılamadı: {Path.GetFileName(imagePath)}", ex);
        }
    }

    private void ShowPrediction(PredictionResult result)
    {
        int percent = (int)Math.Round(result.Confidence * 100);

        _predictionLabel.Text = $"Tahmin: {result.PredictedLabel}";
        _confidenceLabel.Text = $"Güven skoru: %{(result.Confidence * 100).ToString("0.0", CultureInfo.CurrentCulture)}";
        _confidenceBar.Value = Math.Clamp(percent, 0, 100);
        _predictionLabel.ForeColor = result.Confidence >= 0.7f ? Color.SeaGreen : Color.DarkOrange;

        _scoresList.BeginUpdate();
        _scoresList.Items.Clear();
        foreach (var score in result.Scores)
        {
            var item = new ListViewItem(score.Label);
            item.SubItems.Add($"%{score.Probability * 100:0.00}");
            if (score.Label == result.PredictedLabel)
            {
                item.Font = new Font(_scoresList.Font, FontStyle.Bold);
            }

            _scoresList.Items.Add(item);
        }

        _scoresList.EndUpdate();
    }

    private void AddToHistory(PredictionResult result)
    {
        _history.Add(result);

        var item = new ListViewItem(result.FileName) { Tag = result };
        item.SubItems.Add(result.PredictedLabel);
        item.SubItems.Add($"%{result.Confidence * 100:0.0}");
        _historyList.Items.Add(item);
        item.EnsureVisible();
    }

    private void UpdateButtons(bool isBusy)
    {
        bool hasModel = _classifier is not null;
        _selectImageButton.Enabled = !isBusy && hasModel;
        _batchButton.Enabled = !isBusy && hasModel;
        _loadModelButton.Enabled = !isBusy;
        _saveButton.Enabled = !isBusy && _history.Count > 0;
        UseWaitCursor = isBusy;
    }

    private void SetStatus(string message) => _statusLabel.Text = message;

    private void ShowError(string message, string title) =>
        MessageBox.Show(this, message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
}
