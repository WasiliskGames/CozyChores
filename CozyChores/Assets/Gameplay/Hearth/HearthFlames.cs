using UnityEngine;
using UnityEngine.UI;

public sealed class HearthFlames : MaskableGraphic
{
    private void Update()
    {
        if (Time.timeScale > 0f)
            SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        for (int i = -3; i <= 3; i++)
        {
            float wave = Mathf.PerlinNoise(i + 4f, Time.time * 4f);
            float height = (1f - Mathf.Abs(i) * 0.13f) * (65f + wave * 65f);
            float x = i * 18f;
            AddFlame(mesh, x, height, 23f, new Color32(246, 93, 30, 230));
            AddFlame(mesh, x, height * 0.6f, 15f, new Color32(255, 207, 72, 255));
        }
    }

    private static void AddFlame(VertexHelper mesh, float x, float height, float width, Color32 tint)
    {
        int start = mesh.currentVertCount;
        float sway = Mathf.Sin(Time.time * 6f + x) * 9f;
        mesh.AddVert(new Vector3(x - width, 0), tint, Vector2.zero);
        mesh.AddVert(new Vector3(x + sway, height), tint, Vector2.up);
        mesh.AddVert(new Vector3(x + width, 0), tint, Vector2.right);
        mesh.AddTriangle(start, start + 1, start + 2);
    }
}
