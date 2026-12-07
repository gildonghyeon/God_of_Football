using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace MyFootballCareer
{
    // 모든 화면이 함께 쓰는 UI 부품 (칸·글자·버튼 겉모양·아이콘·탭).
    // 화면마다 따로 만들던 도우미를 여기로 모았습니다. 모양을 바꿀 때는 여기와 PixelTheme만 고치면 됩니다.
    public static class PixelUI
    {
        // ---------- 기본 ----------
        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

        public static void Anchor(RectTransform r, float x0, float y0, float x1, float y1)
        {
            r.anchorMin = new Vector2(x0, y0); r.anchorMax = new Vector2(x1, y1); r.offsetMin = r.offsetMax = Vector2.zero;
        }

        // 세로로 쌓는 칸 안에서 높이를 차지하는 빈 줄
        public static RectTransform Block(Transform parent, float height)
        {
            var r = NewRect("Block", parent);
            var le = r.gameObject.AddComponent<LayoutElement>(); le.minHeight = height; le.preferredHeight = height;
            return r;
        }

        // 비율 위치에 놓는 색 칸 (누를 수 없음)
        public static Image Img(Transform parent, Color c, float x0, float y0, float x1, float y1)
        {
            var r = NewRect("Image", parent);
            Anchor(r, x0, y0, x1, y1);
            var img = r.gameObject.AddComponent<Image>(); img.color = c; img.raycastTarget = false;
            return img;
        }

        // 비율 위치에 놓는 글자
        public static Text Label(Transform parent, Font font, string value, int size, Color color, float x0, float y0, float x1, float y1, TextAnchor align)
        {
            var r = NewRect("Text", parent);
            Anchor(r, x0, y0, x1, y1);
            var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.text = value ?? ""; t.color = color; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        // 칸보다 긴 글자는 칸에 맞게 작아지게 (팀 이름 등)
        public static Text Fit(Text t, int min)
        {
            t.resizeTextForBestFit = true; t.resizeTextMinSize = min; t.resizeTextMaxSize = t.fontSize;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        // 비스듬한 칸 (PixelSlant). 비율 위치에 놓고, 모양은 돌려받은 칸의 Parallelogram/RightCut으로 정합니다.
        public static PixelSlant Slant(Transform parent, Color c, float x0, float y0, float x1, float y1)
        {
            var r = NewRect("Slant", parent);
            Anchor(r, x0, y0, x1, y1);
            r.gameObject.AddComponent<CanvasRenderer>();   // 직접 만든 그래픽은 그리는 부품을 먼저 붙여야 함
            var s = r.gameObject.AddComponent<PixelSlant>(); s.color = c; s.raycastTarget = false;
            return s;
        }

        // ---------- 칸 ----------
        public const float Border = 2f;   // 검은 외곽선 두께

        // 검은 외곽선 + 안쪽 색 칸. 안쪽(내용을 넣을 곳)을 돌려줍니다. 바깥 틀 이름은 name, 안쪽은 "Inner"
        public static RectTransform Frame(Transform parent, string name, Color fill)
        {
            var edge = NewRect(name, parent);
            edge.gameObject.AddComponent<Image>().color = PixelTheme.Outline;
            var inner = NewRect("Inner", edge);
            Stretch(inner); inner.offsetMin = new Vector2(Border, Border); inner.offsetMax = new Vector2(-Border, -Border);
            inner.gameObject.AddComponent<Image>().color = fill;
            return inner;
        }

        // 중계 화면식 제목 태그: [오른쪽이 사선인 노란 칸] ──── 줄. 칸(세로 쌓기) 안에 한 줄을 차지합니다.
        public static RectTransform TitleTag(Transform parent, Font font, string title, int size, float height)
        {
            var row = NewRect("Title", parent);
            var le = row.gameObject.AddComponent<LayoutElement>(); le.minHeight = height; le.preferredHeight = height;
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 0; h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;

            var tag = NewRect("Tag", row);
            tag.gameObject.AddComponent<CanvasRenderer>();   // 직접 만든 그래픽은 그리는 부품을 먼저 붙여야 함
            var tagShape = tag.gameObject.AddComponent<PixelSlant>(); tagShape.color = PixelTheme.Accent; tagShape.raycastTarget = false; tagShape.RightCut(Mathf.Round(height * .3f));
            var tl = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
            tl.padding = new RectOffset(12, 12 + Mathf.RoundToInt(height * .3f), 0, 0); tl.childAlignment = TextAnchor.MiddleLeft;
            tl.childControlWidth = true; tl.childControlHeight = true; tl.childForceExpandWidth = false; tl.childForceExpandHeight = true;
            var tagLe = tag.gameObject.AddComponent<LayoutElement>(); tagLe.preferredHeight = height - 6; tagLe.minHeight = height - 6;
            var t = NewRect("Text", tag).gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.text = title; t.color = PixelTheme.TextDark; t.alignment = TextAnchor.MiddleLeft; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;


            var gap = NewRect("Gap", row); var gapLe = gap.gameObject.AddComponent<LayoutElement>(); gapLe.preferredWidth = 10; gapLe.minWidth = 10;
            var line = NewRect("Line", row);
            line.gameObject.AddComponent<Image>().color = PixelTheme.PanelEdge;
            var lineLe = line.gameObject.AddComponent<LayoutElement>(); lineLe.flexibleWidth = 1; lineLe.preferredHeight = 2; lineLe.minHeight = 2;
            return row;
        }

        // ---------- 버튼 겉모양 ----------
        public const float Bevel = 5f;    // 버튼 아래 그림자 띠 두께 (누르면 내려앉음)

        // outer(Button이 붙은 칸) 안에 채움·그림자 띠·윗빛을 만듭니다. 채움(Fill)은 항상 첫 번째 자식입니다.
        // rim: 외곽선 안쪽의 얇은 빛 테두리 색. 돌려준 Image(채움)를 Button.targetGraphic으로 씁니다.
        public static Image SkinButton(RectTransform outer, Color fill, Color rim)
        {
            var edge = outer.gameObject.AddComponent<Image>(); edge.color = rim;
            var line = outer.gameObject.AddComponent<Outline>();   // 바깥 검은 외곽선
            line.effectColor = PixelTheme.Outline; line.effectDistance = new Vector2(Border, -Border); line.useGraphicAlpha = true;
            var inner = NewRect("Fill", outer);
            Stretch(inner);
            var fillImage = inner.gameObject.AddComponent<Image>(); fillImage.color = fill;
            var shade = NewRect("Shade", outer);
            shade.anchorMin = new Vector2(0, 0); shade.anchorMax = new Vector2(1, 0); shade.pivot = new Vector2(.5f, 0);
            var shadeImage = shade.gameObject.AddComponent<Image>(); shadeImage.raycastTarget = false;
            var shine = NewRect("Shine", inner);
            shine.anchorMin = new Vector2(0, 1); shine.anchorMax = new Vector2(1, 1); shine.pivot = new Vector2(.5f, 1);
            shine.offsetMin = new Vector2(0, -2); shine.offsetMax = Vector2.zero;
            var shineImage = shine.gameObject.AddComponent<Image>(); shineImage.color = new Color(1f, 1f, 1f, .22f); shineImage.raycastTarget = false;
            var skin = outer.gameObject.AddComponent<PixelButtonSkin>();
            skin.Init(fillImage, shadeImage, inner, shade);
            return fillImage;
        }

        // ---------- 아이콘 ----------
        // 16x16 도트 아이콘. '#'이 칠하는 칸입니다. 흰색으로 만들고 Image.color로 물들입니다.
        static readonly Dictionary<string, string[]> IconMasks = new Dictionary<string, string[]>
        {
            { "home", new[] {
                "................", ".......##.......", "......####......", ".....######.....",
                "....########....", "...##########...", "..############..", ".##############.",
                "...##########...", "...##########...", "...####..####...", "...####..####...",
                "...####..####...", "...####..####...", "...####..####...", "................" } },
            { "ball", new[] {
                "................", ".....######.....", "...##########...", "..####....####..",
                "..###......###..", ".####......####.", ".###...##...###.", ".###..####..###.",
                ".###..####..###.", ".###...##...###.", ".####......####.", "..###......###..",
                "..####....####..", "...##########...", ".....######.....", "................" } },
            { "mission", new[] {
                "................", ".##############.", ".##############.", ".##..........##.",
                ".##.........###.", ".##........####.", ".##.##....####..", ".##.###..####...",
                ".##..######.....", ".##...####...##.", ".##....##....##.", ".##..........##.",
                ".##############.", ".##############.", "................", "................" } },
            { "trophy", new[] {
                "................", "..############..", "##.##########.##", "##.##########.##",
                "##.##########.##", ".#.##########.#.", "..#.########.#..", "....########....",
                ".....######.....", "......####......", ".......##.......", ".......##.......",
                ".....######.....", "....########....", "....########....", "................" } },
            { "gear", new[] {
                "................", "......####......", "..##..####..##..", "..############..",
                "...##########...", "..####....####..", "######....######", "#####......#####",
                "#####......#####", "######....######", "..####....####..", "...##########...",
                "..############..", "..##..####..##..", "......####......", "................" } },
            { "team", new[] {
                "................", "....##....##....", "...####..####...", "..############..",
                ".##############.", ".##############.", "..############..", "...##########...",
                "...##########...", "...##########...", "...##########...", "...##########...",
                "...##########...", "...##########...", "................", "................" } },
            { "lock", new[] {
                "................", ".....######.....", "....########....", "...###....###...",
                "...##......##...", "...##......##...", "...##......##...", "..############..",
                "..############..", "..#####..#####..", "..#####..#####..", "..######.#####..",
                "..############..", "..############..", "................", "................" } },
            { "online", new[] {
                "................", ".....######.....", "...##########...", "..###..##..###..",
                ".###...##...###.", ".##############.", ".##....##....##.", ".##....##....##.",
                ".##....##....##.", ".##############.", ".###...##...###.", "..###..##..###..",
                "...##########...", ".....######.....", "................", "................" } },
        };
        static readonly Dictionary<string, Sprite> iconCache = new Dictionary<string, Sprite>();

        // 금색 카드 바탕의 빗금 (/ 방향, 흰색 반투명). Image.Type.Tiled로 깔아 씁니다.
        static Sprite stripes;
        public static Sprite Stripes()
        {
            if (stripes != null) return stripes;
            const int n = 36, band = 14;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var clear = new Color(1f, 1f, 1f, 0f); var white = new Color(1f, 1f, 1f, .22f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    tex.SetPixel(x, y, ((x - y) % n + n) % n < band ? white : clear);
            tex.Apply();
            stripes = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
            return stripes;
        }

        public static Sprite Icon(string key)
        {
            if (key == null) return null;
            if (iconCache.TryGetValue(key, out var s) && s != null) return s;
            if (!IconMasks.TryGetValue(key, out var mask)) return null;
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[256];
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                    px[(15 - y) * 16 + x] = mask[y][x] == '#' ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            tex.SetPixels32(px); tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(.5f, .5f), 16f);
            iconCache[key] = s;
            return s;
        }

        // ---------- 아래 탭 ----------
        // 흰 탭 막대의 탭 하나: 아이콘 + 이름. 고른 탭은 남색 칸에 노란 글자, 위에 노란 줄
        public class Tab
        {
            public Button button;
            public Image fill, icon, mark;
            public Text label;
            bool on, alert;
            public void Set(bool value)
            {
                on = value;
                fill.color = on ? PixelTheme.Background : new Color(0, 0, 0, 0);
                var c = on ? PixelTheme.Accent : alert ? PixelTheme.Live : PixelTheme.TextDark;
                label.color = c; if (icon != null) icon.color = c;
                mark.enabled = on;
            }
            // 받을 보상이 있을 때 등: 고르지 않은 탭도 빨간 글자로 알림
            public void SetAlert(bool value) { alert = value; Set(on); }
        }

        public static Tab MakeTab(Transform bar, Font font, string name, string iconKey, System.Action act)
        {
            var tab = new Tab();
            var r = NewRect("Tab", bar);
            tab.fill = r.gameObject.AddComponent<Image>();
            tab.button = r.gameObject.AddComponent<Button>(); tab.button.targetGraphic = tab.fill;
            var colors = tab.button.colors; colors.pressedColor = new Color(.75f, .75f, .75f, 1f); colors.fadeDuration = .05f; tab.button.colors = colors;
            tab.button.onClick.AddListener(() => { SoundFx.Play(Sfx.Click); act(); });
            var sprite = Icon(iconKey);
            if (sprite != null)
            {
                var ir = NewRect("Icon", r);
                ir.anchorMin = ir.anchorMax = new Vector2(.5f, .5f); ir.pivot = new Vector2(.5f, .5f);
                ir.sizeDelta = new Vector2(32, 32); ir.anchoredPosition = new Vector2(0, 14);
                tab.icon = ir.gameObject.AddComponent<Image>(); tab.icon.sprite = sprite; tab.icon.raycastTarget = false;
            }
            tab.label = Label(r, font, name, 20, PixelTheme.TextDark, 0f, 0f, 1f, sprite != null ? .42f : 1f, TextAnchor.MiddleCenter);
            if (sprite != null) tab.label.rectTransform.offsetMin = new Vector2(0, 6);
            var mark = NewRect("Mark", r);
            mark.anchorMin = new Vector2(0, 1); mark.anchorMax = new Vector2(1, 1); mark.pivot = new Vector2(.5f, 1);
            mark.offsetMin = new Vector2(0, -6); mark.offsetMax = Vector2.zero;
            tab.mark = mark.gameObject.AddComponent<Image>(); tab.mark.color = PixelTheme.Accent; tab.mark.raycastTarget = false;
            tab.Set(false);
            return tab;
        }

        // 흰 탭 막대 바탕 (위에 검은 줄). 탭은 가로로 고르게 놓입니다.
        public static RectTransform TabBar(Transform parent, string name, float height)
        {
            var bar = NewRect(name, parent);
            bar.anchorMin = new Vector2(0, 0); bar.anchorMax = new Vector2(1, 0); bar.pivot = new Vector2(.5f, 0);
            bar.offsetMin = Vector2.zero; bar.offsetMax = new Vector2(0, height);
            bar.gameObject.AddComponent<Image>().color = PixelTheme.TabBar;
            var top = NewRect("TopLine", bar);
            top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1); top.pivot = new Vector2(.5f, 0);
            top.offsetMin = Vector2.zero; top.offsetMax = new Vector2(0, 3);
            top.gameObject.AddComponent<Image>().color = PixelTheme.Outline;
            top.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0); layout.spacing = 0;
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = true;
            return bar;
        }
    }
}
