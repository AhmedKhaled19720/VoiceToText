# VoiceToText Studio 🎙🎬

**AI-powered Windows desktop app (WPF / .NET 10) for transcribing WhatsApp voice notes, live microphone recordings, and videos into Egyptian Arabic, Formal Arabic, or English — with speaker diarization, instant translation, and multi-format export.**

تطبيق ويندوز خفيف ومفتوح المصدر لتفريغ **فويسات الواتساب** و**التسجيل المباشر من المايك** و**ملفات الفيديو** بالعامية المصرية بدقة عالية مع تمييز المتحدثين والترجمة الفورية والتصدير لـ 6 صيغ مختلفة.

---

## ✨ Features / المميزات

- **Dual AI Engines (Free Tiers Supported):**
  - **Google Gemini (`gemini-2.5-flash`):** Best accuracy for Egyptian Arabic, supports speaker diarization (`الشخص الأول:` / `الشخص الثاني:`), and 3 modes (**Exact**, **Clean**, **Summary**).
  - **Groq Whisper (`whisper-large-v3`):** Ultra-fast verbatim transcription.
- **Live Mic Recording & Global Dictation Hotkey (`Ctrl + Alt + V`):**
  - Record directly from your microphone inside the app, or press **`Ctrl + Alt + V`** from any app to dictate, transcribe, and auto-paste at your cursor.
- **Instant AI Translation & Summarization:**
  - Summarize long voice notes or translate transcripts to **English** or **Modern Standard Arabic** with one click.
- **Full Audio & Video Format Support:**
  - **Audio:** `.ogg`, `.opus` (WhatsApp), `.m4a`, `.mp3`, `.wav`, `.aac`, `.amr`, `.flac`, `.wma`
  - **Video:** `.mp4`, `.mkv`, `.mov`, `.avi`, `.wmv`, `.flv`, `.webm`, `.m4v`, `.ts`, `.3gp` (auto audio extraction via `ffmpeg`)
- **Built-in Audio Player with Scrubber & Speed Control:**
  - Seek anywhere in the audio and switch playback speed (`1x` / `1.5x` / `2x`).
- **Multi-Format Export (Single & All History):**
  - Export transcripts or full history to **`.txt`**, **`.md`**, **`.html`**, **`.srt`** (subtitles), **`.csv`** (Excel UTF-8 BOM), and **`.json`**.
- **Bilingual UI (Arabic RTL / English LTR):**
  - Switch interface language live with one click (`EN` / `عربي`).
- **Secure Local Storage:**
  - API keys are encrypted locally on your machine using **Windows DPAPI** (`DataProtectionScope.CurrentUser`).

---

## 📦 Installation / التثبيت

### Option 1: Download Installer (Recommended)
1. Go to [**Releases**](https://github.com/AhmedKhaled19720/VoiceToText/releases/latest).
2. Download **`VoiceToText-Setup-v1.1.0-standalone.exe`** (works on any Windows 10/11 PC, no .NET runtime required) — or **`VoiceToText-Setup-v1.1.0-lite.exe`** if you already have .NET 10 Desktop Runtime installed.
3. Run the installer, open **Settings**, and paste your free **Gemini** or **Groq** API key.

### Option 2: Build from Source
Requirements: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and [`ffmpeg`](https://ffmpeg.org/) (`winget install Gyan.FFmpeg`).

```powershell
git clone https://github.com/AhmedKhaled19720/VoiceToText.git
cd VoiceToText
dotnet build -c Release
dotnet run
```

> **Note:** `ffmpeg` is required for `.ogg`/`.opus` playback and extracting audio from video files (`winget install Gyan.FFmpeg`).

---

## 📄 License

This project is licensed under the **MIT License** — see the [LICENSE](LICENSE) file for details.
