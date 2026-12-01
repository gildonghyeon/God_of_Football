using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace MyFootballCareer
{
    // 게임을 켜면 처음 나오는 화면: 밤 경기장 위의 제목, 사진 찍듯 2열로 선 선수 10명과 그 앞 가운데의 내 선수(주장), 아래에 '화면을 눌러 시작'.
    // 키우는 선수가 없으면 주장 자리는 검은 실루엣입니다.
    // 배경(backdrop)은 화면 전체에, 글자와 버튼(Hud)은 안전 영역 안에 둡니다. CareerPrototypeUI가 만들고 매 프레임 Tick을 부릅니다.
    public class TitleView
    {
        public bool hasPlayer;                          // 키우는 선수가 있는지 (없으면 실루엣)
        public string name;
        public int hair, skin, kit, boots; public bool gloves;
        public int teamKit, keeperKit;                  // 함께 선 선수들의 유니폼 (필드 선수, 골키퍼)
    }

    public class TitleScreen
    {
        // 함께 선 선수 10명: 만들 수 있는 머리색·피부색·축구화의 조합. 앞의 6명이 뒷줄, 뒤의 4명이 앞줄
        static readonly int[,] Looks =
        {
            { 3, 0, 2 }, { 1, 3, 4 }, { 4, 1, 3 }, { 6, 0, 1 }, { 2, 2, 6 }, { 5, 0, 9 },
            { 1, 1, 5 }, { 0, 2, 8 }, { 3, 3, 7 }, { 4, 0, 1 }
        };
        // 자리: 가운데에서 옆으로(화면 폭 기준), 바닥 높이(주장 발 기준), 키
        const float BackY = .265f, BackSize = .335f, FrontY = .085f, FrontSize = .375f, CaptainSize = .45f;
        static readonly float[] BackX = { -.385f, -.231f, -.077f, .077f, .231f, .385f };
        static readonly float[] FrontX = { -.345f, -.185f, .185f, .345f };

        const int IdleFrames = 4, Stars = 26, Motes = 12;
        readonly Font font;
        GameObject backdrop, hud;
        RectTransform back, pitch, player, shadow, ball, beamL, beamR;
        Image playerImage;
        Text prompt, name;
        CanvasGroup logo;
        readonly List<Image> stars = new List<Image>();
        readonly List<RectTransform> motes = new List<RectTransform>();
        readonly List<Image> moteImages = new List<Image>();
        readonly List<RectTransform> mates = new List<RectTransform>(), mateShadows = new List<RectTransform>();
        Sprite[] frames = new Sprite[0];
        float t;
        // 경기장 그림(912x1490)에서 흰 선이 없는 잔디만 (크게 확대해서 씀)
        const float PitchX = 575f, PitchTop = 376f, PitchW = 240f, PitchH = 256f;
        const float pitchAspect = PitchW / PitchH;

        public bool Active { get { return hud != null; } }
        public Transform Hud { get { return hud != null ? hud.transform : null; } }

        public TitleScreen(Font font) { this.font = font; }

        public void Show(Transform canvas, Transform safeRoot, TitleView v, Action onStart)
        {
            Close();
            t = 0f;
            back = Rect("TitleBackdrop", canvas); Fill(back); back.SetSiblingIndex(1);   // 바탕색 바로 위, 다른 화면 아래
            backdrop = back.gameObject;
            backdrop.AddComponent<RectMask2D>();
            var owned = backdrop.AddComponent<OwnedObjects>();
            BuildSky(owned);
            BuildPitch(owned);
            BuildTeam(owned, v);
            BuildShade(owned);

            var root = Rect("Title", safeRoot); Fill(root); hud = root.gameObject;
            var tap = hud.AddComponent<Image>(); tap.color = Color.clear;   // 화면 어디를 눌러도 시작
            var button = hud.AddComponent<Button>(); button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { SoundFx.Play(Sfx.Click); if (onStart != null) onStart(); });

            var logoRect = Rect("Logo", root); Anchor(logoRect, .04f, .70f, .96f, .94f);
            logo = logoRect.gameObject.AddComponent<CanvasGroup>(); logo.blocksRaycasts = false;
            Text("GOD OF", logoRect, 0f, .62f, 1f, .98f, 55, Color.white, true);
            Text("FOOTBALL", logoRect, 0f, .16f, 1f, .68f, 110, PixelTheme.Accent, true);
            Text("나의 축구 커리어", logoRect, 0f, 0f, 1f, .15f, 22, new Color(.80f, .88f, 1f, 1f), false);
            name = Text(v.hasPlayer ? v.name : "???", root, .1f, .196f, .9f, .232f, 24, Color.white, true);
            prompt = Text("화면을 눌러 시작", root, .05f, .125f, .95f, .185f, 33, Color.white, true);
            Tick(0f);
        }

        public void Close()
        {
            if (backdrop != null) UnityEngine.Object.Destroy(backdrop);
            if (hud != null) { hud.SetActive(false); UnityEngine.Object.Destroy(hud); }
            backdrop = hud = null; name = null;
            stars.Clear(); motes.Clear(); moteImages.Clear(); mates.Clear(); mateShadows.Clear(); frames = new Sprite[0];
        }

        public void Tick(float dt)
        {
            if (hud == null) return;
            t += Mathf.Min(dt, .1f);
            float w = back.rect.width, h = back.rect.height;
            if (w <= 0f || h <= 0f) return;
            // 잔디: 화면 아래 60%를 빈틈없이 덮게
            float ph = Mathf.Max(h * .60f, w / pitchAspect);
            pitch.sizeDelta = new Vector2(ph * pitchAspect, ph);
            pitch.anchoredPosition = new Vector2(0f, h * .60f - ph);
            // 단체 사진: u는 사람 크기의 기준 (세로로 긴 화면에서는 화면 폭)
            float u = Mathf.Min(w, h * .62f), ground = h * .245f;
            for (int i = 0; i < mates.Count; i++)
            {
                bool rear = i < BackX.Length;
                float size = u * (rear ? BackSize : FrontSize);
                var at = new Vector2(u * (rear ? BackX[i] : FrontX[i - BackX.Length]), ground + u * (rear ? BackY : FrontY));
                Stand(mates[i], mateShadows[i], at, size, 1f + .008f * Mathf.Sin(t * 1.9f + i * 1.3f));   // 살짝 숨쉬기
            }
            if (frames.Length > 0) playerImage.sprite = frames[(int)(t * 4f) % frames.Length];
            float cap = u * CaptainSize;
            Stand(player, shadow, new Vector2(0f, ground), cap, 1f);
            ball.sizeDelta = Vector2.one * cap * .13f;
            ball.anchoredPosition = new Vector2(cap * .27f, ground + cap * .03f);
            // 조명이 천천히 흔들림
            beamL.sizeDelta = beamR.sizeDelta = new Vector2(w * .55f, h * .85f);
            beamL.localEulerAngles = new Vector3(0f, 0f, 24f + 3f * Mathf.Sin(t * .5f));
            beamR.localEulerAngles = new Vector3(0f, 0f, -24f - 3f * Mathf.Sin(t * .5f + 1f));
            for (int i = 0; i < stars.Count; i++) { var c = stars[i].color; c.a = .35f + .25f * Mathf.Sin(t * (.6f + i % 5 * .15f) + i * 1.7f); stars[i].color = c; }
            for (int i = 0; i < motes.Count; i++)   // 금빛 조각이 위로 떠오름
            {
                float k = Mathf.Repeat(t * (.04f + i % 4 * .012f) + i * .137f, 1f);
                motes[i].anchoredPosition = new Vector2(w * (Mathf.Repeat(i * .379f, 1f) - .5f) + 16f * Mathf.Sin(t + i), h * (.12f + .62f * k));
                var c = moteImages[i].color; c.a = .5f * Mathf.Sin(k * Mathf.PI); moteImages[i].color = c;
            }
            float show = Mathf.Clamp01(t / .5f);   // 제목이 부드럽게 나타남
            logo.alpha = show;
            logo.transform.localScale = Vector3.one * (1.06f - .06f * Smooth(show));
            var p = prompt.color; p.a = Mathf.Clamp01((t - .5f) / .4f) * (.72f + .28f * Mathf.Cos(t * 2.2f)); prompt.color = p;   // 번쩍이지 않게 천천히
        }

        static float Smooth(float x) { return x * x * (3f - 2f * x); }

        // ---------- 그림 만들기 ----------
        void BuildSky(OwnedObjects owned)
        {
            var sky = Rect("Sky", back); Fill(sky);
            AddImage(sky, Color.white).sprite = Gradient(owned, new Color(.16f, .27f, .52f, 1f), new Color(.02f, .04f, .12f, 1f));
            for (int i = 0; i < Stars; i++)
            {
                var r = Rect("Star", back);
                r.anchorMin = r.anchorMax = new Vector2(Mathf.Repeat(i * .618f + .07f, 1f), .62f + .37f * Mathf.Repeat(i * .414f + .2f, 1f));
                float s = i % 4 == 0 ? 5f : 3f; r.sizeDelta = new Vector2(s, s);
                stars.Add(AddImage(r, Color.white));
            }
            var beam = Beam(owned);
            beamL = MakeBeam(beam, 0f); beamR = MakeBeam(beam, 1f);
        }

        RectTransform MakeBeam(Sprite sprite, float x)
        {
            var r = Rect("Beam", back);
            r.anchorMin = r.anchorMax = new Vector2(x, 1f); r.pivot = new Vector2(.5f, 1f);
            AddImage(r, new Color(.85f, .93f, 1f, .20f)).sprite = sprite;
            return r;
        }

        void BuildPitch(OwnedObjects owned)
        {
            pitch = Rect("Pitch", back);
            pitch.anchorMin = pitch.anchorMax = new Vector2(.5f, 0f); pitch.pivot = new Vector2(.5f, 0f);
            var raw = pitch.gameObject.AddComponent<RawImage>(); raw.raycastTarget = false;
            raw.texture = Resources.Load<Texture2D>("Art/Match/stadium");
            raw.uvRect = new UnityEngine.Rect(PitchX / 912f, 1f - (PitchTop + PitchH) / 1490f, PitchW / 912f, PitchH / 1490f);
            raw.color = raw.texture != null ? new Color(.72f, .78f, .92f, 1f) : new Color(.10f, .32f, .16f, 1f);   // 밤 느낌
            // 하늘과 경기장이 부드럽게 이어지게
            var haze = Rect("Haze", back); Anchor(haze, 0f, .51f, 1f, .602f);
            AddImage(haze, Color.white).sprite = Gradient(owned, new Color(.076f, .132f, .28f, 0f), new Color(.076f, .132f, .28f, 1f));
        }

        static void Stand(RectTransform who, RectTransform shade, Vector2 feet, float size, float breath)
        {
            who.sizeDelta = new Vector2(size * 100f / 130f, size * breath);
            who.anchoredPosition = feet;
            shade.sizeDelta = new Vector2(size * .40f, size * .11f);
            shade.anchoredPosition = feet + new Vector2(0f, size * .03f);
        }

        void BuildTeam(OwnedObjects owned, TitleView v)
        {
            for (int i = 0; i < Motes; i++)
            {
                var r = Rect("Mote", back); r.anchorMin = r.anchorMax = new Vector2(.5f, 0f);
                float s = i % 3 == 0 ? 7f : 5f; r.sizeDelta = new Vector2(s, s);
                motes.Add(r); moteImages.Add(AddImage(r, PixelTheme.Accent));
            }
            var disc = Disc(owned);
            for (int i = 0; i < Looks.GetLength(0); i++)
            {
                bool keeper = i == 2 && !v.gloves;   // 뒷줄의 한 명은 골키퍼 (내 선수가 골키퍼면 모두 필드 선수)
                mateShadows.Add(Shade(disc));
                var body = Body("Mate"); mates.Add(body);
                var image = AddImage(body, Color.white); image.preserveAspect = false;
                image.sprite = Look(owned, 0, Looks[i, 0], Looks[i, 1], keeper ? v.keeperKit : v.teamKit, Looks[i, 2], keeper, false);
                image.enabled = image.sprite != null;
            }
            shadow = Shade(disc);
            player = Body("Captain");
            playerImage = AddImage(player, v.hasPlayer ? Color.white : Color.black);   // 키우는 선수가 없으면 검은 실루엣
            var list = new List<Sprite>();
            for (int i = 0; i < IdleFrames; i++)
            {
                var sprite = Look(owned, i, v.hair, v.skin, v.kit, v.boots, v.gloves, v.hasPlayer);
                if (sprite != null) list.Add(sprite);
            }
            frames = list.ToArray();
            playerImage.enabled = frames.Length > 0;
            if (frames.Length > 0) playerImage.sprite = frames[0];
            ball = Rect("Ball", back); ball.anchorMin = ball.anchorMax = new Vector2(.5f, 0f);
            var ballRaw = ball.gameObject.AddComponent<RawImage>(); ballRaw.raycastTarget = false;
            ballRaw.texture = Resources.Load<Texture2D>("Art/Chars/ball"); ballRaw.enabled = ballRaw.texture != null;
        }

        RectTransform Shade(Sprite disc)
        {
            var r = Rect("Shadow", back); r.anchorMin = r.anchorMax = new Vector2(.5f, 0f);
            AddImage(r, new Color(0f, 0f, 0f, .40f)).sprite = disc;
            return r;
        }

        RectTransform Body(string n)
        {
            var r = Rect(n, back); r.anchorMin = r.anchorMax = new Vector2(.5f, 0f); r.pivot = new Vector2(.5f, .06f);
            return r;
        }

        // 정면으로 선 그림에 외형을 입힘. armband면 주장 완장을 그림
        static Sprite Look(OwnedObjects owned, int frame, int hair, int skin, int kit, int boots, bool gloves, bool armband)
        {
            var asset = Resources.Load<TextAsset>("Art/Chars/blue_idle_front_" + frame);
            var tex = asset != null ? PlayerLook.LoadRecolored(asset.bytes, hair, skin, kit, boots, gloves) : null;
            if (tex == null) return null;
            if (armband)
            {
                var px = tex.GetPixels32();
                Armband(px, tex.width, tex.height);
                tex.SetPixels32(px); tex.Apply(false, false);
            }
            tex.filterMode = FilterMode.Point;
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            owned.items.Add(tex); owned.items.Add(sprite);
            return sprite;
        }

        // 화면 오른쪽 소매에 노란 완장 (윤곽선은 그대로 둠). 그림 데이터는 아래 줄부터
        public static void Armband(Color32[] px, int w, int h)
        {
            for (int top = 71; top <= 74; top++)
                for (int x = 66; x <= 77; x++)
                {
                    int i = (h - 1 - top) * w + x;
                    if (i < 0 || i >= px.Length || px[i].a < 128) continue;
                    if (Mathf.Max(px[i].r, Mathf.Max(px[i].g, px[i].b)) < 60) continue;
                    px[i] = top == 74 ? new Color32(214, 160, 30, 255) : new Color32(255, 214, 60, 255);
                }
        }

        // 아래쪽을 어둡게 해서 글자가 잘 보이게
        void BuildShade(OwnedObjects owned)
        {
            var shade = Rect("Shade", back); Anchor(shade, 0f, 0f, 1f, .34f);
            AddImage(shade, Color.white).sprite = Gradient(owned, new Color(.02f, .04f, .10f, .92f), new Color(.02f, .04f, .10f, 0f));
        }

        static Sprite Own(OwnedObjects owned, Texture2D tex)
        {
            tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Bilinear; tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            owned.items.Add(tex); owned.items.Add(s);
            return s;
        }

        static Sprite Gradient(OwnedObjects owned, Color bottom, Color top)
        {
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++) tex.SetPixel(0, y, Color.Lerp(bottom, top, y / 63f));
            return Own(owned, tex);
        }

        // 위가 좁고 아래로 퍼지며 흐려지는 조명
        static Sprite Beam(OwnedObjects owned)
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float down = 1f - y / (n - 1f), half = .05f + .45f * down, d = Mathf.Abs(x / (n - 1f) - .5f) / half;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Smooth(Mathf.Clamp01(1f - d)) * (1f - down)));
                }
            return Own(owned, tex);
        }

        static Sprite Disc(OwnedObjects owned)
        {
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f) * 4f)));
            return Own(owned, tex);
        }

        static RectTransform Rect(string n, Transform parent)
        {
            var go = new GameObject(n, typeof(RectTransform)); go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }
        static void Fill(RectTransform r) { Anchor(r, 0f, 0f, 1f, 1f); }
        static void Anchor(RectTransform r, float x0, float y0, float x1, float y1)
        {
            r.anchorMin = new Vector2(x0, y0); r.anchorMax = new Vector2(x1, y1); r.offsetMin = r.offsetMax = Vector2.zero;
        }
        static Image AddImage(RectTransform r, Color c)
        {
            var i = r.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = false;
            return i;
        }

        Text Text(string value, Transform parent, float x0, float y0, float x1, float y1, int size, Color color, bool outline)
        {
            var r = Rect("Text", parent); Anchor(r, x0, y0, x1, y1);
            var text = r.gameObject.AddComponent<Text>();
            text.font = font; text.text = value; text.color = color; text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            text.fontSize = size; text.resizeTextForBestFit = true; text.resizeTextMinSize = 11; text.resizeTextMaxSize = size;
            if (outline)
            {
                float d = Mathf.Max(2f, size / 22f);
                var o = r.gameObject.AddComponent<Outline>(); o.effectColor = new Color(.03f, .05f, .14f, 1f); o.effectDistance = new Vector2(d, -d);
                var s = r.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0f, 0f, 0f, .6f); s.effectDistance = new Vector2(0f, -2f * d);
            }
            return text;
        }
    }
}
