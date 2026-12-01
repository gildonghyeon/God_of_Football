using System.Collections.Generic;
using UnityEngine;
namespace MyFootballCareer
{
    // 경기 영상의 관중 소리. 실제 축구장 녹음(Resources/Audio/Crowd, CC0)에서 잘라 쓴 웅성거림이 작게 깔려 있다가,
    // 하이라이트 장면에서 환호 녹음이 크게 나오고 자연스럽게 잦아듭니다. 효과음을 끄면 함께 꺼집니다.
    public class Crowd : MonoBehaviour
    {
        const string Folder = "Audio/Crowd/";
        const float MurmurVolume = 0.30f, CheerVolume = 0.75f, FadeSeconds = 0.6f;
        const float SwapSeconds = 0.5f;       // 새 환호가 나오면 앞의 환호는 이 시간 동안 작아짐
        const float Recover = 2.2f;           // 환호 뒤 이 시간이 지나면 작은 반응도 다시 들림
        static Crowd player;
        static bool active;
        static float mood;                    // 지금 장면의 긴장감 (0~1)

        AudioSource murmur;
        readonly AudioSource[] cheers = new AudioSource[2];
        readonly float[] cheerVol = new float[2];
        AudioClip[] goal, big, small;
        int current, turn;
        float presence, tension, lastSize, lastTime = -99f;

        // 매 프레임: 경기 영상이 나오는 중인지, 장면의 긴장감
        public static void Want(bool on, float sceneMood)
        {
            active = on; mood = Mathf.Clamp01(sceneMood);
            if (player != null || !on || !SoundFx.Enabled) return;
            var go = new GameObject("Crowd");
            DontDestroyOnLoad(go);
            player = go.AddComponent<Crowd>();
        }

        // 하이라이트: 크기(0~1)에 맞는 환호. 경기 영상이 아닐 때는 아무 일도 없음
        public static void Cheer(float size)
        {
            if (active && SoundFx.Enabled && player != null) player.React(Mathf.Clamp01(size));
        }

        void Awake()
        {
            goal = Load("goal_0", "goal_1"); big = Load("cheer_0", "cheer_1"); small = Load("gasp_0", "gasp_1");
            murmur = Source(true);
            murmur.clip = Resources.Load<AudioClip>(Folder + "murmur");
            for (int i = 0; i < cheers.Length; i++) cheers[i] = Source(false);
        }

        static AudioClip[] Load(params string[] names)
        {
            var list = new List<AudioClip>();
            foreach (string n in names) { var c = Resources.Load<AudioClip>(Folder + n); if (c != null) list.Add(c); }
            return list.ToArray();
        }

        AudioSource Source(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.spatialBlend = 0f; s.loop = loop; s.volume = 0f;
            return s;
        }

        void React(float size)
        {
            float now = Time.unscaledTime;
            if (now - lastTime < Recover && size <= lastSize) return;   // 더 큰 환호가 나오는 중이면 작은 반응은 넣지 않음
            var pool = size >= .85f ? goal : size >= .58f ? big : small;
            if (pool.Length == 0) return;
            lastSize = size; lastTime = now;
            current = 1 - current;
            turn++;
            var s = cheers[current];
            s.Stop();
            s.clip = pool[turn % pool.Length];
            s.pitch = 1f + .03f * (turn % 3 - 1);   // 같은 녹음이 되풀이되어도 조금씩 다르게
            float part = size >= .85f ? size : size >= .58f ? Mathf.Lerp(.50f, .85f, (size - .58f) / .27f) : Mathf.Lerp(.32f, .50f, (size - .40f) / .18f);
            cheerVol[current] = CheerVolume * part;
            s.volume = cheerVol[current] * presence;
            s.Play();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bool on = active && SoundFx.Enabled;
            presence = Mathf.MoveTowards(presence, on ? 1f : 0f, dt / FadeSeconds);
            tension = Mathf.MoveTowards(tension, mood, dt / (mood > tension ? .6f : 2f));
            if (murmur.clip != null)
            {
                murmur.volume = presence * MurmurVolume * (1f + 2.2f * tension);   // 골문 앞에서는 술렁임이 커짐
                if (presence > 0f) { if (!murmur.isPlaying) murmur.Play(); }
                else if (murmur.isPlaying) murmur.Pause();
            }
            for (int i = 0; i < cheers.Length; i++)
            {
                if (!cheers[i].isPlaying) continue;
                if (i != current) cheerVol[i] = Mathf.MoveTowards(cheerVol[i], 0f, dt / SwapSeconds * CheerVolume);
                cheers[i].volume = cheerVol[i] * presence;
                if (!on && presence <= 0f || cheerVol[i] <= 0f) cheers[i].Stop();
            }
        }

        void OnDestroy() { if (player == this) player = null; }
    }
}
