using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class SnowBuildRing : MaskableGraphic
{
    [SerializeField, Min(6)] private int dashCount = 28;
    [SerializeField, Range(0.1f, 0.9f)] private float dashLength = 0.55f;
    [SerializeField, Min(0.01f)] private float width = 0.055f;

    public void SetRadius(float radius)
    {
        float scale = Mathf.Max(0.001f, Mathf.Abs(rectTransform.lossyScale.x));
        rectTransform.sizeDelta = Vector2.one * (2f * radius / scale);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float outer = rectTransform.rect.width * 0.5f;
        float scale = Mathf.Max(0.001f, Mathf.Abs(rectTransform.lossyScale.x));
        float inner = Mathf.Max(0f, outer - width / scale);
        float step = Mathf.PI * 2f / dashCount;

        for (int i = 0; i < dashCount; i++)
        {
            float start = step * i;
            float end = start + step * dashLength;
            Vector2 a = new Vector2(Mathf.Cos(start), Mathf.Sin(start));
            Vector2 b = new Vector2(Mathf.Cos(end), Mathf.Sin(end));
            int first = mesh.currentVertCount;
            mesh.AddVert(a * inner, color, Vector2.zero);
            mesh.AddVert(b * inner, color, Vector2.zero);
            mesh.AddVert(b * outer, color, Vector2.zero);
            mesh.AddVert(a * outer, color, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
