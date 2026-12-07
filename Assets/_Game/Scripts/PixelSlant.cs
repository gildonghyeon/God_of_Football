using UnityEngine;
using UnityEngine.UI;
namespace MyFootballCareer
{
    // 비스듬한 변이 있는 색 칸 (중계 화면 태그의 사선, VS판·점수판의 평행사변형).
    // 네 귀퉁이에서 안쪽으로 들어가는 거리(픽셀)로 모양을 정하고, 사선은 매끈한 한 줄로 그립니다.
    // 예) 오른쪽 아래만 14 → 오른쪽 변이 사선인 태그
    [RequireComponent(typeof(CanvasRenderer))]
    public class PixelSlant : MaskableGraphic
    {
        public float topLeft, topRight, bottomLeft, bottomRight;

        // 평행사변형 (왼쪽 위·오른쪽 아래가 들어감: / 방향으로 기운 칸)
        public void Parallelogram(float slant) { topLeft = slant; bottomRight = slant; topRight = 0f; bottomLeft = 0f; SetVerticesDirty(); }
        // 오른쪽 변만 사선 (아래쪽이 들어감)
        public void RightCut(float slant) { bottomRight = slant; topLeft = topRight = bottomLeft = 0f; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            if (r.width <= 0f || r.height <= 0f) return;
            vh.AddVert(new Vector3(r.xMin + bottomLeft, r.yMin), color, Vector2.zero);
            vh.AddVert(new Vector3(r.xMin + topLeft, r.yMax), color, Vector2.zero);
            vh.AddVert(new Vector3(r.xMax - topRight, r.yMax), color, Vector2.zero);
            vh.AddVert(new Vector3(r.xMax - bottomRight, r.yMin), color, Vector2.zero);
            vh.AddTriangle(0, 1, 2); vh.AddTriangle(2, 3, 0);
        }
    }
}
