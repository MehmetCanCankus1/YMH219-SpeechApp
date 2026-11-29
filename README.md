# YMH219 - Speech App (Metin ↔ Konuşma)

**Öğrenci:** Mehmet Can Cankuş
**Öğrenci No:** 240541075
**Ders:** YMH219

## Amaç

Bu proje, C# ve Windows Forms ile **metni sesli okuyan (Text-to-Speech, TTS)** ve **mikrofondan gelen konuşmayı metne çeviren (Speech-to-Text, STT)** bir masaüstü uygulaması geliştirmeyi amaçlar. Projede `System.Speech` kütüphanesi, servis sınıfları ile arayüzün ayrılması, `IDisposable` ile kaynak yönetimi, olay (event) tabanlı programlama, thread-safe arayüz güncellemesi (`Invoke`) ve hata yönetimi konuları uygulanmıştır.

## Kullanılan Teknolojiler ve NuGet Paketleri

- **C#**
- **.NET 8** (`net8.0-windows`)
- **Windows Forms** (RichTextBox, ComboBox, TrackBar, TableLayoutPanel, StatusStrip, SaveFileDialog, MessageBox)
- **NuGet:** [`System.Speech`](https://www.nuget.org/packages/System.Speech) **8.0.0**
  - `System.Speech.Synthesis.SpeechSynthesizer` → metni sesli okuma
  - `System.Speech.Recognition.SpeechRecognitionEngine` + `DictationGrammar` → konuşma tanıma
- **StreamWriter** (metni dosyaya kaydetme)
- **Git & GitHub** (sürüm kontrolü)

## Proje Yapısı

| Dosya | Açıklama |
|---|---|
| `SpeechApp/Program.cs` | Uygulamanın giriş noktası |
| `SpeechApp/MainForm.cs` | Ana pencere: TTS bölümü (üstte), STT bölümü (altta), durum çubuğu |
| `SpeechApp/TextToSpeechService.cs` | `SpeechSynthesizer` sarmalayıcı (`IDisposable`): Oku, Duraklat/Devam, Durdur, ses listesi, hız, ses seviyesi |
| `SpeechApp/SpeechToTextService.cs` | `SpeechRecognitionEngine` sarmalayıcı (`IDisposable`): Başlat/Durdur, tanınan metni olayla iletme |

## Çalıştırma Adımları

> Bu uygulama yalnızca **Windows** üzerinde çalışır (`System.Speech` Windows'a özeldir).

1. [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) veya Visual Studio 2022 kurulu olmalıdır.
2. Repoyu klonlayın:
   ```bash
   git clone https://github.com/MehmetCanCankus1/YMH219-SpeechApp.git
   cd YMH219-SpeechApp
   ```
3. Çalıştırın (NuGet paketi otomatik indirilir):
   ```bash
   dotnet run --project SpeechApp
   ```
   Visual Studio ile: `SpeechApp.sln` dosyasını açıp **F5**'e basın.

### Konuşma (ses) ve dil paketi notları

- **Sesli okuma (TTS)** için Windows'ta en az bir masaüstü sesi yüklü olmalıdır (ör. *Microsoft Zira Desktop*, *Microsoft David Desktop*). Bunlar Windows ile birlikte gelir. Türkçe okuma için Türkçe bir ses yüklü olmalıdır; yoksa Türkçe metin İngilizce sesle okunur.
- **Konuşma tanıma (STT)** için bir **mikrofon** ve Windows'ta yüklü bir **konuşma tanıma dil paketi** gerekebilir:
  *Ayarlar → Zaman ve dil → Konuşma* (veya *Dil ve bölge → dil → Dil seçenekleri → Konuşma tanıma*) bölümünden yüklenebilir.
- `System.Speech`'in masaüstü tanıma motoru Türkçe'yi genellikle **desteklemez**. Uygulama sırasıyla bilgisayarın dilindeki, sonra **İngilizce (en-US)** tanıma motorunu, o da yoksa yüklü ilk motoru seçer; kullanılan dil durum yazısında gösterilir (ör. `Dinleniyor... (dil: en-US)`).
- Mikrofon izni: *Ayarlar → Gizlilik ve güvenlik → Mikrofon* bölümünde **masaüstü uygulamalarının mikrofona erişmesine** izin verilmelidir.

## Özellikler

**Metni Sesli Okuma (TTS)**
- RichTextBox'a yazılan metni sesli okuma
- **Oku / Duraklat (Devam) / Durdur / Temizle** butonları
- Yüklü sesler arasından **ses seçimi** (ComboBox, dil bilgisiyle)
- **Hız** (-10 … +10) ve **ses seviyesi** (%0 … %100) ayarı (TrackBar)
- Okuma bitince durumun güncellenmesi (`SpeakCompleted` olayı)

**Konuşmayı Metne Çevirme (STT)**
- **Dinlemeyi Başlat / Durdur / Temizle** butonları
- `DictationGrammar` ile serbest konuşma (dikte) tanıma
- Tanınan her cümlenin **zaman damgası** ve güven oranıyla eklenmesi: `[14:05:32] hello world (güven: %87)`

**Genel**
- Renkli durum çubuğu (StatusStrip): **Okunuyor / Duraklatıldı / Dinleniyor / Hazır**
- Okunacak metni ve tanınan metni **`.txt` dosyasına kaydetme** (SaveFileDialog + StreamWriter)
- **Hata yönetimi:** mikrofon yoksa, mikrofon izni verilmemişse, tanıma motoru / dil paketi bulunamazsa veya ses motoru başlatılamazsa uygulama **çökmez**; anlaşılır bir mesaj gösterilir. Tanıma motoru yoksa bile sesli okuma bölümü çalışmaya devam eder.
- Konuşma olayları arka plan thread'lerinden gelir; arayüz güncellemeleri `InvokeRequired` / `BeginInvoke` ile **thread-safe** yapılır.
- Servisler `IDisposable`'dır; pencere kapanırken ses ve tanıma motorları serbest bırakılır.

## Ekran Görüntüsü

Mac kullandığım için çalıştırıp ekran görüntüsü alamadım.

## Bilinen Sınırlamalar

- Mac kullandığım için çalıştırıp ekran görüntüsü alamadım. Proje Mac üzerinde `EnableWindowsTargeting` ayarı ile yalnızca **derlenmiştir** (`dotnet build`); sesli okuma ve konuşma tanıma Windows üzerinde çalıştırılarak **test edilmemiştir**.
- **`System.Speech` yalnızca Windows'ta çalışır**; macOS ve Linux'ta `PlatformNotSupportedException` verir. Bu nedenle uygulama başka platformlarda çalıştırılamaz.
- Masaüstü konuşma tanıma motoru Türkçe'yi genellikle desteklemez; tanıma çoğunlukla İngilizce yapılır. Dikte (serbest konuşma) doğruluğu modern bulut tabanlı servislere göre düşüktür.
- Türkçe sesli okuma, bilgisayarda Türkçe bir masaüstü sesi yüklü olmasına bağlıdır.
- Tanıma, Windows'un varsayılan mikrofonunu kullanır; uygulama içinden mikrofon seçilemez.
