using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace MyFootballCareer
{
    // 픽셀 버튼의 그림자 띠·윗빛을 채움 색에 맞추고, 누르면 버튼이 내려앉게 합니다.
    // 채움 색은 여러 곳에서 상태에 따라 바꾸므로(살 수 있음/없음 등) 매 프레임 바뀌었는지 봅니다.
    public class PixelButtonSkin : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        Image fill, shade;
        RectTransform fillRect, shadeRect;
        Text label;
        Selectable selectable;
        Color lastFill = new Color(-1f, 0f, 0f, 0f), autoText;
        bool pressed, labelChecked;
        int usable = -1;     // 지난번 누를 수 있었는지 (-1: 아직 모름)
        CanvasGroup group;   // 누를 수 없으면 버튼 전체를 흐리게

        public void Init(Image fillImage, Image shadeImage, RectTransform fillR, RectTransform shadeR)
        {
            fill = fillImage; shade = shadeImage; fillRect = fillR; shadeRect = shadeR;
            Place();
            Sync();
        }

        void LateUpdate()
        {
            if (!labelChecked) { labelChecked = true; Sync(); }   // 글자는 버튼을 만든 뒤에 붙으므로 한 번 더
            if (fill != null && fill.color != lastFill) Sync();
            // 누를 수 없는 버튼: 채움만 반투명해지면 뒤의 밝은 테두리가 비쳐 오히려 밝아 보이므로, 색 변화 없이 버튼 전체를 흐리게
            int now = Usable() ? 1 : 0;
            if (now != usable)
            {
                if (usable < 0 && selectable is Button b) { var c = b.colors; c.disabledColor = Color.white; b.colors = c; }
                usable = now;
                if (group == null) { group = GetComponent<CanvasGroup>(); if (group == null) group = gameObject.AddComponent<CanvasGroup>(); }
                group.alpha = now == 1 ? 1f : .4f;
            }
        }

        void Sync()
        {
            if (fill == null) return;
            lastFill = fill.color;
            shade.color = new Color(fill.color.r * .45f, fill.color.g * .45f, fill.color.b * .45f, fill.color.a);
            if (label == null) label = fill.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                // 글자색을 따로 정하지 않았으면(흰 글자 / 어두운 글자) 바탕 밝기에 맞춤
                var want = PixelTheme.IsLight(fill.color) ? PixelTheme.TextDark : PixelTheme.Text;
                if (label.color == PixelTheme.Text || label.color == PixelTheme.TextDark || label.color == autoText) label.color = want;
                autoText = want;
            }
        }

        void Place()
        {
            float b = PixelUI.Bevel, down = pressed ? b - 1f : 0f;
            fillRect.offsetMin = new Vector2(PixelUI.Border, PixelUI.Border + b - down);
            fillRect.offsetMax = new Vector2(-PixelUI.Border, -PixelUI.Border - down);
            shadeRect.offsetMin = new Vector2(PixelUI.Border, PixelUI.Border);
            shadeRect.offsetMax = new Vector2(-PixelUI.Border, PixelUI.Border + b - down);
        }

        bool Usable()
        {
            if (selectable == null) selectable = GetComponent<Selectable>();
            return selectable == null || selectable.IsInteractable();
        }

        public void OnPointerDown(PointerEventData e) { if (!Usable()) return; pressed = true; Place(); }
        public void OnPointerUp(PointerEventData e) { if (!pressed) return; pressed = false; Place(); }
        public void OnPointerExit(PointerEventData e) { if (!pressed) return; pressed = false; Place(); }
    }
}
