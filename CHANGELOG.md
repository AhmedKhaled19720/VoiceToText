# Changelog

All notable changes to **VoiceToText** are documented in this file following [Semantic Versioning](https://semver.org/).

## [v1.1.0] - 2026-12-30
### Added
- **Swiss Audio Studio UI:** Frameless dark window (`WindowChrome`), Recording Red + Waveform Blue identity, and crisp vector icons.
- **Bilingual Interface (Arabic RTL / English LTR):** Instant `EN` / `عربي` toggle in the header and Settings.
- **Live Microphone Recording:** Record directly from your mic inside the app with a live timer.
- **Global Dictation Hotkey (`Ctrl + Alt + V`):** Dictate from any Windows app and auto-paste the transcribed text.
- **Instant AI Translation:** Translate transcripts or summaries to **English** or **Formal Arabic**.
- **Audio Scrubber & Speed Control:** Seek slider, time display, and `1x` / `1.5x` / `2x` playback speed.
- **History Search:** Real-time search box in the History drawer.
- **Multi-Format Export:** Export single transcripts or full history to `.txt`, `.md`, `.html`, `.srt`, `.csv` (UTF-8 BOM for Excel), and `.json`.
- **QA & Reliability Hardening:** Clipboard/export error guards, `CancellationTokenSource` lifecycle safety, `ffmpeg` temp-file cleanup on failure, and CSV formula-injection protection.

## [v1.0.0] - 2026-11-30
### Initial Release
- Transcribe WhatsApp voice notes and video files via Google Gemini (`gemini-2.5-flash`) and Groq Whisper (`whisper-large-v3`).
- Speaker diarization (`الشخص الأول:` / `الشخص الثاني:`...), Exact/Clean/Summary modes, DPAPI key encryption, local history, and Inno Setup installer.
