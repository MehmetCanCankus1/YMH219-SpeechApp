using System.Speech.Synthesis;

namespace SpeechApp;

/// <summary>
/// Metni sese çeviren (Text-to-Speech) servis.
/// System.Speech'teki SpeechSynthesizer sınıfını sarmalar.
/// </summary>
public sealed class TextToSpeechService : IDisposable
{
    private readonly SpeechSynthesizer synthesizer;
    private Prompt? currentPrompt; // Şu an okunan metin (yoksa null)
    private bool disposed;

    // Okuma bittiğinde (ya da durdurulduğunda) tetiklenir; true = durduruldu
    public event Action<bool>? SpeakCompleted;

    public TextToSpeechService()
    {
        synthesizer = new SpeechSynthesizer();
        synthesizer.SetOutputToDefaultAudioDevice(); // Varsayılan hoparlör
        synthesizer.SpeakCompleted += OnSynthesizerSpeakCompleted;
    }

    // Okuma sürüyor mu (duraklatılmış olsa bile)? Motorun durumu gecikmeli
    // güncellenebildiği için kendi takip ettiğimiz prompt'a bakılır.
    public bool IsBusy => currentPrompt != null;

    // Okuma duraklatıldı mı?
    public bool IsPaused => synthesizer.State == SynthesizerState.Paused;

    // Yalnızca güncel okumanın bitişini bildir; iptal edilen eski okumalar yok sayılır
    private void OnSynthesizerSpeakCompleted(object? sender, SpeakCompletedEventArgs e)
    {
        if (e.Prompt != currentPrompt)
        {
            return;
        }
        currentPrompt = null;
        SpeakCompleted?.Invoke(e.Cancelled);
    }

    // Okuma hızı: -10 (en yavaş) ile 10 (en hızlı) arası
    public int Rate
    {
        get => synthesizer.Rate;
        set => synthesizer.Rate = Math.Clamp(value, -10, 10);
    }

    // Ses seviyesi: 0 ile 100 arası
    public int Volume
    {
        get => synthesizer.Volume;
        set => synthesizer.Volume = Math.Clamp(value, 0, 100);
    }

    // Seçili sesin adı
    public string CurrentVoice => synthesizer.Voice.Name;

    // Bilgisayarda yüklü ve etkin sesler: adı ve dili (örn. "Microsoft Zira Desktop", "en-US")
    public List<(string Name, string Culture)> GetInstalledVoices()
    {
        return synthesizer.GetInstalledVoices()
            .Where(v => v.Enabled)
            .Select(v => (v.VoiceInfo.Name, v.VoiceInfo.Culture.Name))
            .ToList();
    }

    // Kullanılacak sesi adıyla seç
    public void SelectVoice(string voiceName)
    {
        synthesizer.SelectVoice(voiceName);
    }

    // Metni arka planda okumaya başla (önceki okuma varsa durdurulur)
    public void Speak(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        Stop();
        currentPrompt = synthesizer.SpeakAsync(text);
    }

    // Okumayı duraklat
    public void Pause()
    {
        if (IsBusy && !IsPaused)
        {
            synthesizer.Pause();
        }
    }

    // Duraklatılan okumaya devam et
    public void Resume()
    {
        if (IsPaused)
        {
            synthesizer.Resume();
        }
    }

    // Duraklat / Devam arasında geçiş yap
    public void TogglePause()
    {
        if (IsPaused)
        {
            Resume();
        }
        else
        {
            Pause();
        }
    }

    // Okumayı tamamen durdur
    public void Stop()
    {
        // Duraklatılmış haldeyken iptal edilirse motor takılabilir; önce devam ettir
        if (IsPaused)
        {
            synthesizer.Resume();
        }
        synthesizer.SpeakAsyncCancelAll();
    }

    // Kaynakları serbest bırak
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;

        Stop();
        synthesizer.Dispose();
    }
}
