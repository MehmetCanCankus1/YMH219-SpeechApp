namespace SpeechApp;

/// <summary>
/// Ana pencere: üstte metni sesli okuma (TTS), altta konuşmayı metne çevirme (STT) bölümü.
/// </summary>
public class MainForm : Form
{
    private readonly TextToSpeechService? tts; // Ses motoru başlatılamazsa null kalır

    // TTS arayüz elemanları
    private readonly RichTextBox ttsTextBox;
    private readonly ComboBox voiceComboBox;
    private readonly TrackBar rateTrackBar;
    private readonly TrackBar volumeTrackBar;
    private readonly Label rateValueLabel;
    private readonly Label volumeValueLabel;
    private readonly Button speakButton;
    private readonly Button pauseButton;
    private readonly Button stopButton;
    private readonly Button clearButton;
    private readonly Label ttsStatusLabel;

    // STT: ilk "Dinlemeyi Başlat"ta oluşturulur (motor yoksa uygulama yine de açılsın)
    private SpeechToTextService? stt;

    // STT arayüz elemanları
    private readonly TextBox sttTextBox;
    private readonly Button listenStartButton;
    private readonly Button listenStopButton;
    private readonly Button sttClearButton;
    private readonly Label sttStatusLabel;

    // Alttaki genel durum çubuğu
    private readonly ToolStripStatusLabel activityLabel; // Okunuyor / Dinleniyor / Hazır
    private readonly ToolStripStatusLabel messageLabel;  // Son bilgi mesajı

    // ComboBox'ta görünen ses öğesi: ekranda "Ad (dil)", seçince Ad kullanılır
    private sealed record VoiceItem(string Name, string Culture)
    {
        public override string ToString() => $"{Name} ({Culture})";
    }

    public MainForm()
    {
        // Pencere ayarları
        Text = "Speech App - YMH219";
        ClientSize = new Size(900, 720);
        MinimumSize = new Size(820, 600);
        StartPosition = FormStartPosition.CenterScreen;

        // ---------- TTS bölümü ----------
        var ttsGroup = new GroupBox { Text = "Metni Sesli Oku (Text-to-Speech)", Dock = DockStyle.Fill, Padding = new Padding(10) };

        // Ayarlar satırı: ses, hız, ses seviyesi
        var settingsRow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, WrapContents = false };
        voiceComboBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260, Margin = new Padding(3, 12, 16, 3) };
        rateTrackBar = new TrackBar { Minimum = -10, Maximum = 10, Value = 0, TickFrequency = 2, Width = 140 };
        rateValueLabel = new Label { AutoSize = true, Margin = new Padding(0, 14, 16, 3) };
        volumeTrackBar = new TrackBar { Minimum = 0, Maximum = 100, Value = 100, TickFrequency = 10, Width = 120 };
        volumeValueLabel = new Label { AutoSize = true, Margin = new Padding(0, 14, 3, 3) };
        settingsRow.Controls.AddRange(new Control[]
        {
            MakeLabel("Ses:"), voiceComboBox,
            MakeLabel("Hız:"), rateTrackBar, rateValueLabel,
            MakeLabel("Seviye:"), volumeTrackBar, volumeValueLabel
        });

        // Buton satırı: Oku, Duraklat/Devam, Durdur, Temizle + durum
        var buttonRow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, WrapContents = false };
        speakButton = MakeButton("Oku");
        pauseButton = MakeButton("Duraklat");
        stopButton = MakeButton("Durdur");
        clearButton = MakeButton("Temizle");
        var ttsSaveButton = MakeButton("Kaydet");
        ttsStatusLabel = new Label { AutoSize = true, Margin = new Padding(16, 9, 3, 3), Font = new Font(Font, FontStyle.Bold) };
        buttonRow.Controls.AddRange(new Control[] { speakButton, pauseButton, stopButton, clearButton, ttsSaveButton, ttsStatusLabel });

        // Okunacak metin
        ttsTextBox = new RichTextBox
        {
            Dock = DockStyle.Fill,
            Font = new Font(Font.FontFamily, 12),
            Text = "Merhaba! Bu metin bilgisayar tarafından sesli okunacak."
        };

        // GroupBox içinde önce Fill, sonra Top'lar (alttan üste) eklenir
        ttsGroup.Controls.Add(ttsTextBox);
        ttsGroup.Controls.Add(buttonRow);
        ttsGroup.Controls.Add(settingsRow);

        // ---------- STT bölümü ----------
        var sttGroup = new GroupBox { Text = "Konuşmayı Metne Çevir (Speech-to-Text)", Dock = DockStyle.Fill, Padding = new Padding(10) };

        var sttButtonRow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, WrapContents = false };
        listenStartButton = new Button { Text = "Dinlemeyi Başlat", Size = new Size(130, 30) };
        listenStopButton = new Button { Text = "Durdur", Size = new Size(90, 30) };
        sttClearButton = new Button { Text = "Temizle", Size = new Size(90, 30) };
        var sttSaveButton = new Button { Text = "Kaydet", Size = new Size(90, 30) };
        sttStatusLabel = new Label { AutoSize = true, Margin = new Padding(16, 9, 3, 3), Font = new Font(Font, FontStyle.Bold) };
        sttButtonRow.Controls.AddRange(new Control[] { listenStartButton, listenStopButton, sttClearButton, sttSaveButton, sttStatusLabel });

        // Tanınan metinler (yalnızca okunur, zaman damgalı satırlar)
        sttTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font(Font.FontFamily, 11),
            BackColor = SystemColors.Window
        };

        sttGroup.Controls.Add(sttTextBox);
        sttGroup.Controls.Add(sttButtonRow);

        // İki bölümü alt alta yerleştir: TTS %55, STT %45
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        layout.Controls.Add(ttsGroup, 0, 0);
        layout.Controls.Add(sttGroup, 0, 1);

        // Genel durum çubuğu: solda renkli etkinlik, sağda son mesaj
        var statusStrip = new StatusStrip();
        activityLabel = new ToolStripStatusLabel
        {
            AutoSize = false,
            Width = 160,
            ForeColor = Color.White,
            Font = new Font(Font, FontStyle.Bold)
        };
        messageLabel = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        statusStrip.Items.Add(activityLabel);
        statusStrip.Items.Add(messageLabel);

        Controls.Add(layout);
        Controls.Add(statusStrip); // Bottom: Fill'den sonra eklenir

        ttsSaveButton.Click += (_, _) => SaveTextToFile(ttsTextBox.Text, "OkunacakMetin");
        sttSaveButton.Click += (_, _) => SaveTextToFile(sttTextBox.Text, "TaninanMetin");

        listenStartButton.Click += (_, _) => StartListening();
        listenStopButton.Click += (_, _) => stt?.Stop();
        sttClearButton.Click += (_, _) => sttTextBox.Clear();

        // Olaylar
        speakButton.Click += (_, _) => Speak();
        pauseButton.Click += (_, _) => TogglePause();
        stopButton.Click += (_, _) => StopSpeaking();
        clearButton.Click += (_, _) => ttsTextBox.Clear();
        rateTrackBar.ValueChanged += (_, _) => ApplyRate();
        volumeTrackBar.ValueChanged += (_, _) => ApplyVolume();
        voiceComboBox.SelectedIndexChanged += (_, _) => ApplyVoice();

        // Ses motorunu başlat; başarısız olursa TTS bölümünü kapat ama uygulama açık kalsın
        try
        {
            tts = new TextToSpeechService();
            tts.SpeakCompleted += cancelled => RunOnUi(() => OnSpeakCompleted(cancelled));
            LoadVoices();
        }
        catch (Exception ex) when (ex is InvalidOperationException or PlatformNotSupportedException
                                       or System.Runtime.InteropServices.COMException)
        {
            tts = null;
            ttsGroup.Enabled = false;
            MessageBox.Show(this,
                $"Ses motoru başlatılamadı, sesli okuma kullanılamayacak.\n\n{ex.Message}",
                "Text-to-Speech", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        ApplyRate();
        ApplyVolume();
        UpdateTtsState("Hazır");
        UpdateSttState("Hazır");
        messageLabel.Text = "Metni okutmak için Oku'ya, konuşmayı yazıya çevirmek için Dinlemeyi Başlat'a basın.";
    }

    // ---------- Yardımcılar ----------

    private static Label MakeLabel(string text) =>
        new() { Text = text, AutoSize = true, Margin = new Padding(3, 14, 0, 3) };

    private static Button MakeButton(string text) =>
        new() { Text = text, Size = new Size(90, 30) };

    /// <summary>
    /// Verilen işi arayüz (UI) thread'inde çalıştırır. Konuşma olayları başka
    /// bir thread'den gelebilir; kontroller yalnızca UI thread'inden güncellenmelidir.
    /// </summary>
    private void RunOnUi(Action action)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return; // Pencere kapandıysa yapacak bir şey yok
        }

        try
        {
            if (InvokeRequired)
            {
                BeginInvoke(action);
            }
            else
            {
                action();
            }
        }
        catch (Exception ex) when (ex is ObjectDisposedException or InvalidOperationException)
        {
            // Pencere tam bu sırada kapanıyorsa yok say
        }
    }

    // ---------- TTS işlemleri ----------

    // Yüklü sesleri ComboBox'a doldur ve şu anki sesi seçili göster
    private void LoadVoices()
    {
        if (tts == null)
        {
            return;
        }

        voiceComboBox.Items.Clear();
        foreach (var (name, culture) in tts.GetInstalledVoices())
        {
            voiceComboBox.Items.Add(new VoiceItem(name, culture));
        }

        var current = voiceComboBox.Items.Cast<VoiceItem>().FirstOrDefault(v => v.Name == tts.CurrentVoice);
        if (current != null)
        {
            voiceComboBox.SelectedItem = current;
        }
        else if (voiceComboBox.Items.Count > 0)
        {
            voiceComboBox.SelectedIndex = 0;
        }
    }

    private void ApplyVoice()
    {
        if (tts != null && voiceComboBox.SelectedItem is VoiceItem voice)
        {
            try
            {
                tts.SelectVoice(voice.Name);
            }
            catch (ArgumentException)
            {
                // Ses kaldırılmış ya da devre dışıysa önceki ses kullanılmaya devam eder
                UpdateTtsState($"'{voice.Name}' sesi seçilemedi");
            }
        }
    }

    private void ApplyRate()
    {
        rateValueLabel.Text = rateTrackBar.Value.ToString("+0;-0;0");
        if (tts != null)
        {
            tts.Rate = rateTrackBar.Value;
        }
    }

    private void ApplyVolume()
    {
        volumeValueLabel.Text = $"%{volumeTrackBar.Value}";
        if (tts != null)
        {
            tts.Volume = volumeTrackBar.Value;
        }
    }

    // Oku butonu
    private void Speak()
    {
        if (tts == null)
        {
            return;
        }

        string text = ttsTextBox.Text.Trim();
        if (text.Length == 0)
        {
            UpdateTtsState("Okunacak metin yok");
            return;
        }

        tts.Speak(text);
        UpdateTtsState("Okunuyor...");
    }

    // Duraklat / Devam butonu
    private void TogglePause()
    {
        if (tts == null)
        {
            return;
        }

        tts.TogglePause();
        UpdateTtsState(tts.IsPaused ? "Duraklatıldı" : "Okunuyor...");
    }

    // Durdur butonu
    private void StopSpeaking()
    {
        tts?.Stop();
        // Asıl durum güncellemesi SpeakCompleted olayında yapılır
    }

    // Okuma bittiğinde ya da durdurulduğunda (SpeakCompleted olayı)
    private void OnSpeakCompleted(bool cancelled)
    {
        UpdateTtsState(cancelled ? "Durduruldu" : "Okuma tamamlandı");
    }

    // Durum yazısını ve butonların etkinliğini güncelle
    private void UpdateTtsState(string status)
    {
        ttsStatusLabel.Text = status;

        bool active = tts != null && tts.IsBusy;
        pauseButton.Enabled = active;
        stopButton.Enabled = active;
        pauseButton.Text = tts != null && tts.IsPaused ? "Devam" : "Duraklat";

        UpdateActivity();
        messageLabel.Text = $"Sesli okuma: {status}";
    }

    // ---------- STT işlemleri ----------

    // Dinlemeyi Başlat butonu: motoru (gerekirse) hazırla, sonra mikrofonu aç
    private void StartListening()
    {
        // 1) Tanıma motoru: ilk seferde oluşturulur
        if (stt == null)
        {
            try
            {
                stt = new SpeechToTextService();
                stt.TextRecognized += (text, confidence) => RunOnUi(() => AppendRecognized(text, confidence));
                stt.ListeningStopped += error => RunOnUi(() => OnListeningStopped(error));
            }
            catch (Exception ex) when (ex is InvalidOperationException or PlatformNotSupportedException
                                           or System.Runtime.InteropServices.COMException)
            {
                UpdateSttState("Tanıma motoru bulunamadı");
                ShowSttError("Konuşma tanıma motoru başlatılamadı.", ex);
                return;
            }
        }

        // 2) Mikrofon: yoksa ya da izin verilmemişse SetInputToDefaultAudioDevice hata verir
        try
        {
            stt.Start();
            UpdateSttState($"Dinleniyor... (dil: {stt.RecognizerCulture})");
        }
        catch (Exception ex) when (ex is InvalidOperationException or UnauthorizedAccessException
                                       or System.Runtime.InteropServices.COMException)
        {
            UpdateSttState("Mikrofon kullanılamıyor");
            ShowSttError(
                "Mikrofon bulunamadı ya da kullanılamıyor.\n" +
                "Bir mikrofonun bağlı olduğunu ve Windows Ayarlar > Gizlilik > Mikrofon " +
                "bölümünde masaüstü uygulamalarına izin verildiğini kontrol edin.", ex);
        }
    }

    // Tanınan metni saatle birlikte yeni satır olarak ekle
    private void AppendRecognized(string text, float confidence)
    {
        sttTextBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}  (güven: %{confidence * 100:0}){Environment.NewLine}");
    }

    // Dinleme bittiğinde (Durdur'a basıldı ya da hata oluştu)
    private void OnListeningStopped(Exception? error)
    {
        if (error != null)
        {
            UpdateSttState("Dinleme bir hata ile durdu");
            ShowSttError("Dinleme sırasında bir hata oluştu.", error);
        }
        else
        {
            UpdateSttState("Dinleme durduruldu");
        }
    }

    // STT hata mesajı: anlaşılır açıklama + teknik ayrıntı
    private void ShowSttError(string message, Exception ex)
    {
        MessageBox.Show(this, $"{message}\n\nAyrıntı: {ex.Message}", "Speech-to-Text",
            MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    // STT durum yazısını ve butonları güncelle
    private void UpdateSttState(string status)
    {
        sttStatusLabel.Text = status;
        bool listening = stt != null && stt.IsListening;
        listenStartButton.Enabled = !listening;
        listenStopButton.Enabled = listening;

        UpdateActivity();
        messageLabel.Text = $"Konuşma tanıma: {status}";
    }

    // ---------- Genel durum ve dosyaya kaydetme ----------

    // Hangi işlemin aktif olduğunu renkli olarak göster
    private void UpdateActivity()
    {
        bool speaking = tts != null && tts.IsBusy;
        bool paused = tts != null && tts.IsPaused;
        bool listening = stt != null && stt.IsListening;

        (string text, Color color) = (speaking, listening) switch
        {
            (true, true) => ("● Okunuyor + Dinleniyor", Color.DarkOrange),
            (true, false) => (paused ? "● Duraklatıldı" : "● Okunuyor", paused ? Color.Goldenrod : Color.RoyalBlue),
            (false, true) => ("● Dinleniyor", Color.Firebrick),
            _ => ("● Hazır", Color.ForestGreen)
        };
        activityLabel.Text = text;
        activityLabel.BackColor = color;
    }

    // Metni kullanıcının seçtiği .txt dosyasına kaydet
    private void SaveTextToFile(string text, string defaultName)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            MessageBox.Show(this, "Kaydedilecek metin yok.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Metni Kaydet",
            Filter = "Metin dosyası (*.txt)|*.txt",
            DefaultExt = "txt",
            FileName = $"{defaultName}_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return; // Kullanıcı iptal etti
        }

        try
        {
            // UTF-8 (BOM'lu): Not Defteri Türkçe karakterleri doğru göstersin
            using var writer = new StreamWriter(dialog.FileName, append: false, new System.Text.UTF8Encoding(true));
            writer.Write(text);
            messageLabel.Text = $"Kaydedildi: {dialog.FileName}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            MessageBox.Show(this, $"Dosya kaydedilemedi:\n{ex.Message}", "Kaydedilemedi",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // Pencere kapanırken ses ve tanıma motorlarını serbest bırak
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        stt?.Dispose();
        tts?.Dispose();
        base.OnFormClosed(e);
    }
}
