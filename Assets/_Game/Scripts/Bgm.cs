using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
namespace MyFootballCareer
{
    public enum BgmTrack { None, Title, Menu }

    // 배경음악. 소리 파일 없이 아래 BgmSynth가 악보를 8비트 게임기 느낌(사각파 2개·삼각파 베이스·잡음 드럼)으로 연주합니다.
    // 경기 영상에서는 음악 대신 관중 소리(Crowd)가 나옵니다. 화면이 바뀌면 부드럽게 다음 곡으로 넘어갑니다. 켜기/끄기는 이 기기에만 저장합니다 (PlayerPrefs).
    public class Bgm : MonoBehaviour
    {
        const string PrefKey = "gof_bgm_on";
        const float Volume = 0.34f, FadeSeconds = 0.7f;
        static Bgm player;
        static bool? enabledPref;
        static BgmTrack wanted;
        static bool ducked;

        readonly Dictionary<BgmTrack, AudioClip> clips = new Dictionary<BgmTrack, AudioClip>();
        readonly Dictionary<BgmTrack, Task<float[]>> jobs = new Dictionary<BgmTrack, Task<float[]>>();
        readonly Dictionary<BgmTrack, AudioSource> sources = new Dictionary<BgmTrack, AudioSource>();

        public static bool Enabled
        {
            get
            {
                if (enabledPref == null) { try { enabledPref = PlayerPrefs.GetInt(PrefKey, 1) == 1; } catch { enabledPref = true; } }
                return enabledPref.Value;
            }
            set
            {
                enabledPref = value;
                try { PlayerPrefs.SetInt(PrefKey, value ? 1 : 0); PlayerPrefs.Save(); } catch { }
            }
        }

        // 지금 화면에 맞는 곡 (매 프레임 불러도 됨). duck이면 잠시 작게 (시상식 팡파레 등)
        public static void Want(BgmTrack track, bool duck)
        {
            wanted = track; ducked = duck;
            if (player != null || !Enabled || track == BgmTrack.None) return;
            var go = new GameObject("Bgm");
            DontDestroyOnLoad(go);
            player = go.AddComponent<Bgm>();
        }

        void Update()
        {
            BgmTrack now = Enabled ? wanted : BgmTrack.None;
            if (now != BgmTrack.None && !sources.ContainsKey(now)) Prepare(now);
            float step = Time.unscaledDeltaTime / FadeSeconds * Volume;
            foreach (var pair in sources)
            {
                var s = pair.Value;
                float goal = pair.Key == now ? (ducked ? Volume * 0.3f : Volume) : 0f;
                if (goal > 0f && !s.isPlaying) { s.time = 0f; s.volume = 0f; s.Play(); }
                s.volume = Mathf.MoveTowards(s.volume, goal, step);
                if (goal <= 0f && s.volume <= 0f && s.isPlaying) s.Stop();
            }
        }

        // 곡은 처음 필요할 때 다른 스레드에서 한 번만 만듦 (화면이 끊기지 않게)
        void Prepare(BgmTrack track)
        {
            if (!jobs.TryGetValue(track, out var job))
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                job = Task.FromResult(BgmSynth.Render(track));
#else
                job = Task.Run(() => BgmSynth.Render(track));
#endif
                jobs[track] = job;
            }
            if (!job.IsCompleted) return;
            if (job.IsFaulted) { Debug.LogWarning("배경음악을 만들지 못했습니다: " + job.Exception.GetBaseException().Message); sources[track] = Source(null); return; }
            float[] data = job.Result;
            var clip = AudioClip.Create("bgm_" + track, data.Length, 1, BgmSynth.Rate, false);
            clip.SetData(data, 0);
            clips[track] = clip;
            sources[track] = Source(clip);
            jobs[track] = Task.FromResult(new float[0]);   // 만든 값은 비워 메모리를 아낌
        }

        AudioSource Source(AudioClip clip)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.spatialBlend = 0f; s.loop = true; s.volume = 0f; s.clip = clip;
            return s;
        }

        void OnDestroy()
        {
            foreach (var c in clips.Values) if (c != null) Destroy(c);
            if (player == this) player = null;
        }
    }

    // 악보와 8비트 연주기. 한 마디는 16칸(16분음표), 음은 "이름.길이" (쉼표는 -). 끝과 처음이 이어지도록 소리의 꼬리와 메아리는 곡 앞으로 감습니다.
    public static class BgmSynth
    {
        public const int Rate = 22050;

        class Song
        {
            public float bpm;
            public string[] chords;       // 마디마다 화음 (예: Am, D)
            public string[] lead;         // 마디마다 주 선율
            public int style;             // 0 타이틀(행진), 1 메뉴(느긋하게)
            public float leadVol, arpVol, bassVol, drumVol;
        }

        static Song Get(BgmTrack track)
        {
            switch (track)
            {
                case BgmTrack.Title:
                    return new Song
                    {
                        bpm = 112f, style = 0, leadVol = .30f, arpVol = .085f, bassVol = .34f, drumVol = .9f,
                        chords = new[] { "D", "A", "Bm", "G", "D", "A", "G", "A", "Bm", "G", "D", "A", "G", "A", "D", "A" },
                        lead = new[]
                        {
                            "D5.4 F#5.2 A5.6 F#5.4", "E5.4 A4.2 C#5.2 E5.6 -.2", "F#5.4 D5.2 F#5.2 B5.6 A5.2", "G5.6 F#5.2 E5.6 -.2",
                            "D5.4 F#5.2 A5.6 D6.4", "C#6.6 B5.2 A5.6 -.2", "B5.4 A5.2 G5.2 F#5.4 E5.4", "E5.6 F#5.2 E5.2 C#5.4 -.2",
                            "B4.2 D5.2 F#5.4 F#5.2 E5.2 D5.4", "D5.2 E5.2 G5.4 G5.2 F#5.2 E5.4", "F#5.4 A5.2 F#5.2 D5.6 -.2", "E5.4 F#5.2 G5.2 A5.6 -.2",
                            "B5.4 D6.2 B5.2 A5.4 G5.4", "A5.4 C#6.2 A5.2 E5.4 G5.4", "F#5.6 A5.2 D6.6 -.2", "C#6.4 A5.4 E5.4 -.4"
                        }
                    };
                default:
                    return new Song
                    {
                        bpm = 96f, style = 1, leadVol = .23f, arpVol = .075f, bassVol = .30f, drumVol = .5f,
                        chords = new[] { "G", "Em", "C", "D", "G", "Em", "C", "D", "Am", "D", "Bm", "Em", "C", "D", "G", "D" },
                        lead = new[]
                        {
                            "B4.4 D5.4 G5.6 F#5.2", "E5.8 -.2 D5.2 B4.4", "C5.4 E5.4 G5.4 E5.4", "D5.10 -.6",
                            "B4.4 D5.4 G5.4 A5.4", "B5.6 A5.2 G5.6 -.2", "E5.4 G5.4 A5.4 G5.4", "F#5.6 E5.2 D5.6 -.2",
                            "C5.4 E5.4 A5.6 G5.2", "F#5.6 D5.2 A4.6 -.2", "B4.4 D5.4 F#5.6 A5.2", "G5.8 E5.6 -.2",
                            "E5.4 C5.4 G5.4 E5.4", "F#5.4 D5.4 A5.4 F#5.4", "G5.12 -.4", "D5.4 E5.4 F#5.4 A5.4"
                        }
                    };
            }
        }

        public static float[] Render(BgmTrack track)
        {
            var song = Get(track);
            double cell = 60.0 / song.bpm / 4.0;                       // 16분음표 한 칸 (초)
            int bars = song.chords.Length, n = (int)Math.Round(bars * 16 * cell * Rate);
            var lead = new float[n]; var rest = new float[n];
            for (int bar = 0; bar < bars; bar++)
            {
                double t0 = bar * 16 * cell;
                int[] chord = Chord(song.chords[bar]);
                // 주 선율
                int at = 0;
                foreach (string token in song.lead[bar].Split(' '))
                {
                    int dot = token.LastIndexOf('.'), len = int.Parse(token.Substring(dot + 1), System.Globalization.CultureInfo.InvariantCulture);
                    string note = token.Substring(0, dot);
                    if (note != "-") Pulse(lead, t0 + at * cell, len * cell * .94, Freq(Midi(note)), song.style == 1 ? .5f : .25f, song.leadVol, true);
                    at += len;
                }
                if (at != 16) throw new InvalidOperationException(track + " " + (bar + 1) + "마디의 길이가 " + at + "칸입니다.");
                // 펼친 화음
                for (int i = 0; i < 16; i += 2)
                {
                    int tone = song.style == 1 ? new[] { 0, 1, 2, 1 }[i / 2 % 4] : new[] { 0, 1, 2, 3 }[i / 2 % 4];
                    int midi = 60 + chord[0] + (tone == 3 ? 12 : chord[1 + tone]);
                    if (chord[0] >= 7) midi -= 12;   // 너무 높지 않게
                    Pulse(rest, t0 + i * cell, 1.6 * cell, Freq(midi), .125f, song.arpVol, false);
                }
                // 베이스
                int root = 36 + chord[0]; if (chord[0] >= 7) root -= 12; if (root < 28) root += 12;
                if (song.style == 0)
                {
                    int[] beat = { 0, 0, 7, 0 };
                    for (int i = 0; i < 4; i++) { Triangle(rest, t0 + i * 4 * cell, 2.6 * cell, Freq(root + beat[i]), song.bassVol); if (i % 2 == 1) Triangle(rest, t0 + (i * 4 + 3) * cell, .9 * cell, Freq(root + 12), song.bassVol * .8f); }
                }
                else
                {
                    Triangle(rest, t0, 6.5 * cell, Freq(root), song.bassVol); Triangle(rest, t0 + 8 * cell, 3.5 * cell, Freq(root), song.bassVol); Triangle(rest, t0 + 12 * cell, 3.5 * cell, Freq(root + 7), song.bassVol);
                }
                // 드럼
                bool last = bar % 8 == 7;
                for (int i = 0; i < 16; i++)
                {
                    double at0 = t0 + i * cell;
                    float d = song.drumVol;
                    if (song.style == 0)
                    {
                        if (i == 0 || i == 8 || i == 10) Kick(rest, at0, d);
                        if (i == 4 || i == 12 || i == 15) Snare(rest, at0, d * (i == 15 ? .5f : 1f));
                        if (i % 2 == 0) Hat(rest, at0, d * .6f);
                    }
                    else
                    {
                        if (i == 0 || i == 10) Kick(rest, at0, d);
                        if (i == 4 || i == 12) Snare(rest, at0, d * .55f);
                        if (i % 4 == 2) Hat(rest, at0, d * .7f);
                    }
                    if (last && i >= 12 && song.style != 1) Snare(rest, at0, d * (.4f + .12f * (i - 12)));   // 8마디마다 채워 넣기
                }
            }
            // 주 선율의 메아리 (점8분음표 뒤, 두 번)
            int delay = (int)Math.Round(3 * cell * Rate);
            var mix = new float[n];
            for (int i = 0; i < n; i++)
            {
                float e1 = lead[(i - delay % n + n) % n], e2 = lead[(i - 2 * delay % n + n) % n];
                mix[i] = lead[i] + .26f * e1 + .11f * e2 + rest[i];
            }
            // 아주 날카로운 높은 소리를 살짝 깎고(끝과 처음이 이어지게 한 바퀴 먼저 돌림), 크기를 맞춤
            float low = 0f; const float soft = .72f;
            for (int i = n - 2000; i < n; i++) low += soft * (mix[i] - low);
            float peak = 0f;
            for (int i = 0; i < n; i++) { low += soft * (mix[i] - low); mix[i] = low; peak = Math.Max(peak, Math.Abs(low)); }
            float gain = peak > 0f ? (song.style == 1 ? .64f : .92f) / peak : 1f;   // 메뉴 곡은 작게
            for (int i = 0; i < n; i++) mix[i] *= gain;
            return mix;
        }

        // ---------- 음 ----------
        static double Freq(int midi) { return 440.0 * Math.Pow(2.0, (midi - 69) / 12.0); }

        static int Midi(string note)
        {
            int step = "C D EF G A B".IndexOf(note[0]);
            bool sharp = note.Length > 2 && note[1] == '#';
            return 12 * (note[note.Length - 1] - '0' + 1) + step + (sharp ? 1 : 0);
        }

        // 화음: 뿌리음(0~11), 그 위의 세 음
        static int[] Chord(string name)
        {
            bool minor = name.EndsWith("m", StringComparison.Ordinal);
            string root = minor ? name.Substring(0, name.Length - 1) : name;
            int pitch = "C D EF G A B".IndexOf(root[0]) + (root.Length > 1 && root[1] == '#' ? 1 : 0);
            return new[] { pitch, 0, minor ? 3 : 4, 7 };
        }

        // ---------- 악기 ----------
        // 사각파 (계단에서 생기는 지글거림을 줄인 것). lead면 길게 끌 때 살짝 떨림
        static void Pulse(float[] o, double start, double seconds, double freq, float duty, float vol, bool isLead)
        {
            int s = (int)(start * Rate), n = (int)(seconds * Rate), tail = (int)(.03 * Rate);
            double phase = 0;
            for (int i = 0; i < n + tail; i++)
            {
                double t = i / (double)Rate, f = freq;
                if (isLead && t > .18) f *= 1.0 + .006 * Math.Min(1.0, (t - .18) / .15) * Math.Sin(2 * Math.PI * 5.5 * t);
                double dt = f / Rate;
                phase += dt; if (phase >= 1) phase -= 1;
                double v = phase < duty ? 1 : -1;
                v += Blep(phase, dt);
                double q = phase - duty; if (q < 0) q += 1;
                v -= Blep(q, dt);
                v -= 2 * duty - 1;   // 가운데로
                double env = Math.Min(1.0, t / .004) * (isLead ? .62 + .38 * Math.Exp(-t * 5.0) : Math.Exp(-t * 9.0));
                if (i > n) env *= 1.0 - (i - n) / (double)tail;
                o[(s + i) % o.Length] += (float)(v * env * vol);
            }
        }

        static double Blep(double p, double dt)
        {
            if (p < dt) { p /= dt; return p + p - p * p - 1; }
            if (p > 1 - dt) { p = (p - 1) / dt; return p * p + p + p + 1; }
            return 0;
        }

        // 계단이 있는 삼각파 (16단계)
        static void Triangle(float[] o, double start, double seconds, double freq, float vol)
        {
            int s = (int)(start * Rate), n = (int)(seconds * Rate), tail = (int)(.02 * Rate);
            double phase = .25;
            for (int i = 0; i < n + tail; i++)
            {
                phase += freq / Rate; if (phase >= 1) phase -= 1;
                double v = 1 - 4 * Math.Abs(phase - .5);
                v = Math.Round(v * 7.5) / 7.5;
                double t = i / (double)Rate, env = Math.Min(1.0, t / .003) * (.8 + .2 * Math.Exp(-t * 8));
                if (i > n) env *= 1.0 - (i - n) / (double)tail;
                o[(s + i) % o.Length] += (float)(v * env * vol);
            }
        }

        static void Kick(float[] o, double start, float vol)
        {
            int s = (int)(start * Rate), n = (int)(.16 * Rate);
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                phase += (48 + 130 * Math.Exp(-t * 32)) / Rate;
                o[(s + i) % o.Length] += (float)(Math.Sin(2 * Math.PI * phase) * Math.Exp(-t * 16) * Math.Min(1.0, (n - i) / 200.0) * .42 * vol);
            }
        }

        static void Snare(float[] o, double start, float vol)
        {
            int s = (int)(start * Rate), n = (int)(.13 * Rate);
            uint r = 0xACE1u + (uint)s;
            float hold = 0f;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                if (i % 2 == 0) { r ^= r << 13; r ^= r >> 17; r ^= r << 5; hold = (r & 0xFFFF) / 32768f - 1f; }   // 게임기 잡음처럼 거칠게
                double body = Math.Sin(2 * Math.PI * 185 * t) * Math.Exp(-t * 40) * .35;
                o[(s + i) % o.Length] += (float)((hold * Math.Exp(-t * 26) * .20 + body * .5) * Math.Min(1.0, (n - i) / 100.0) * vol);
            }
        }

        static void Hat(float[] o, double start, float vol)
        {
            int s = (int)(start * Rate), n = (int)(.045 * Rate);
            uint r = 0x1234567u + (uint)s;
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                r ^= r << 13; r ^= r >> 17; r ^= r << 5;
                float x = (r & 0xFFFF) / 32768f - 1f, hi = x - prev; prev = x;
                o[(s + i) % o.Length] += (float)(hi * Math.Exp(-i / (double)Rate * 80) * .055 * vol);
            }
        }
    }
}
