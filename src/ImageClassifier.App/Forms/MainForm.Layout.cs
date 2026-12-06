namespace ImageClassifier.App.Forms;

/// <summary>
/// Formun kontrolleri ve yerleşimi. Olay mantığı MainForm.cs dosyasındadır.
/// </summary>
public partial class MainForm
{
    private Button _selectImageButton = null!;
    private Button _batchButton = null!;
    private Button _saveButton = null!;
    private Button _loadModelButton = null!;
    private PictureBox _pictureBox = null!;
    private Label _fileNameLabel = null!;
    private Label _predictionLabel = null!;
    private Label _confidenceLabel = null!;
    private ProgressBar _confidenceBar = null!;
    private ListView _scoresList = null!;
    private ListView _historyList = null!;
    private ToolStripStatusLabel _statusLabel = null!;
    private ToolStripStatusLabel _modelLabel = null!;
    private ToolStripProgressBar _progressBar = null!;

    private void BuildLayout()
    {
        SuspendLayout();

        Text = "YMH219 · ML.NET Görüntü Sınıflandırıcı";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1040, 680);
        MinimumSize = new Size(880, 560);
        Font = new Font("Segoe UI", 9.5f);

        // --- Üst buton çubuğu ---
        _selectImageButton = CreateButton("Görüntü Seç...", OnSelectImageClick);
        _batchButton = CreateButton("Klasörü Toplu Tahmin Et...", OnBatchPredictClick);
        _saveButton = CreateButton("Sonuçları Kaydet (CSV)...", OnSaveResultsClick);
        _loadModelButton = CreateButton("Model Yükle...", OnLoadModelClick);

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(8, 8, 8, 4),
            WrapContents = false
        };
        toolbar.Controls.AddRange(new Control[] { _selectImageButton, _batchButton, _saveButton, _loadModelButton });

        // --- Sol: görüntü ---
        _fileNameLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 26,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = "Henüz görüntü seçilmedi."
        };

        _pictureBox = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White
        };

        var imageGroup = new GroupBox { Text = "Seçilen Görüntü", Dock = DockStyle.Fill, Padding = new Padding(8) };
        imageGroup.Controls.Add(_pictureBox);
        imageGroup.Controls.Add(_fileNameLabel);

        // --- Sağ üst: tahmin ---
        _predictionLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 48,
            Font = new Font("Segoe UI", 20f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Text = "Tahmin: -"
        };

        _confidenceLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 24,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = "Güven skoru: -"
        };

        _confidenceBar = new ProgressBar { Dock = DockStyle.Top, Height = 18, Minimum = 0, Maximum = 100 };

        var predictionGroup = new GroupBox { Text = "Tahmin Sonucu", Dock = DockStyle.Fill, Padding = new Padding(8) };
        // Dock=Top kontrollerde son eklenen en üstte durur.
        predictionGroup.Controls.Add(_confidenceBar);
        predictionGroup.Controls.Add(_confidenceLabel);
        predictionGroup.Controls.Add(_predictionLabel);

        // --- Sağ orta: tüm sınıf skorları ---
        _scoresList = CreateListView(("Kategori", 140), ("Olasılık", 120));
        var scoresGroup = new GroupBox { Text = "Tüm Kategorilerin Güven Skorları", Dock = DockStyle.Fill, Padding = new Padding(8) };
        scoresGroup.Controls.Add(_scoresList);

        // --- Sağ alt: tahmin geçmişi / toplu sonuçlar ---
        _historyList = CreateListView(("Dosya", 190), ("Tahmin", 80), ("Güven", 80));
        _historyList.SelectedIndexChanged += OnHistorySelectionChanged;
        var historyGroup = new GroupBox { Text = "Tahmin Geçmişi (tek + toplu)", Dock = DockStyle.Fill, Padding = new Padding(8) };
        historyGroup.Controls.Add(_historyList);

        var rightPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        rightPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 140));
        rightPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        rightPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        rightPanel.Controls.Add(predictionGroup, 0, 0);
        rightPanel.Controls.Add(scoresGroup, 0, 1);
        rightPanel.Controls.Add(historyGroup, 0, 2);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            Padding = new Padding(8, 0, 8, 0)
        };
        split.Panel1.Controls.Add(imageGroup);
        split.Panel2.Controls.Add(rightPanel);

        // --- Durum çubuğu ---
        _statusLabel = new ToolStripStatusLabel("Hazır") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        _modelLabel = new ToolStripStatusLabel("Model: yüklenmedi");
        _progressBar = new ToolStripProgressBar { Size = new Size(160, 16), Visible = false };
        var statusStrip = new StatusStrip();
        statusStrip.Items.AddRange(new ToolStripItem[] { _statusLabel, _progressBar, _modelLabel });

        Controls.Add(split);
        Controls.Add(toolbar);
        Controls.Add(statusStrip);

        ResumeLayout(performLayout: true);

        // SplitContainer genişliği form gösterildikten sonra belli olur.
        Shown += (_, _) => split.SplitterDistance = Math.Max(300, split.Width / 2 - 40);
    }

    private static Button CreateButton(string text, EventHandler onClick)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 34,
            Padding = new Padding(8, 2, 8, 2),
            Margin = new Padding(0, 0, 8, 0)
        };
        button.Click += onClick;
        return button;
    }

    private static ListView CreateListView(params (string Text, int Width)[] columns)
    {
        var listView = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
            MultiSelect = false,
            HideSelection = false
        };

        foreach (var (text, width) in columns)
        {
            listView.Columns.Add(text, width);
        }

        return listView;
    }
}
