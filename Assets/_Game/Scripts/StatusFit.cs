using UnityEngine;
using UnityEngine.UI;
namespace MyFootballCareer
{
    // 알림 글 칸: 글이 없으면 자리를 차지하지 않고(빈 칸이 생기지 않게), 글이 생기면 정해진 높이로 나타남
    public class StatusFit : MonoBehaviour
    {
        Text text; LayoutElement le;

        public void Init(Text t) { text = t; le = GetComponent<LayoutElement>(); Apply(); }

        void LateUpdate() { Apply(); }

        void Apply()
        {
            if (text == null || le == null) return;
            bool empty = string.IsNullOrEmpty(text.text);
            if (le.ignoreLayout == empty) return;
            le.ignoreLayout = empty;
            text.enabled = !empty;
            if (transform.parent != null) LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform.parent);
        }
    }
}
