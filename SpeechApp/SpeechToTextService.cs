using System.Globalization;
using System.Speech.Recognition;

namespace SpeechApp;

/// <summary>
/// Mikrofondan gelen konuşmayı metne çeviren (Speech-to-Text) servis.
/// System.Speech'teki SpeechRecognitionEngine + DictationGrammar kullanır.
/// DİKKAT: Olaylar arka plan thread'inden gelir; form Invoke kullanmalıdır.
/// </summary>
public sealed class SpeechToTextService : IDisposable
{
    private readonly SpeechRecognitionEngine engine;
    private bool disposed;

    public bool IsListening { get; private set; }

    // Tanıma motorunun dili (örn. "en-US")
    public string RecognizerCulture { get; }

    // Forma bildirim olayları
    public event Action<string, float>? TextRecognized;   // Tanınan metin ve güven oranı (0-1)
    public event Action<Exception?>? ListeningStopped;    // Dinleme bitti; hata varsa Exception

    /// <summary>
    /// Tanıma motorunu hazırlar. Yüklü motor yoksa ya da dikte desteklenmiyorsa
    /// InvalidOperationException fırlatır.
    /// </summary>
    public SpeechToTextService()
    {
        var recognizer = ChooseRecognizer()
            ?? throw new InvalidOperationException(
                "Bu bilgisayarda yüklü bir konuşma tanıma motoru bulunamadı. " +
                "Windows Ayarlar > Zaman ve dil > Konuşma bölümünden bir konuşma dil paketi yükleyin.");

        RecognizerCulture = recognizer.Culture.Name;
        engine = new SpeechRecognitionEngine(recognizer);

        try
        {
            // Serbest konuşma (dikte) dil bilgisi: belirli komutlar yerine her cümleyi tanır
            engine.LoadGrammar(new DictationGrammar());
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or ArgumentException)
        {
            engine.Dispose();
            throw new InvalidOperationException($"'{RecognizerCulture}' tanıma motoru dikte (serbest konuşma) desteklemiyor.", ex);
        }

        engine.SpeechRecognized += (_, e) => TextRecognized?.Invoke(e.Result.Text, e.Result.Confidence);
        engine.RecognizeCompleted += (_, e) =>
        {
            IsListening = false;
            ListeningStopped?.Invoke(e.Error);
        };
    }

    // Uygun motoru seç: önce bilgisayarın dili, sonra İngilizce (ABD), yoksa ilk bulunan
    private static RecognizerInfo? ChooseRecognizer()
    {
        var installed = SpeechRecognitionEngine.InstalledRecognizers();
        return installed.FirstOrDefault(r => r.Culture.Equals(CultureInfo.CurrentUICulture))
            ?? installed.FirstOrDefault(r => r.Culture.Name == "en-US")
            ?? installed.FirstOrDefault();
    }

    /// <summary>
    /// Mikrofonu dinlemeye başla. Mikrofon yoksa InvalidOperationException fırlatır.
    /// </summary>
    public void Start()
    {
        if (IsListening)
        {
            return;
        }

        engine.SetInputToDefaultAudioDevice(); // Varsayılan mikrofon
        engine.RecognizeAsync(RecognizeMode.Multiple); // Durdurulana kadar sürekli dinle
        IsListening = true;
    }

    // Dinlemeyi hemen durdur (ListeningStopped olayı tetiklenir)
    public void Stop()
    {
        if (IsListening)
        {
            engine.RecognizeAsyncCancel();
        }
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
        engine.Dispose();
    }
}
