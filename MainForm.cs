using FaceRecognition.Services;
using OpenCvSharp;
using System.Drawing.Imaging;

namespace FaceRecognition;

public sealed class MainForm : Form
{
    private readonly PictureBox preview = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(14, 22, 36) };
    private readonly Label status = new() { AutoSize = true, Text = "Hazır · Kamera veya bir görüntü seçin.", ForeColor = Color.FromArgb(42, 98, 126), Padding = new Padding(12) };
    private readonly Label summary = new() { AutoSize = true, Text = "Model henüz eğitilmedi", Padding = new Padding(0, 12, 0, 8) };
    private readonly ListBox results = new() { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, IntegralHeight = false };
    private readonly ListBox sampleList = new() { Height = 120, Width = 260, BorderStyle = BorderStyle.FixedSingle };
    private readonly TextBox labelInput = new() { PlaceholderText = "Örn. Yunus (gönüllü örnek)", Width = 260, MaxLength = 40 };
    private readonly CheckBox consent = new() { Text = "Kendime ait / izinli yerel örnek", AutoSize = true };
    private readonly NumericUpDown cameraIndex = new() { Minimum = 0, Maximum = 9, Width = 65 };
    private readonly NumericUpDown threshold = new() { Minimum = 1, Maximum = 200, Value = 70, Width = 75 };
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 120 };
    private FaceEngine? engine;
    private SampleStore? store;
    private VideoCapture? capture;
    private Mat? current;
    private IReadOnlyList<FaceMatch> matches = [];
    private readonly bool screenshots;
    private bool closing;
    private readonly string dataPath;
    private Button startButton = null!;
    private Button stopButton = null!;

    public MainForm(bool screenshots = false)
    {
        this.screenshots = screenshots;
        AutoScaleMode = AutoScaleMode.None;
        dataPath = screenshots ? Path.Combine(Path.GetTempPath(), "YMH219-Screenshots-" + Guid.NewGuid().ToString("N"))
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YMH219-FaceRecognition", "Samples");
        Text = "YMH219 · Yüz Algılama ve Tanıma | Yunus Çataltaş";
        Size = new System.Drawing.Size(1220, 820);
        MinimumSize = new System.Drawing.Size(1040, 740);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9);
        BackColor = Color.FromArgb(242, 246, 250);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(22) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        Controls.Add(root);
        var heading = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        heading.Controls.Add(new Label { Text = "YÜZ ALGILAMA / TANIMA", Font = new Font("Segoe UI", 23, FontStyle.Bold), ForeColor = Color.FromArgb(23, 44, 66), AutoSize = true });
        heading.Controls.Add(new Label { Text = "OpenCV + LBPH   •   Yerel eğitim   •   YMH 219 / Yunus Çataltaş", AutoSize = true, ForeColor = Color.DimGray });
        root.Controls.Add(heading, 0, 0);
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        toolbar.Controls.Add(new Label { Text = "Kamera", AutoSize = true, Padding = new Padding(0, 10, 0, 0) });
        toolbar.Controls.Add(cameraIndex);
        startButton = MakeButton("Kamera Başlat", StartCamera);
        stopButton = MakeButton("Durdur", StopCamera);
        stopButton.Enabled = false;
        toolbar.Controls.Add(startButton); toolbar.Controls.Add(stopButton);
        toolbar.Controls.Add(MakeButton("Görüntü Seç", SelectImage));
        toolbar.Controls.Add(MakeButton("Demo Aç", () => OpenImage(Asset("demo-faces.png"))));
        root.Controls.Add(toolbar, 0, 1);
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 330));
        body.Controls.Add(preview, 0, 0);
        var side = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(18, 0, 0, 0) };
        side.Controls.Add(Title("01 / YEREL EĞİTİM"));
        side.Controls.Add(new Label { Text = "Tek yüz içeren görüntüyü açın;\netiket ve izin onayı ile örnek ekleyin.", AutoSize = true });
        side.Controls.Add(labelInput); side.Controls.Add(consent);
        side.Controls.Add(MakeButton("Yüz Örneği Ekle", AddSample));
        side.Controls.Add(sampleList);
        side.Controls.Add(MakeButton("Modeli Eğit", Train));
        side.Controls.Add(MakeButton("İki Etiketli Demo Kur", InstallDemo));
        side.Controls.Add(MakeButton("Yerel Veriyi Sil", ClearSamples));
        side.Controls.Add(summary);
        side.Controls.Add(Title("02 / TAHMİN AYARLARI"));
        side.Controls.Add(new Label { Text = "LBPH uzaklık eşiği (düşük = sıkı)", AutoSize = true });
        side.Controls.Add(threshold);
        side.Controls.Add(new Label { Text = "Uzaklık olasılık/yüzde değildir.\nEşik üstü sonuç: Bilinmeyen.", AutoSize = true, ForeColor = Color.DimGray });
        side.Controls.Add(new Label { Text = "Veriler yalnızca bu bilgisayarda saklanır.", AutoSize = true, ForeColor = Color.DimGray });
        body.Controls.Add(side, 1, 0);
        var display = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        display.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); display.RowStyles.Add(new RowStyle(SizeType.Absolute, 130));
        body.Controls.Remove(preview); display.Controls.Add(preview, 0, 0); display.Controls.Add(results, 0, 1); body.Controls.Add(display, 0, 0);
        root.Controls.Add(body, 0, 2); root.Controls.Add(status, 0, 3);
        timer.Tick += (_, _) => Guard(ReadCamera);
        threshold.ValueChanged += (_, _) => Guard(() => { if (engine is null) return; engine.Threshold = (double)threshold.Value; Render(); });
        Shown += (_, _) => Guard(Initialize);
    }

    private static Label Title(string text) => new() { Text = text, AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = Color.FromArgb(19, 112, 121), Padding = new Padding(0, 8, 0, 8) };
    private Button MakeButton(string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true, Height = 36, FlatStyle = FlatStyle.Flat, BackColor = Color.White, Padding = new Padding(8, 3, 8, 3), Margin = new Padding(3, 3, 5, 3) };
        button.Click += (_, _) => Guard(action);
        return button;
    }
    private static string Asset(string name) => Path.Combine(AppContext.BaseDirectory, "Assets", name);
    private void Initialize()
    {
        engine = new FaceEngine(Asset("haarcascade_frontalface_default.xml"));
        store = new SampleStore(dataPath);
        RefreshSamples();
        if (store.Entries.Select(e => e.Label).Distinct().Count() >= 2) Train();
        if (screenshots)
        {
            RunUiChecks();
            OpenImage(Asset("demo-faces.png"));
            SaveScreenshot("01-yuz-algilama.png");
            InstallDemo();
            SaveScreenshot("02-etiketli-tanima.png");
            BeginInvoke(Close);
        }
    }
    private void RunUiChecks()
    {
        Directory.CreateDirectory("artifacts");
        var checks = new List<string>();
        // Guard normally closes screenshot mode on unexpected failures. These expected
        // validation errors are tested directly so the form remains open for capture.
        void Validation(Action action, string text, string name)
        {
            try { action(); } catch (Exception ex)
            {
                if (!ex.Message.Contains(text)) throw;
                checks.Add("PASS: " + name); return;
            }
            throw new Exception("UI test failed: " + name);
        }
        Validation(Train, "en az iki", "Training without samples rejected");
        Validation(AddSample, "onay", "Consent required before storing face");
        consent.Checked = true;
        Validation(AddSample, "tam olarak bir", "Empty image cannot become a sample");
        consent.Checked = false;
        Validation(() => OpenImage(Asset("missing.png")), "bulunamadı", "Missing image reported");
        var badImage = Path.Combine(dataPath, "invalid.png");
        File.WriteAllText(badImage, "not an image");
        Validation(() => OpenImage(badImage), "okunamadı", "Corrupt image reported");
        File.WriteAllLines("artifacts/ui-test.txt", checks);
    }
    private void Guard(Action action)
    {
        try { action(); }
        catch (Exception ex)
        {
            if (capture is not null) StopCamera();
            status.Text = "Hata: " + ex.Message;
            status.ForeColor = Color.Firebrick;
            if (screenshots)
            {
                Directory.CreateDirectory("artifacts");
                File.WriteAllText("artifacts/screenshot-error.txt", ex.ToString());
                Environment.ExitCode = 1;
                BeginInvoke(Close);
            }
        }
    }
    private void Ready() { if (engine is null || store is null) throw new InvalidOperationException("Model yüklenemedi. Assets klasörünü kontrol edip uygulamayı yeniden açın."); }
    private void StartCamera()
    {
        Ready(); StopCamera();
        var next = new VideoCapture();
        try
        {
            if (!next.Open((int)cameraIndex.Value, VideoCaptureAPIs.DSHOW)) throw new IOException("Kamera açılamadı. Kamera numarasını, Windows izinlerini ve başka uygulamaları kontrol edin.");
            capture = next; startButton.Enabled = false; stopButton.Enabled = true; cameraIndex.Enabled = false;
            timer.Start(); status.Text = "Kamera aktif · Görüntüler otomatik kaydedilmez.";
        }
        catch { next.Dispose(); throw; }
    }
    private void StopCamera()
    {
        timer.Stop(); capture?.Dispose(); capture = null;
        startButton.Enabled = true; stopButton.Enabled = false; cameraIndex.Enabled = true;
        status.Text = "Kamera durduruldu.";
    }
    private void ReadCamera()
    {
        using var frame = new Mat();
        if (capture is null || !capture.Read(frame) || frame.Empty()) throw new IOException("Kameradan görüntü alınamadı; bağlantı kesilmiş olabilir.");
        SetFrame(frame.Clone());
    }
    private void SelectImage()
    {
        using var dialog = new OpenFileDialog { Title = "Yerel ve izinli görüntü seçin", Filter = "Görüntüler|*.png;*.jpg;*.jpeg;*.bmp;*.webp" };
        if (dialog.ShowDialog(this) == DialogResult.OK) OpenImage(dialog.FileName);
    }
    private void OpenImage(string path)
    {
        Ready();
        if (!File.Exists(path)) throw new FileNotFoundException("Görüntü dosyası bulunamadı.", path);
        var frame = Cv2.ImRead(path);
        if (frame.Empty()) { frame.Dispose(); throw new InvalidDataException("Görüntü okunamadı. Geçerli bir resim seçin."); }
        if (frame.Width > 6000 || frame.Height > 6000) { frame.Dispose(); throw new InvalidDataException("En fazla 6000 × 6000 piksel görüntü kullanın."); }
        StopCamera(); SetFrame(frame); status.Text = $"Görüntü açıldı · {matches.Count} yüz · {Path.GetFileName(path)}";
    }
    private void SetFrame(Mat frame) { current?.Dispose(); current = frame; Render(); }
    private void Render()
    {
        if (current is null || engine is null) return;
        matches = engine.Analyze(current);
        using var annotated = current.Clone();
        results.Items.Clear();
        foreach (var (face, index) in matches.Select((f, i) => (f, i)))
        {
            var color = face.Label == "Bilinmeyen" ? new Scalar(40, 160, 245) : new Scalar(130, 205, 40);
            Cv2.Rectangle(annotated, face.Bounds, color, 3);
            Cv2.PutText(annotated, $"#{index + 1}", new OpenCvSharp.Point(face.Bounds.X, Math.Max(24, face.Bounds.Y - 8)), HersheyFonts.HersheySimplex, .8, color, 2);
            results.Items.Add($"Yüz #{index + 1}  •  {face.Label}  •  " + (face.Distance is double d ? $"LBPH uzaklığı: {d:F1}" : "Tanıma için modeli eğitin"));
        }
        if (matches.Count == 0) results.Items.Add("Yüz algılanamadı. Önden, aydınlık ve daha yakın bir görüntü deneyin.");
        using var stream = new MemoryStream(annotated.ToBytes(".bmp"));
        using var decoded = new Bitmap(stream);
        var old = preview.Image; preview.Image = new Bitmap(decoded); old?.Dispose();
        status.ForeColor = Color.FromArgb(42, 98, 126);
    }
    private void AddSample()
    {
        Ready();
        if (!consent.Checked) throw new InvalidOperationException("Yalnızca kendinize ait veya izinli örnekler için onay kutusunu işaretleyin.");
        if (current is null || matches.Count != 1) throw new InvalidOperationException("Örnek eklemek için tam olarak bir yüz içeren görüntü kullanın.");
        using var face = FaceEngine.Normalize(current, matches[0].Bounds);
        store!.Add(labelInput.Text, face); RefreshSamples();
        summary.Text = "Örnek eklendi · Modeli yeniden eğitin.";
        status.Text = "Örnek yerel klasöre kaydedildi.";
    }
    private void RefreshSamples()
    {
        sampleList.Items.Clear();
        foreach (var group in store!.Entries.GroupBy(e => e.Label)) sampleList.Items.Add($"{group.Key}  ·  {group.Count()} örnek");
        summary.Text = $"{store.Entries.Count} örnek / {sampleList.Items.Count} etiket";
    }
    private void Train()
    {
        Ready(); engine!.Train(store!.GetTrainingSamples()); RefreshSamples();
        summary.Text += " · Model eğitildi"; Render(); status.Text = "LBPH modeli yerel örneklerle eğitildi.";
    }
    private void InstallDemo()
    {
        Ready();
        using var sheet = Cv2.ImRead(Asset("demo-faces.png"));
        if (sheet.Empty()) throw new FileNotFoundException("Demo görseli bulunamadı.");
        for (var row = 0; row < 2; row++)
        for (var column = 0; column < 2; column++)
        {
            var label = column == 0 ? "Demo A (sentetik)" : "Demo B (sentetik)";
            if (store!.Entries.Count(e => e.Label == label) >= 2) continue;
            using var cell = new Mat(sheet, new Rect(column * sheet.Width / 2, row * sheet.Height / 2, sheet.Width / 2, sheet.Height / 2));
            var faces = engine!.Detect(cell);
            if (faces.Length != 1) throw new InvalidDataException("Demo hücresinde tam bir yüz algılanamadı.");
            using var face = FaceEngine.Normalize(cell, faces[0]);
            store.Add(label, face);
        }
        Train(); OpenImage(Asset("demo-faces.png"));
        status.Text = "İki sentetik etiketle demo · Eğitim görüntüleri üzerinde gösterim; doğruluk testi değildir.";
    }
    private void ClearSamples()
    {
        Ready();
        if (MessageBox.Show(this, "Bu uygulamanın yerel yüz örnekleri silinsin mi?", "Yerel veriyi sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        store!.Clear(); engine!.Dispose(); engine = new FaceEngine(Asset("haarcascade_frontalface_default.xml")) { Threshold = (double)threshold.Value };
        RefreshSamples(); Render(); status.Text = "Yerel örnekler silindi; model sıfırlandı.";
    }
    private void SaveScreenshot(string name)
    {
        Directory.CreateDirectory("docs/screenshots");
        Refresh();
        using var bitmap = new Bitmap(Width, Height);
        DrawToBitmap(bitmap, new System.Drawing.Rectangle(0, 0, Width, Height));
        bitmap.Save(Path.Combine("docs/screenshots", name), ImageFormat.Png);
    }
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (!closing) { closing = true; timer.Stop(); timer.Dispose(); capture?.Dispose(); current?.Dispose(); engine?.Dispose(); preview.Image?.Dispose(); }
        base.OnFormClosed(e);
    }
}
