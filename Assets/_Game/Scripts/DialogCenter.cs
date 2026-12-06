using UnityEngine;
using UnityEngine.UI;
namespace MyFootballCareer
{
    // 팝업 내용이 화면보다 짧으면 가운데에 두고 스크롤을 끄고, 길면 맨 위부터 스크롤할 수 있게 합니다.
    // 길어서 스크롤해야 하는 창에 '닫기' 버튼이 있으면, 그 버튼을 창 아래에 고정해 두고 내용만 스크롤합니다.
    public class DialogCenter : MonoBehaviour
    {
        ScrollRect scroll;
        RectTransform view, content;
        CanvasGroup group, footGroup;
        bool wasFit = true;
        int frames, showAt = 2;

        static readonly string[] CloseLabels = { "닫기", "◀ 뒤로" };   // 창을 닫거나 앞 창으로 돌아가는 버튼
        const float FootPad = 10f, Edge = 4f;

        public void Init(ScrollRect s, RectTransform v, RectTransform c)
        {
            scroll = s; view = v; content = c;
            group = c.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;   // 첫 배치가 끝날 때까지 숨겨 위치가 튀어 보이지 않게
        }

        void LateUpdate()
        {
            if (scroll == null) return;
            if (frames < showAt)
            {
                ++frames;
                if (frames == 2 && PinClose()) showAt = 3;   // 첫 배치가 끝난 뒤: 닫기 버튼을 아래에 고정했으면 한 번 더 배치한 뒤 보여 줌
                if (frames == showAt) { group.alpha = 1f; if (footGroup != null) footGroup.alpha = 1f; }
            }
            float vh = view.rect.height, ch = content.rect.height;
            bool fits = ch <= vh;
            scroll.vertical = !fits;
            if (fits) content.anchoredPosition = new Vector2(0f, -(vh - ch) * 0.5f);
            else if (wasFit) { content.anchoredPosition = Vector2.zero; scroll.velocity = Vector2.zero; }
            wasFit = fits;
        }

        // 스크롤해야 하는 창이면 마지막 닫기(또는 뒤로) 버튼을 창 아래 고정 칸으로 옮김. 옮겼으면 true
        bool PinClose()
        {
            float vh = view.rect.height, ch = content.rect.height;
            if (vh <= 0f || ch <= vh) return false;   // 다 보이면 그대로
            Button close = null;
            foreach (var b in content.GetComponentsInChildren<Button>(true))
            {
                var t = b.GetComponentInChildren<Text>();
                if (t != null && System.Array.IndexOf(CloseLabels, t.text) >= 0) close = b;
            }
            if (close == null) return false;
            var cr = (RectTransform)close.transform;
            float h = cr.rect.height > 0f ? cr.rect.height : 64f;
            float footH = h + FootPad * 2f + Edge * 2f;
            if (ch - h - 12f <= vh - footH) return false;   // 버튼을 빼면 다 보이는 창이면 그대로 (내용과 버튼이 떨어져 보이지 않게)

            float bottom = view.offsetMin.y;
            var foot = Footer((RectTransform)view.parent, close, bottom);
            footGroup = foot.gameObject.AddComponent<CanvasGroup>(); footGroup.alpha = 0f;
            view.offsetMin = new Vector2(view.offsetMin.x, bottom + foot.rect.height);   // 스크롤 칸은 고정 칸 위까지
            return true;
        }

        public const float Bottom = 24f;   // 팝업 창 아래 여백 (고정 칸도 이만큼 띄움)
        public static float FooterHeight(float buttonHeight) { return buttonHeight + FootPad * 2f + Edge * 2f; }

        // 창 아래 고정 칸 (팝업과 나만의 팀 팀 정보가 같은 모양을 씀): 폭은 팝업 창과 같고 바닥에서 bottom만큼 띄움. 버튼을 그 안에 꽉 채움
        public static RectTransform Footer(RectTransform root, Button button, float bottom)
        {
            var br = (RectTransform)button.transform;
            float h = br.rect.height > 0f ? br.rect.height : 64f;
            var le = button.GetComponent<LayoutElement>();
            if (le != null) { if (le.preferredHeight > 0f) h = le.preferredHeight; le.ignoreLayout = true; }
            float footH = FooterHeight(h);
            var foot = new GameObject("CloseFooter", typeof(RectTransform)).GetComponent<RectTransform>();
            foot.SetParent(root, false);
            foot.anchorMin = new Vector2(.06f, 0f); foot.anchorMax = new Vector2(.94f, 0f); foot.pivot = new Vector2(.5f, 0f);
            foot.offsetMin = new Vector2(0f, bottom); foot.offsetMax = new Vector2(0f, bottom + footH);
            foot.gameObject.AddComponent<Image>().color = PixelTheme.PanelEdge;
            var fill = new GameObject("Fill", typeof(RectTransform)).GetComponent<RectTransform>();
            fill.SetParent(foot, false);
            fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.offsetMin = new Vector2(Edge, Edge); fill.offsetMax = new Vector2(-Edge, -Edge);
            fill.gameObject.AddComponent<Image>().color = PixelTheme.Panel;
            br.SetParent(fill, false);
            br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.pivot = new Vector2(.5f, .5f);
            br.offsetMin = new Vector2(16f, FootPad); br.offsetMax = new Vector2(-16f, -FootPad);
            return foot;
        }
    }
}
