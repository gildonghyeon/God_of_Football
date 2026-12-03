using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace MyFootballCareer
{
    // 깜짝 선물 화면 (도트 그림):
    //  어두운 화면에 금빛 조명 → 도트 선물 상자가 떨어져 통통 튀고, 반짝이가 맴돌며 상자가 점점 세게 흔들림
    //  → 뚜껑과 리본이 튀어 날아가며 빛이 터지고 빛줄기·꽃가루·별이 퍼짐 → "깜짝 선물!" → 선수 카드가 상자에서 하나씩 튀어나와 줄을 섬
    //  다 보거나 화면을 누르면 닫히고 then을 부름 (보상 알림창)
    public partial class CareerPrototypeUI
    {
        public struct GiftCard { public string name; public Position position; public int overall; }

        GameObject giftRoot;
        RectTransform giftBox, giftLid, giftBow, giftShadow, giftSpot, giftBurst, giftTitle, giftSub;
        CanvasGroup giftGroup;
        Text giftHint;
        readonly List<RectTransform> giftRays = new List<RectTransform>();
        readonly List<RectTransform> giftBits = new List<RectTransform>();   // 꽃가루·별
        readonly List<Vector2> bitVel = new List<Vector2>(); readonly List<float> bitSpin = new List<float>();
        readonly List<RectTransform> giftSparks = new List<RectTransform>();   // 열리기 전 상자 둘레 반짝이
        RectTransform[] giftCards;
        float giftT; bool giftOpened; Action giftThen;
        const float GiftOpenAt = 1.5f, GiftEnd = 4.8f, BoxY = -110f;
        static Sprite sBox, sLid, sBow, sGlow, sRay, sStar, sConf;

        public void ShowGiftOpening(GiftCard[] cards, Action then)
        {
            CloseGift(false);
            MakeGiftSprites();
            giftThen = then; giftT = 0f; giftOpened = false;
            giftRays.Clear(); giftBits.Clear(); bitVel.Clear(); bitSpin.Clear(); giftSparks.Clear();
            var root = NewRect("GiftOpening", safeRoot); Stretch(root); giftRoot = root.gameObject;
            root.gameObject.AddComponent<Image>().color = new Color(.02f, .025f, .05f, .94f);
            giftGroup = root.gameObject.AddComponent<CanvasGroup>();
            root.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (giftT > 0.6f) CloseGift(true); });   // 누르면 넘김

            giftSpot = SpriteBlock(root, "Spot", sGlow, new Color(1f, .78f, .35f, .0f), 900f, 900f); giftSpot.anchoredPosition = new Vector2(0f, BoxY + 40f);
            for (int i = 0; i < 14; i++)
            {
                var r = SpriteBlock(root, "Ray", sRay, new Color(1f, .86f, .45f, 0f), 70f, 760f);
                r.pivot = new Vector2(.5f, 0f); r.anchoredPosition = new Vector2(0f, BoxY + 40f);
                r.localRotation = Quaternion.Euler(0f, 0f, i * (360f / 14f));
                giftRays.Add(r);
            }
            giftShadow = SpriteBlock(root, "Shadow", sGlow, new Color(0f, 0f, 0f, .55f), 300f, 60f);
            giftBox = SpriteBlock(root, "Box", sBox, Color.white, 240f, 180f);
            giftLid = SpriteBlock(root, "Lid", sLid, Color.white, 276f, 72f);
            giftBow = SpriteBlock(giftLid, "Bow", sBow, Color.white, 180f, 102f); giftBow.anchoredPosition = new Vector2(0f, 64f);
            giftBurst = SpriteBlock(root, "Burst", sGlow, new Color(1f, 1f, .85f, 0f), 80f, 80f); giftBurst.anchoredPosition = new Vector2(0f, BoxY + 60f);
            for (int i = 0; i < 6; i++) { var s = SpriteBlock(root, "Spark", sStar, PixelTheme.Accent, 28f, 28f); giftSparks.Add(s); }

            // 꽃가루와 별
            Color[] cc = { PixelTheme.Accent, new Color(.45f, .78f, 1f), new Color(1f, .45f, .52f), new Color(.5f, .92f, .58f), Color.white, new Color(.78f, .55f, .95f) };
            var rng = new System.Random(7);
            for (int i = 0; i < 70; i++)
            {
                bool star = i % 5 == 0;
                var b = star ? SpriteBlock(root, "Star", sStar, i % 2 == 0 ? Color.white : PixelTheme.Accent, 26f, 26f)
                             : SpriteBlock(root, "Conf", sConf, cc[i % cc.Length], 14f, 22f);
                b.gameObject.SetActive(false);
                float ang = (float)(rng.NextDouble() * Math.PI * 2), sp = 420f + (float)rng.NextDouble() * 620f;
                bitVel.Add(new Vector2(Mathf.Cos(ang) * sp, Mathf.Abs(Mathf.Sin(ang)) * sp * 1.1f + 300f));
                bitSpin.Add((float)(rng.NextDouble() * 900 - 450));
                giftBits.Add(b);
            }

            // 제목과 부제
            var title = TextNode("깜짝 선물!", root, 72); title.alignment = TextAnchor.MiddleCenter; title.color = PixelTheme.Accent;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            var sh = title.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(.45f, .14f, .05f, 1f); sh.effectDistance = new Vector2(0f, -7f);
            var to = title.gameObject.AddComponent<Outline>(); to.effectColor = new Color(.18f, .06f, .02f, 1f); to.effectDistance = new Vector2(4f, -4f);
            giftTitle = title.rectTransform; giftTitle.anchorMin = giftTitle.anchorMax = new Vector2(.5f, .5f); giftTitle.sizeDelta = new Vector2(700f, 100f);
            giftTitle.anchoredPosition = new Vector2(0f, 420f); giftTitle.localScale = Vector3.zero;
            var sub = TextNode("은퇴 선수 " + cards.Length + "명이 도착했어요", root, 24); sub.alignment = TextAnchor.MiddleCenter; sub.color = Color.white;
            sub.horizontalOverflow = HorizontalWrapMode.Overflow; sub.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, .9f);
            giftSub = sub.rectTransform; giftSub.anchorMin = giftSub.anchorMax = new Vector2(.5f, .5f); giftSub.sizeDelta = new Vector2(600f, 40f);
            giftSub.anchoredPosition = new Vector2(0f, 352f); giftSub.localScale = Vector3.zero;

            // 선수 카드: 포지션 색 띠 + 포지션 + 이름 + 능력치
            giftCards = new RectTransform[cards.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                var c = cards[i];
                var role = c.position == Position.Forward ? SquadRole.FW : c.position == Position.Midfielder ? SquadRole.MF : c.position == Position.Defender ? SquadRole.DF : SquadRole.GK;
                Color rc = SquadDialog.RoleColor(role);
                var card = Block(root, "Card", PixelTheme.Accent, 430f, 54f);                         // 금색 테두리
                var fill = Block(card, "Fill", new Color(.07f, .10f, .17f, 1f), 424f, 48f);
                var strip = Block(fill, "Role", rc, 70f, 48f); strip.anchoredPosition = new Vector2(-177f, 0f);
                var rt = TextNode(role.ToString(), strip, 22); rt.alignment = TextAnchor.MiddleCenter; rt.color = Color.white; Stretch(rt.rectTransform);
                rt.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, .7f);
                var nt = TextNode(c.name, fill, 24); nt.alignment = TextAnchor.MiddleLeft; nt.color = Color.white;
                var nr = nt.rectTransform; nr.anchorMin = new Vector2(0f, 0f); nr.anchorMax = new Vector2(1f, 1f); nr.offsetMin = new Vector2(88f, 0f); nr.offsetMax = new Vector2(-96f, 0f);
                var ot = TextNode(c.overall.ToString(), fill, 30); ot.alignment = TextAnchor.MiddleRight; ot.color = PixelTheme.Accent;
                var or = ot.rectTransform; or.anchorMin = new Vector2(0f, 0f); or.anchorMax = new Vector2(1f, 1f); or.offsetMin = new Vector2(0f, 0f); or.offsetMax = new Vector2(-14f, 0f);
                ot.gameObject.AddComponent<Outline>().effectColor = new Color(.25f, .12f, 0f, 1f);
                card.localScale = Vector3.zero;
                giftCards[i] = card;
            }
            giftHint = TextNode("화면을 누르면 계속", root, 20); giftHint.alignment = TextAnchor.MiddleCenter; giftHint.color = new Color(1f, 1f, 1f, 0f);
            var hr = giftHint.rectTransform; hr.anchorMin = new Vector2(0f, 0f); hr.anchorMax = new Vector2(1f, 0f); hr.sizeDelta = new Vector2(0f, 40f); hr.anchoredPosition = new Vector2(0f, 70f);
            foreach (var g in root.GetComponentsInChildren<Graphic>()) if (g.gameObject != giftRoot) g.raycastTarget = false;
            giftLid.SetAsLastSibling(); giftBurst.SetAsLastSibling();
            foreach (var b in giftBits) b.SetAsLastSibling();
            foreach (var c in giftCards) c.SetAsLastSibling();
            giftTitle.SetAsLastSibling(); giftSub.SetAsLastSibling(); giftHint.rectTransform.SetAsLastSibling();
            root.SetAsLastSibling();
            TickGift(0f);
        }

        // 가운데 기준 색 사각형
        RectTransform Block(Transform parent, string name, Color c, float w, float h)
        {
            var r = NewRect(name, parent);
            r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.pivot = new Vector2(.5f, .5f);
            r.sizeDelta = new Vector2(w, h); r.anchoredPosition = Vector2.zero;
            r.gameObject.AddComponent<Image>().color = c;
            return r;
        }

        // 가운데 기준 그림
        RectTransform SpriteBlock(Transform parent, string name, Sprite s, Color c, float w, float h)
        {
            var r = Block(parent, name, c, w, h);
            r.GetComponent<Image>().sprite = s;
            return r;
        }

        static float EaseOutBack(float k) { k = Mathf.Clamp01(k); float c = 1.9f; return 1f + (c + 1f) * Mathf.Pow(k - 1f, 3f) + c * Mathf.Pow(k - 1f, 2f); }

        void TickGift(float dt)
        {
            if (giftRoot == null) return;
            giftT += dt;
            float t = giftT;
            giftGroup.alpha = Mathf.Clamp01(t / 0.2f);
            // 조명: 천천히 밝아지며 숨쉬듯
            giftSpot.GetComponent<Image>().color = new Color(1f, .78f, .35f, Mathf.Clamp01(t / 0.8f) * (.22f + .05f * Mathf.Sin(t * 3f)) + (giftOpened ? .12f : 0f));
            // 상자: 위에서 떨어져 통통 튀고, 점점 세게 흔들림 (열기 직전엔 위아래로도 들썩)
            float drop = Mathf.Clamp01(t / 0.45f);
            float bounce = drop < 1f ? (1f - drop) * (1f - drop) * 600f : Mathf.Abs(Mathf.Sin((t - 0.45f) * 13f)) * 34f * Mathf.Exp(-(t - 0.45f) * 5f);
            float build = Mathf.Clamp01((t - 0.6f) / (GiftOpenAt - 0.6f));
            float shake = !giftOpened && t > 0.6f ? Mathf.Sin(t * 48f) * Mathf.Lerp(1.5f, 9f, build * build) : 0f;
            float hop = !giftOpened && t > 0.6f ? Mathf.Max(0f, Mathf.Sin(t * 22f)) * 10f * build * build : 0f;
            float squash = !giftOpened && t > GiftOpenAt - 0.15f ? 0.9f : 1f;   // 열리기 직전 움찔
            giftBox.anchoredPosition = new Vector2(0f, BoxY + bounce + hop);
            giftBox.localRotation = Quaternion.Euler(0f, 0f, shake);
            giftBox.localScale = new Vector3(2f - squash, squash, 1f);
            float h = bounce + hop;
            giftShadow.anchoredPosition = new Vector2(0f, BoxY - 98f);
            giftShadow.localScale = Vector3.one * Mathf.Clamp(1f - h / 700f, .4f, 1f);
            // 반짝이: 열리기 전 상자 둘레를 돌며 깜빡임
            for (int i = 0; i < giftSparks.Count; i++)
            {
                var s = giftSparks[i];
                float a = t * 1.6f + i * Mathf.PI * 2f / giftSparks.Count;
                s.anchoredPosition = new Vector2(Mathf.Cos(a) * 190f, BoxY + 30f + Mathf.Sin(a) * 120f);
                float tw = Mathf.Abs(Mathf.Sin(t * 5f + i * 1.3f));
                s.localScale = Vector3.one * (0.4f + 0.8f * tw) * (giftOpened ? Mathf.Clamp01(1f - (t - GiftOpenAt) * 3f) : Mathf.Clamp01((t - 0.5f) * 3f));
            }
            if (!giftOpened && t >= GiftOpenAt)
            {
                giftOpened = true;
                SoundFx.Play(Sfx.Trophy);
                foreach (var b in giftBits) { b.gameObject.SetActive(true); b.anchoredPosition = new Vector2(0f, BoxY + 70f); }
            }
            if (!giftOpened)
            {
                giftLid.anchoredPosition = new Vector2(0f, BoxY + bounce + hop + 112f * squash);
                giftLid.localRotation = Quaternion.Euler(0f, 0f, shake * 1.3f);
                return;
            }
            float o = t - GiftOpenAt;
            // 뚜껑(리본째)이 튀어 올라 돌며 화면 밖으로
            giftLid.anchoredPosition = new Vector2(o * 340f, BoxY + 112f + o * 1150f - o * o * 1300f);
            giftLid.localRotation = Quaternion.Euler(0f, 0f, -o * 320f);
            // 빛: 번쩍 커졌다가 사그라들고, 빛줄기는 천천히 돌며 은은하게 남음
            float flash = Mathf.Clamp01(1f - o / 0.7f);
            giftBurst.sizeDelta = Vector2.one * Mathf.Lerp(80f, 1700f, Mathf.Clamp01(o / 0.35f));
            giftBurst.GetComponent<Image>().color = new Color(1f, 1f, .85f, .95f * flash);
            for (int i = 0; i < giftRays.Count; i++)
            {
                giftRays[i].localRotation = Quaternion.Euler(0f, 0f, i * (360f / giftRays.Count) + o * 18f);
                float len = Mathf.Lerp(0.2f, 1f, Mathf.Clamp01(o / 0.4f));
                giftRays[i].localScale = new Vector3(1f, len, 1f);
                giftRays[i].GetComponent<Image>().color = new Color(1f, .86f, .45f, Mathf.Clamp01(o / 0.3f) * (.32f + .08f * Mathf.Sin(t * 2f + i)));
            }
            for (int i = 0; i < giftBits.Count; i++)
            {
                var v = bitVel[i]; v.y -= 1100f * dt; v.x *= 1f - 0.9f * dt; bitVel[i] = v;
                giftBits[i].anchoredPosition += v * dt;
                giftBits[i].localRotation = Quaternion.Euler(0f, 0f, bitSpin[i] * o);
                if (giftBits[i].name == "Conf") giftBits[i].localScale = new Vector3(1f, .35f + .65f * Mathf.Abs(Mathf.Sin(o * 7f + i)), 1f);   // 팔랑팔랑
            }
            // 제목·부제가 통 튀며 등장
            giftTitle.localScale = Vector3.one * EaseOutBack((o - 0.12f) / 0.35f) * (o < 0.12f ? 0f : 1f);
            giftTitle.anchoredPosition = new Vector2(0f, 420f + Mathf.Sin(t * 2.4f) * 6f);
            giftSub.localScale = Vector3.one * (o < 0.4f ? 0f : EaseOutBack((o - 0.4f) / 0.3f));
            // 선수 카드: 상자에서 튀어 올라 포물선을 그리며 자기 줄로 (조금씩 차례로)
            for (int i = 0; i < giftCards.Length; i++)
            {
                float k = Mathf.Clamp01((o - 0.55f - i * 0.17f) / 0.38f);
                var target = new Vector2(0f, 270f - i * 64f);
                var start = new Vector2(0f, BoxY + 60f);
                var p = Vector2.Lerp(start, target, 1f - (1f - k) * (1f - k));
                p.y += Mathf.Sin(k * Mathf.PI) * 90f;
                giftCards[i].anchoredPosition = p;
                giftCards[i].localScale = Vector3.one * (k <= 0f ? 0f : EaseOutBack(k));
                giftCards[i].localRotation = Quaternion.Euler(0f, 0f, (1f - k) * (i % 2 == 0 ? 18f : -18f));
            }
            // 상자는 카드가 다 나오면 살짝 가라앉음
            float sink = Mathf.Clamp01((o - 1.6f) / 0.5f);
            giftBox.anchoredPosition = new Vector2(0f, BoxY - sink * 30f);
            giftHint.color = new Color(1f, 1f, 1f, o > 2f ? .55f + .35f * Mathf.Sin(t * 4f) : 0f);
            if (t >= GiftEnd) CloseGift(true);
        }

        void CloseGift(bool next)
        {
            if (giftRoot != null) Destroy(giftRoot);
            giftRoot = null;
            var then = giftThen; giftThen = null;
            if (next && then != null) then();
        }

        // ---------- 도트 그림 (코드로 한 번 그려 둠) ----------
        static void MakeGiftSprites()
        {
            if (sBox != null) return;
            Color ol = new Color32(42, 10, 20, 255), red = new Color32(214, 52, 64, 255), redHi = new Color32(240, 92, 98, 255), redLo = new Color32(160, 30, 46, 255);
            Color gold = new Color32(250, 204, 72, 255), goldHi = new Color32(255, 236, 150, 255), goldLo = new Color32(200, 140, 30, 255);
            // 상자 몸통 40x30
            sBox = Pixel(40, 30, (x, y, w, h) =>
            {
                if (x == 0 || x == w - 1 || y == 0 || y == h - 1) return ol;
                bool rib = x >= 17 && x <= 22;
                if (rib) return x == 17 ? goldHi : x == 22 ? goldLo : gold;
                if (y >= h - 3) return redLo;                   // 위쪽 그늘 (뚜껑 밑)
                if (x <= 2) return redHi;                       // 왼쪽 빛
                if (x >= w - 4 || y <= 2) return redLo;         // 오른쪽·아래 그늘
                if ((x * 7 + y * 13) % 29 == 0 && y > 4 && y < h - 4) return redHi;   // 반짝 무늬
                return red;
            });
            // 뚜껑 46x12
            sLid = Pixel(46, 12, (x, y, w, h) =>
            {
                if (x == 0 || x == w - 1 || y == 0 || y == h - 1) return ol;
                bool rib = x >= 20 && x <= 25;
                if (rib) return x == 20 ? goldHi : x == 25 ? goldLo : gold;
                if (y >= h - 3) return redHi;
                if (y <= 2) return redLo;
                return red;
            });
            // 리본 매듭 30x17: 두 고리(가운데가 빈 고리), 매듭, 아래로 늘어진 끈
            Func<int, int, bool> inBow = (x, y) =>
            {
                bool knot = Mathf.Abs(x - 14.5f) <= 2.5f && y >= 3 && y <= 10;
                float lx = (x - 7.5f) / 7f, rx = (x - 21.5f) / 7f, ly = (y - 9.5f) / 6.3f;
                bool loopL = lx * lx + ly * ly <= 1f && x < 13, loopR = rx * rx + ly * ly <= 1f && x > 16;
                bool holeL = (lx * 2.6f) * (lx * 2.6f) + (ly * 2.6f) * (ly * 2.6f) <= 1f, holeR = (rx * 2.6f) * (rx * 2.6f) + (ly * 2.6f) * (ly * 2.6f) <= 1f;
                bool tails = y <= 3 && (Mathf.Abs(x - 12 + (3 - y)) <= 1.2f || Mathf.Abs(x - 17 - (3 - y)) <= 1.2f);
                return knot || (loopL && !holeL) || (loopR && !holeR) || tails;
            };
            sBow = Pixel(30, 17, (x, y, w, h) =>
            {
                if (!inBow(x, y)) return Color.clear;
                if (x == 0 || y == 0 || x == w - 1 || y == h - 1 || !inBow(x - 1, y) || !inBow(x + 1, y) || !inBow(x, y - 1) || !inBow(x, y + 1)) return ol;
                if (Mathf.Abs(x - 14.5f) <= 2.5f && y >= 3 && y <= 10) return y <= 5 ? goldLo : gold;
                return y >= 11 ? goldHi : y <= 6 ? goldLo : gold;
            });
            // 별 9x9
            sStar = Pixel(9, 9, (x, y, w, h) =>
            {
                int dx = Mathf.Abs(x - 4), dy = Mathf.Abs(y - 4);
                if (dx == 0 && dy <= 4 || dy == 0 && dx <= 4) return dx + dy <= 1 ? Color.white : new Color(1f, 1f, 1f, dx + dy <= 2 ? 1f : .75f);
                if (dx == 1 && dy == 1) return new Color(1f, 1f, 1f, .8f);
                return Color.clear;
            });
            // 꽃가루 3x4 (흰색, 색은 Image에서)
            sConf = Pixel(3, 4, (x, y, w, h) => x == 2 ? new Color(.75f, .75f, .75f, 1f) : Color.white);
            // 부드러운 빛 (둥글게 퍼짐)
            sGlow = Smooth(64, 64, (u, v) => { float d = Mathf.Sqrt(u * u + v * v); return new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d)); });
            // 빛줄기 (아래가 밝고 끝으로 갈수록, 옆으로 갈수록 흐려짐)
            sRay = Smooth(16, 128, (u, v) => new Color(1f, 1f, 1f, Mathf.Clamp01(1f - Mathf.Abs(u)) * Mathf.Clamp01(1f - (v + 1f) / 2f)));
        }

        static Sprite Pixel(int w, int h, Func<int, int, int, int, Color> f)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) tex.SetPixel(x, y, f(x, y, w, h));
            tex.Apply(false, true);
            return UnityEngine.Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100f);
        }

        // u, v: -1~1 (가운데 0)
        static Sprite Smooth(int w, int h, Func<float, float, Color> f)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) tex.SetPixel(x, y, f((x + .5f) / w * 2f - 1f, (y + .5f) / h * 2f - 1f));
            tex.Apply(false, true);
            return UnityEngine.Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100f);
        }
    }
}
