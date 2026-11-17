using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A rounded panel drawn from UI geometry with no textures: soft drop shadow, soft outer glow, vertical gradient
/// fill, thin rim, and an optional tail on the bottom edge that leans toward a target point.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class NavigatorBubbleGraphic : MaskableGraphic
{
    [Header("Shape")]
    public float cornerRadius = 18f;
    [Range(2, 16)] public int cornerSegments = 8;

    [Header("Fill")]
    public Color topColor = new Color(0.15f, 0.19f, 0.42f, 0.94f);
    public Color bottomColor = new Color(0.09f, 0.12f, 0.29f, 0.94f);

    [Header("Rim")]
    [Min(0f)] public float rimWidth = 1.5f;
    public Color rimColor = new Color(0.77f, 0.94f, 0.95f, 0.8f);

    [Header("Outer Glow")]
    [Min(0f)] public float glowSize = 10f;
    public Color glowColor = new Color(0.49f, 0.78f, 1f, 0.25f);

    [Header("Shadow")]
    [Min(0f)] public float shadowSize = 14f;
    public Vector2 shadowOffset = new Vector2(0f, -5f);
    public Color shadowColor = new Color(0.02f, 0.03f, 0.09f, 0.35f);

    [Header("Tail")]
    public bool showTail = true;
    public float tailBaseWidth = 26f;
    public Vector2 tailLengthRange = new Vector2(14f, 24f);
    [Tooltip("Keeps the tail pointing downward even when the target is level with the bubble.")]
    [Range(0.1f, 1f)] public float tailMinDownward = 0.4f;

    private const float MaxMiter = 2.5f;

    private readonly List<Vector2> path = new List<Vector2>(64);
    private readonly List<Vector2> normals = new List<Vector2>(64);
    private readonly List<Vector2> shell = new List<Vector2>(64);   // The rounded rectangle without the tail, convex.

    private Vector2 tailTarget = new Vector2(0f, -1000f);

    /// <summary>Point in this graphic's local space that the tail leans toward.</summary>
    public void SetTailTarget(Vector2 localPoint)
    {
        if ((localPoint - tailTarget).sqrMagnitude < 0.04f) return;
        tailTarget = localPoint;
        if (showTail) SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        if (r.width <= 1f || r.height <= 1f) return;

        float radius = Mathf.Min(cornerRadius, Mathf.Min(r.width, r.height) * 0.5f);
        int tailStart = BuildPath(r, radius);

        if (shadowColor.a > 0f && shadowSize > 0f)
        {
            Fill(vh, r, tailStart, shadowOffset, shadowColor, shadowColor);
            Ring(vh, 0f, shadowSize, shadowColor, Clear(shadowColor), shadowOffset);
        }

        if (glowColor.a > 0f && glowSize > 0f)
            Ring(vh, 0f, glowSize, glowColor, Clear(glowColor), Vector2.zero);

        Fill(vh, r, tailStart, Vector2.zero, topColor, bottomColor);

        if (rimColor.a > 0f && rimWidth > 0f)
            Ring(vh, 0f, -rimWidth, rimColor, rimColor, Vector2.zero);
    }

    /// <summary>
    /// Builds the outline counterclockwise with outward miter normals. Returns the path index of the first tail
    /// point, or -1 without a tail.
    /// </summary>
    private int BuildPath(Rect r, float radius)
    {
        path.Clear();
        shell.Clear();

        var centers = new[]
        {
            new Vector2(r.xMax - radius, r.yMin + radius), // Bottom right, -90 to 0 degrees.
            new Vector2(r.xMax - radius, r.yMax - radius), // Top right, 0 to 90.
            new Vector2(r.xMin + radius, r.yMax - radius), // Top left, 90 to 180.
            new Vector2(r.xMin + radius, r.yMin + radius), // Bottom left, 180 to 270.
        };

        for (int c = 0; c < 4; c++)
        {
            for (int s = 0; s <= cornerSegments; s++)
            {
                float angle = (-90f + c * 90f + s * 90f / cornerSegments) * Mathf.Deg2Rad;
                Vector2 p = centers[c] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                path.Add(p);
                shell.Add(p);
            }
        }

        int tailStart = -1;
        if (showTail && TryGetTail(r, radius, out Vector2 baseLeft, out Vector2 tip, out Vector2 baseRight))
        {
            // The bottom edge runs from the end of the bottom left corner (last point) back to the first point.
            tailStart = path.Count;
            path.Add(baseLeft);
            path.Add(tip);
            path.Add(baseRight);
        }

        normals.Clear();
        int n = path.Count;
        for (int i = 0; i < n; i++)
        {
            Vector2 n0 = EdgeNormal(path[(i - 1 + n) % n], path[i]);
            Vector2 n1 = EdgeNormal(path[i], path[(i + 1) % n]);
            if (n1 == Vector2.zero) n1 = n0;
            if (n0 == Vector2.zero) n0 = n1;
            Vector2 avg = (n0 + n1).sqrMagnitude > 1e-6f ? (n0 + n1).normalized : n1;
            float dot = Mathf.Max(Vector2.Dot(avg, n1), 1f / MaxMiter);
            normals.Add(avg / dot);
        }
        return tailStart;
    }

    private bool TryGetTail(Rect r, float radius, out Vector2 baseLeft, out Vector2 tip, out Vector2 baseRight)
    {
        float half = tailBaseWidth * 0.5f;
        float minX = r.xMin + radius + half;
        float maxX = r.xMax - radius - half;
        baseLeft = tip = baseRight = default;
        if (maxX < minX) return false;

        float baseX = Mathf.Clamp(tailTarget.x, minX, maxX);
        Vector2 baseCenter = new Vector2(baseX, r.yMin);
        Vector2 dir = tailTarget - baseCenter;
        if (dir.sqrMagnitude < 1e-4f) dir = Vector2.down;
        dir.Normalize();
        if (dir.y > -tailMinDownward)
        {
            dir.y = -tailMinDownward;
            dir.x = Mathf.Sign(dir.x == 0f ? 1f : dir.x) * Mathf.Sqrt(1f - tailMinDownward * tailMinDownward);
        }

        float length = Mathf.Clamp(Vector2.Distance(tailTarget, baseCenter), tailLengthRange.x, tailLengthRange.y);
        baseLeft = new Vector2(baseX - half, r.yMin);
        baseRight = new Vector2(baseX + half, r.yMin);
        tip = baseCenter + dir * length;
        return true;
    }

    private static Vector2 EdgeNormal(Vector2 a, Vector2 b)
    {
        Vector2 d = b - a;
        return d.sqrMagnitude < 1e-8f ? Vector2.zero : new Vector2(d.y, -d.x).normalized;
    }

    /// <summary>Fills the convex rounded rectangle as a fan, plus the tail as one triangle on the bottom edge.</summary>
    private void Fill(VertexHelper vh, Rect r, int tailStart, Vector2 shift, Color top, Color bottom)
    {
        int start = vh.currentVertCount;
        vh.AddVert(r.center + shift, Tint(Color.Lerp(bottom, top, 0.5f)), Vector4.zero);
        for (int i = 0; i < shell.Count; i++)
        {
            float t = Mathf.InverseLerp(r.yMin, r.yMax, shell[i].y);
            vh.AddVert(shell[i] + shift, Tint(Color.Lerp(bottom, top, t)), Vector4.zero);
        }
        for (int i = 0; i < shell.Count; i++)
            vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % shell.Count);

        if (tailStart < 0) return;
        int t0 = vh.currentVertCount;
        for (int i = 0; i < 3; i++) vh.AddVert(path[tailStart + i] + shift, Tint(bottom), Vector4.zero);
        vh.AddTriangle(t0, t0 + 1, t0 + 2);
    }

    /// <summary>A band between two offsets of the outline (positive is outward), with a color per edge.</summary>
    private void Ring(VertexHelper vh, float innerOffset, float outerOffset, Color innerColor, Color outerColor, Vector2 shift)
    {
        int n = path.Count;
        int start = vh.currentVertCount;
        Color32 a = Tint(innerColor);
        Color32 b = Tint(outerColor);
        for (int i = 0; i < n; i++) vh.AddVert(path[i] + normals[i] * innerOffset + shift, a, Vector4.zero);
        for (int i = 0; i < n; i++) vh.AddVert(path[i] + normals[i] * outerOffset + shift, b, Vector4.zero);
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            vh.AddTriangle(start + i, start + n + i, start + n + j);
            vh.AddTriangle(start + i, start + n + j, start + j);
        }
    }

    private Color32 Tint(Color c) => c * color;

    private static Color Clear(Color c) => new Color(c.r, c.g, c.b, 0f);
}
