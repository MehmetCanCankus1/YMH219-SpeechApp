namespace SpeechApp;

/// <summary>
/// Ana pencere: metni sesli okuma (TTS) bölümü.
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

    // ComboBox'ta görünen ses öğesi: ekranda "Ad (dil)", seçince Ad kullanılır
    private sealed record VoiceItem(string Name, string Culture)
    {
        public override string ToString() => $"{Name} ({Culture})";
    }

    public MainForm()
    {
        // Pencere ayarları
        Text = "Speech App - YMH219";
        ClientSize = new Size(900, 600);
        MinimumSize = new Size(760, 480);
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
        ttsStatusLabel = new Label { AutoSize = true, Margin = new Padding(16, 9, 3, 3), Font = new Font(Font, FontStyle.Bold) };
        buttonRow.Controls.AddRange(new Control[] { speakButton, pauseButton, stopButton, clearButton, ttsStatusLabel });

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
        Controls.Add(ttsGroup);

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
    }

    // Pencere kapanırken ses motorunu serbest bırak
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        tts?.Dispose();
        base.OnFormClosed(e);
    }
}
