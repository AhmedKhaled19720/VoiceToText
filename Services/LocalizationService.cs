using VoiceToText.Models;

namespace VoiceToText.Services;

public static class LocalizationService
{
    private static readonly Dictionary<string, (string Ar, string En)> Strings = new()
    {
        ["WindowTitle"] = ("VoiceToText — تفريغ فويس الواتساب والفيديو بالذكاء الاصطناعي", "VoiceToText — AI Voice & Video Transcription"),
        ["HeaderTitle"] = ("VoiceToText", "VoiceToText"),
        ["HeaderBadge"] = ("AI", "AI"),
        ["HeaderSubtitle"] = ("اسحب أي فويس واتساب أو فيديو لاستخراج الكلام بالعامية المصرية بدقة عالية", "Drop any WhatsApp voice note or video for accurate AI transcription"),
        ["LangToggle"] = ("EN", "عربي"),
        ["LangToggleTooltip"] = ("Switch to English", "التبديل إلى العربية"),
        ["HistoryBtn"] = ("السجل ({0})", "History ({0})"),
        ["SettingsBtn"] = ("الإعدادات", "Settings"),

        ["EngineLabel"] = ("المحرك", "Engine"),
        ["ProviderGemini"] = ("Gemini • الأدق للعامية", "Gemini • Most Accurate"),
        ["ProviderGroq"] = ("Groq Whisper • فائق السرعة", "Groq Whisper • Ultra Fast"),
        ["ModeLabel"] = ("الأسلوب", "Style"),
        ["ModeExact"] = ("حرفي", "Exact"),
        ["ModeClean"] = ("منسّق", "Clean"),
        ["ModeSummary"] = ("ملخص", "Summary"),
        ["SeparateSpeakers"] = ("تمييز المتحدثين (الشخص الأول / الشخص الثاني...)", "Identify Speakers (Speaker 1 / Speaker 2...)"),
        ["SpeakerHintGroq"] = ("⚠ تمييز المتحدثين يعمل مع Gemini فقط", "⚠ Speaker separation works with Gemini only"),

        ["MicRecordBtn"] = ("تسجيل مايك", "Record Mic"),
        ["MicStopBtn"] = ("إيقاف التسجيل", "Stop Recording"),
        ["MicRecordingStatus"] = ("● جاري التسجيل من المايك... ({0})", "● Recording from microphone... ({0})"),
        ["HotkeyHint"] = ("اختصار سريع من أي برنامج: Ctrl + Alt + V", "Global Dictation Hotkey: Ctrl + Alt + V"),
        ["HotkeyDone"] = ("✓ تم تفريغ الصوت ولصقه في الحافظة!", "✓ Dictation transcribed & pasted!"),
        ["TranslateBtn"] = ("ترجمة", "Translate"),
        ["TranslateToEn"] = ("ترجمة إلى الإنجليزية (English)", "Translate to English"),
        ["TranslateToAr"] = ("تحويل إلى العربية الفصحى", "Convert to Formal Arabic"),
        ["Translating"] = ("جاري الترجمة عبر {0}...", "Translating via {0}..."),
        ["TranslatedCopied"] = ("✓ تمت الترجمة ونسخها للحافظة!", "✓ Translated & copied to clipboard!"),
        ["TranslatedDone"] = ("✓ تمت الترجمة بنجاح!", "✓ Translation complete!"),
        ["HistorySearchPlaceholder"] = ("ابحث في السجل...", "Search history..."),
        ["DropTitle"] = ("اسحب فويس واتساب أو ملف فيديو هنا، أو اضغط للاختيار", "Drop a voice note or video here, or click to browse"),
        ["DropSubtitle"] = ("الصوت: .ogg • .opus • .m4a • .mp3 • .wav   |   الفيديو: .mp4 • .mkv • .mov   •   أو لصق بـ Ctrl+V", "Audio: .ogg • .opus • .m4a • .mp3 • .wav   |   Video: .mp4 • .mkv • .mov   •   or Paste Ctrl+V"),

        ["PlayBtn"] = ("تشغيل", "Play"),
        ["StopBtn"] = ("إيقاف", "Stop"),
        ["OtherFileBtn"] = ("ملف آخر", "Change"),
        ["TranscribeBtn"] = ("تحويل لنص", "Transcribe"),
        ["CancelBtn"] = ("إلغاء", "Cancel"),

        ["OutputTitle"] = ("النص المستخرج", "Transcript"),
        ["SummarizeBtn"] = ("تلخيص", "Summarize"),
        ["CopyBtn"] = ("نسخ", "Copy"),
        ["CopiedBtn"] = ("تم النسخ", "Copied"),
        ["SaveTxtBtn"] = ("تصدير", "Export"),
        ["ClearBtn"] = ("مسح", "Clear"),
        ["TabOriginal"] = ("النص الأصلي", "Original"),
        ["TabSummary"] = ("الملخص", "Summary"),
        ["Placeholder"] = ("النص المستخرج من الفويس أو الفيديو هيظهر هنا...", "Your transcribed text will appear here..."),

        ["HistoryTitle"] = ("سجل التفريغات", "History"),
        ["ExportHistoryBtn"] = ("تصدير الكل", "Export All"),
        ["ClearHistoryBtn"] = ("مسح الكل", "Clear All"),
        ["ExportHistoryTitle"] = ("تصدير كل سجل التفريغات", "Export All Transcription History"),
        ["ExportHistoryFilter"] = ("CSV لـ Excel (*.csv)|*.csv|JSON (*.json)|*.json|Markdown (*.md)|*.md|صفحة ويب HTML (*.html)|*.html|ملف نصي (*.txt)|*.txt", "Excel CSV (*.csv)|*.csv|JSON (*.json)|*.json|Markdown (*.md)|*.md|Web Page HTML (*.html)|*.html|Text (*.txt)|*.txt"),
        ["HistoryEmpty"] = ("لا يوجد تفريغات محفوظة بعد", "No saved transcriptions yet"),

        ["StatusReady"] = ("جاهز — اسحب فويس واتساب أو فيديو للبدء", "Ready — Drop a voice note or video to start"),
        ["ApiMissing"] = ("⚠ أدخل مفتاح {0} API من الإعدادات", "⚠ Add your {0} API key in Settings"),
        ["ApiConnected"] = ("✓ متصل ({0})", "✓ Connected ({0})"),
        ["SwitchedToGeminiSpeakers"] = ("تم التحويل إلى Gemini لتفعيل ميزة تمييز المتحدثين.", "Switched to Gemini to enable speaker identification."),
        ["SettingsSaved"] = ("تم حفظ الإعدادات بنجاح.", "Settings saved successfully."),
        ["LoadedFromHistory"] = ("تم تحميل من السجل: {0} ({1})", "Loaded from history: {0} ({1})"),
        ["UnsupportedFile"] = ("الملف غير مدعوم. يدعم الصوت (.ogg, .opus, .m4a, .mp3, .wav) والفيديو (.mp4, .mkv, .mov).", "Unsupported file. Supports audio (.ogg, .opus, .m4a, .mp3, .wav) and video (.mp4, .mkv, .mov)."),
        ["ExtraFilesCount"] = ("{0} (+{1} ملفات أخرى)", "{0} (+{1} more)"),
        ["FileTypeVideo"] = ("فيديو (استخراج صوت تلقائي)", "Video (auto audio extraction)"),
        ["FileTypeAudio"] = ("ملف صوتي", "Audio file"),
        ["FileSize"] = ("الحجم: {0}", "Size: {0}"),
        ["FileDuration"] = ("المدة: {0}", "Duration: {0}"),
        ["FileCount"] = ("الملفات: {0}", "Files: {0}"),
        ["VideoLoaded"] = ("تم تحميل الفيديو بنجاح.", "Video loaded successfully."),
        ["AudioLoaded"] = ("تم تحميل الفويس بنجاح.", "Audio loaded successfully."),
        ["PlayError"] = ("تعذر تشغيل الصوت: {0}", "Unable to play audio: {0}"),
        ["ApiPromptMsg"] = ("لم يتم إدخال مفتاح {0} API بعد.\nهل تريد فتح الإعدادات لإضافته الآن؟ (المفتاح مجاني)", "{0} API key is not configured yet.\nOpen Settings to add it now? (Free key)"),
        ["ApiRequiredTitle"] = ("مفتاح API مطلوب", "API Key Required"),
        ["TranscribingVideo"] = ("جاري استخراج الصوت من الفيديو وتحويله عبر {0}...", "Extracting audio from video & transcribing via {0}..."),
        ["TranscribingAudio"] = ("جاري تجهيز وتحويل الفويس عبر {0}...", "Preparing & transcribing audio via {0}..."),
        ["TranscribingBatch"] = ("جاري تحويل ملف {0} من {1}: {2}...", "Transcribing file {0} of {1}: {2}..."),
        ["TranscribedCopied"] = ("✓ تم استخراج النص بنجاح ونسخه تلقائياً للحافظة!", "✓ Transcribed and copied to clipboard!"),
        ["TranscribedDone"] = ("✓ تم استخراج النص بنجاح!", "✓ Transcription complete!"),
        ["TranscribeCanceled"] = ("تم إلغاء عملية التحويل.", "Transcription canceled."),
        ["TranscribeError"] = ("حدث خطأ أثناء التحويل.", "An error occurred during transcription."),
        ["TranscribeErrorTitle"] = ("خطأ في التحويل", "Transcription Error"),
        ["ApiNeedAnyMsg"] = ("من فضلك أدخل مفتاح Gemini API أو Groq API في الإعدادات أولاً.", "Please add a Gemini or Groq API key in Settings first."),
        ["SummarizingGemini"] = ("جاري تلخيص النص عبر Gemini ({0})...", "Summarizing text via Gemini ({0})..."),
        ["SummarizingGroq"] = ("جاري تلخيص النص عبر Groq...", "Summarizing text via Groq..."),
        ["SummarizedCopied"] = ("✓ تم التلخيص بنجاح ونسخه للحافظة!", "✓ Summary ready and copied to clipboard!"),
        ["SummarizedDone"] = ("✓ تم التلخيص بنجاح!", "✓ Summary ready!"),
        ["SummarizeCanceled"] = ("تم إلغاء التلخيص.", "Summarization canceled."),
        ["SummarizeError"] = ("حدث خطأ أثناء التلخيص.", "An error occurred while summarizing."),
        ["SummarizeErrorTitle"] = ("خطأ في التلخيص", "Summarization Error"),
        ["StatsSummaryLabel"] = ("الملخص", "Summary"),
        ["StatsOriginalLabel"] = ("الأصل", "Original"),
        ["StatsWithLabel"] = ("({0}: {1} كلمة • {2} حرف)", "({0}: {1} words • {2} chars)"),
        ["StatsPlain"] = ("({0} كلمة • {1} حرف)", "({0} words • {1} chars)"),
        ["CopiedSummaryStatus"] = ("تم نسخ الملخص إلى الحافظة.", "Summary copied to clipboard."),
        ["CopiedTextStatus"] = ("تم نسخ النص إلى الحافظة.", "Text copied to clipboard."),
        ["SaveTitleSummary"] = ("تصدير الملخص", "Export Summary"),
        ["SaveTitleTranscript"] = ("تصدير التفريغ", "Export Transcript"),
        ["SaveFilter"] = ("ملف نصي (*.txt)|*.txt|Markdown (*.md)|*.md|صفحة ويب HTML (*.html)|*.html|ملف ترجمة SRT (*.srt)|*.srt|CSV لـ Excel (*.csv)|*.csv|JSON (*.json)|*.json", "Text (*.txt)|*.txt|Markdown (*.md)|*.md|Web Page HTML (*.html)|*.html|Subtitles SRT (*.srt)|*.srt|Excel CSV (*.csv)|*.csv|JSON (*.json)|*.json"),
        ["SavedTo"] = ("تم الحفظ في: {0}", "Saved to: {0}"),
        ["OpenFileTitle"] = ("اختر فويس واتساب أو ملف صوتي أو فيديو", "Select Audio or Video File"),
        ["OpenFileFilter"] = (
            "كل ملفات الصوت والفيديو|*.ogg;*.opus;*.m4a;*.mp3;*.wav;*.aac;*.amr;*.flac;*.wma;*.mp4;*.mkv;*.mov;*.avi;*.wmv;*.flv;*.webm;*.m4v;*.ts;*.3gp|" +
            "ملفات الصوت فقط|*.ogg;*.opus;*.m4a;*.mp3;*.wav;*.aac;*.amr;*.flac;*.wma|" +
            "ملفات الفيديو فقط|*.mp4;*.mkv;*.mov;*.avi;*.wmv;*.flv;*.webm;*.m4v;*.ts;*.3gp|" +
            "كل الملفات|*.*",
            "All Audio & Video|*.ogg;*.opus;*.m4a;*.mp3;*.wav;*.aac;*.amr;*.flac;*.wma;*.mp4;*.mkv;*.mov;*.avi;*.wmv;*.flv;*.webm;*.m4v;*.ts;*.3gp|" +
            "Audio Only|*.ogg;*.opus;*.m4a;*.mp3;*.wav;*.aac;*.amr;*.flac;*.wma|" +
            "Video Only|*.mp4;*.mkv;*.mov;*.avi;*.wmv;*.flv;*.webm;*.m4v;*.ts;*.3gp|" +
            "All Files|*.*"),

        // Settings Window
        ["SettingsWindowTitle"] = ("الإعدادات ومفاتيح API", "Settings & API Keys"),
        ["SettingsHeader"] = ("الإعدادات ومفاتيح API", "Settings & API Keys"),
        ["SettingsSubheader"] = ("المفاتيح بتتحفظ بشكل مشفّر محلياً على جهازك فقط (Windows DPAPI).", "API keys are encrypted locally on your device (Windows DPAPI)."),
        ["SettingsLangLabel"] = ("لغة الواجهة:", "Interface Language:"),
        ["SettingsGeminiTitle"] = ("Google Gemini API (الأفضل للعامية المصرية — مجاني)", "Google Gemini API (Best Accuracy — Free Tier)"),
        ["SettingsGroqTitle"] = ("Groq Whisper API (سريع جداً — مجاني)", "Groq Whisper API (Ultra Fast — Free Tier)"),
        ["SettingsGetKey"] = ("احصل على مفتاح مجاني", "Get Free Key"),
        ["SettingsModelLabel"] = ("الموديل:", "Model:"),
        ["SettingsAutoTranscribe"] = ("ابدأ التحويل تلقائياً فور سحب أو اختيار الفويس", "Auto-transcribe immediately when a file is dropped or selected"),
        ["SettingsAutoCopy"] = ("نسخ النص الناتج تلقائياً إلى الحافظة (Clipboard)", "Auto-copy result to clipboard"),
        ["SettingsSaveBtn"] = ("حفظ الإعدادات", "Save Settings"),
        ["SettingsCancelBtn"] = ("إلغاء", "Cancel"),
        ["SettingsCheckUpdates"] = ("🔄 فحص التحديثات", "🔄 Check Updates"),
        ["SettingsCheckingUpdates"] = ("جاري الفحص...", "Checking..."),
        ["SettingsUpdateAvailTitle"] = ("تحديث جديد متاح", "Update Available"),
        ["SettingsUpdateCheckTitle"] = ("فحص التحديثات", "Check for Updates"),
        ["SettingsOpenReleasePrompt"] = ("{0}\n\nهل تريد فتح صفحة التحميل على GitHub الآن؟", "{0}\n\nOpen the GitHub release page now?")
    };

    public static string Get(AppLanguage lang, string key, params object[] args)
    {
        if (!Strings.TryGetValue(key, out var pair))
            return key;

        var template = lang == AppLanguage.Arabic ? pair.Ar : pair.En;
        return args.Length > 0 ? string.Format(template, args) : template;
    }
}
