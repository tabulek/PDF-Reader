// Czytanie na glos glosami zainstalowanymi w Windows.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Speech.Synthesis;
using System.Threading.Tasks;

namespace CzytnikPDF
{
    class SpeechReader : IDisposable
    {
        SpeechSynthesizer syn;
        Prompt prompt;
        int generation;
        PdfDoc doc;
        int page, endPage, endText;
        PageInfo info;
        int basePos;      // od ktorego znaku Norm zaczyna sie biezaca wypowiedz
        int lastPos;      // ostatnio wypowiadany znak Norm

        public bool Active { get; private set; }
        public bool Paused { get; private set; }
        public int Page { get { return page; } }
        public string VoiceName = "";   // pusty = wybor automatyczny wedlug jezyka strony
        public int Rate;
        internal static bool Mute;      // tylko dla testow

        public event Action StateChanged;
        public event Action<int, List<Box>> Highlight;
        /// true = przeczytano do konca, false = w dokumencie nie ma tekstu
        public event Action<bool> Finished;

        static List<VoiceInfo> voices;
        public static List<VoiceInfo> Voices()
        {
            if (voices != null) return voices;
            voices = new List<VoiceInfo>();
            try
            {
                using (SpeechSynthesizer s = new SpeechSynthesizer())
                    foreach (InstalledVoice v in s.GetInstalledVoices()) if (v.Enabled) voices.Add(v.VoiceInfo);
            }
            catch (Exception) { }
            return voices;
        }

        /// endText: koniec zakresu na stronie endPage (int.MaxValue = do konca strony)
        public void Start(PdfDoc d, int startPage, int startText, int lastPage, int lastText)
        {
            Stop();
            doc = d; endPage = lastPage; endText = lastText;
            Active = true; Paused = false;
            if (syn == null)
            {
                syn = new SpeechSynthesizer();
                if (Mute) syn.SetOutputToNull(); else syn.SetOutputToDefaultAudioDevice();
                syn.SpeakProgress += OnProgress;
                syn.SpeakCompleted += OnCompleted;
            }
            Raise();
            Load(startPage, startText, false);
        }

        async void Load(int from, int startText, bool spoken)
        {
            int gen = ++generation;
            PdfDoc d = doc;
            int last = endPage, lastText = endText;
            int found = -1;
            PageInfo pi = null;
            await Task.Run(delegate
            {
                for (int p = from; p <= last && gen == generation; p++)
                {
                    PageInfo x = d.GetInfo(p);
                    int s = p == from ? x.ToNorm(startText) : 0;
                    int e = p == last && lastText != int.MaxValue ? x.ToNorm(lastText) : x.Norm.Length;
                    if (e > s && x.Norm.Substring(s, e - s).Trim().Length > 0) { found = p; pi = x; return; }
                }
            });
            if (gen != generation || !Active) return;
            if (found < 0)
            {
                Stop();
                if (Finished != null) Finished(spoken);
                return;
            }
            page = found; info = pi;
            Speak(found == from ? pi.ToNorm(startText) : 0);
        }

        void Speak(int pos)
        {
            string text = info.Norm;
            int end = page == endPage && endText != int.MaxValue ? info.ToNorm(endText) : text.Length;
            if (pos >= end) { Next(); return; }
            basePos = lastPos = pos;
            string part = text.Substring(pos, end - pos);
            try
            {
                string v = VoiceName.Length > 0 ? VoiceName : PickVoice(text);
                if (v != null) syn.SelectVoice(v);
            }
            catch (ArgumentException) { }
            syn.Rate = Rate;
            prompt = new Prompt(part);
            syn.SpeakAsync(prompt);
            Raise();
        }

        void Next()
        {
            if (page >= endPage)
            {
                Stop();
                if (Finished != null) Finished(true);
            }
            else Load(page + 1, 0, true);
        }

        void OnProgress(object s, SpeakProgressEventArgs e)
        {
            if (!Active || e.Prompt != prompt) return;
            int a = basePos + e.CharacterPosition;
            lastPos = a;
            if (e.CharacterCount <= 0) return;
            List<Box> boxes = info.RangeBoxes(info.ToText(a), info.ToText(a + e.CharacterCount - 1) + 1);
            if (Highlight != null) Highlight(page, boxes);
        }

        void OnCompleted(object s, SpeakCompletedEventArgs e)
        {
            if (!Active || e.Prompt != prompt || e.Cancelled) return;
            prompt = null;
            Next();
        }

        void Cancel()
        {
            prompt = null;
            if (syn == null) return;
            syn.SpeakAsyncCancelAll();
            if (syn.State == SynthesizerState.Paused) syn.Resume();
        }

        public void TogglePause()
        {
            if (!Active || syn == null) return;
            if (Paused) syn.Resume(); else syn.Pause();
            Paused = !Paused;
            Raise();
        }

        /// Nowy glos lub tempo - czyta dalej od biezacego slowa.
        public void Restart()
        {
            if (!Active || info == null || prompt == null) return;
            int pos = lastPos;
            Cancel();
            Paused = false;
            Speak(pos);
        }

        public void Stop()
        {
            generation++;
            bool was = Active;
            Active = false; Paused = false; info = null;
            Cancel();
            if (was)
            {
                if (Highlight != null) Highlight(-1, null);
                Raise();
            }
        }

        void Raise() { if (StateChanged != null) StateChanged(); }

        static readonly string[] PlWords = { " i ", " w ", " na ", " z ", " do ", " się ", " jest ", " nie ", " oraz ", " że " };
        static readonly string[] EnWords = { " the ", " of ", " and ", " to ", " is ", " in ", " for ", " with ", " that ", " a " };

        public static string DetectLanguage(string text)
        {
            string t = " " + (text.Length > 6000 ? text.Substring(0, 6000) : text).ToLowerInvariant() + " ";
            int pl = 0, en = 0;
            foreach (char c in t) if ("ąęłśżźćńó".IndexOf(c) >= 0) pl++;
            foreach (string w in PlWords) pl += Count(t, w);
            foreach (string w in EnWords) en += Count(t, w);
            if (pl == 0 && en == 0) return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            return pl >= en ? "pl" : "en";
        }

        static int Count(string t, string w)
        {
            int n = 0;
            for (int i = t.IndexOf(w, StringComparison.Ordinal); i >= 0; i = t.IndexOf(w, i + 1, StringComparison.Ordinal)) n++;
            return n;
        }

        static string PickVoice(string text)
        {
            string lang = DetectLanguage(text);
            foreach (VoiceInfo v in Voices()) if (v.Culture.TwoLetterISOLanguageName == lang) return v.Name;
            return null;
        }

        public void Dispose()
        {
            Stop();
            if (syn != null) syn.Dispose();
            syn = null;
        }
    }
}
