using UnityEngine;
using UnityEngine.UI;

// The clipped corners and inset rim stay crisp at any HUD scale.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class HudPlate : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        float corner = Mathf.Min(9f, rect.height * .24f);
        AddLayer(mesh, rect, corner, new Color32(112, 98, 132, 255));
        rect.xMin += 2f;
        rect.yMin += 2f;
        rect.xMax -= 2f;
        rect.yMax -= 2f;
        AddLayer(mesh, rect, corner - 1f, new Color32(30, 27, 39, 255));
    }

    private static void AddLayer(VertexHelper mesh, Rect r, float cut, Color32 tint)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(r.center, tint, Vector2.zero);
        mesh.AddVert(new Vector2(r.xMin + cut, r.yMax), tint, Vector2.zero);
        mesh.AddVert(new Vector2(r.xMax - cut, r.yMax), tint, Vector2.zero);
        mesh.AddVert(new Vector2(r.xMax, r.yMax - cut), tint, Vector2.zero);
        mesh.AddVert(new Vector2(r.xMax, r.yMin + cut), tint, Vector2.zero);
        mesh.AddVert(new Vector2(r.xMax - cut, r.yMin), tint, Vector2.zero);
        mesh.AddVert(new Vector2(r.xMin + cut, r.yMin), tint, Vector2.zero);
        mesh.AddVert(new Vector2(r.xMin, r.yMin + cut), tint, Vector2.zero);
        mesh.AddVert(new Vector2(r.xMin, r.yMax - cut), tint, Vector2.zero);
        for (int i = 0; i < 8; i++)
            mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % 8);
    }
}

