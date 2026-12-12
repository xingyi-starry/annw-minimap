using UnityEngine;
using UnityEngine.UI;
using XingyiStarry.Minimap.Game;

namespace XingyiStarry.Minimap.Ui;

internal sealed class MinimapViewportGraphic : MaskableGraphic
{
    private const int MaxPolygonPoints = 8;
    private readonly Vector3[] groundCorners = new Vector3[4];
    private readonly Vector2[] clipInput = new Vector2[MaxPolygonPoints];
    private readonly Vector2[] clipOutput = new Vector2[MaxPolygonPoints];
    private readonly Vector2[] renderedPoints = new Vector2[MaxPolygonPoints];
    private readonly Vector2[] offsets = new Vector2[MaxPolygonPoints];
    private MinimapMapView? mapView;
    private int pointCount;

    internal void Bind(MinimapMapView view)
    {
        mapView = view;
        raycastTarget = false;
        maskable = false;
        Refresh();
    }

    internal void Refresh()
    {
        if (mapView == null || !mapView.Ready || mapView.ContentRect == null)
        {
            Clear();
            return;
        }

        var game = SingletonMono<SS_ANNW_Game>.self;
        if (game == null)
        {
            Clear();
            return;
        }
        var camera = MinimapCamera.GetCamera(game);
        if (camera == null || !MinimapCamera.TryGetViewportGroundCorners(game, groundCorners))
        {
            Clear();
            return;
        }

        for (var i = 0; i < groundCorners.Length; i++)
        {
            if (!mapView.TryWorldToLocal(groundCorners[i], out var local) || !IsFinite(local))
            {
                Clear();
                return;
            }
            clipInput[i] = local;
        }

        var count = ClipToRect(clipInput, 4, mapView.ContentRect.rect);
        if (count < 3)
        {
            Clear();
            return;
        }

        var changed = pointCount != count;
        if (!changed)
        {
            for (var i = 0; i < count; i++)
            {
                if ((renderedPoints[i] - clipOutput[i]).sqrMagnitude <= 0.000001f) continue;
                changed = true;
                break;
            }
        }

        pointCount = count;
        Copy(clipOutput, renderedPoints, count);
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (changed) SetVerticesDirty();
    }

    internal void Clear()
    {
        pointCount = 0;
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (pointCount < 3) return;

        // A dark under-stroke keeps the thin light stroke legible over both pale
        // terrain and the two darker fog levels. No polygon fill is generated.
        AddLoop(vh, 2.6f, new Color(0.025f, 0.03f, 0.035f, 0.9f));
        AddLoop(vh, 1.1f, new Color(0.98f, 0.98f, 0.94f, 0.96f));
    }

    private int ClipToRect(Vector2[] source, int count, Rect bounds)
    {
        count = ClipEdge(source, count, clipOutput, 0, bounds.xMin, true);
        if (count == 0) return 0;
        Copy(clipOutput, source, count);
        count = ClipEdge(source, count, clipOutput, 0, bounds.xMax, false);
        if (count == 0) return 0;
        Copy(clipOutput, source, count);
        count = ClipEdge(source, count, clipOutput, 1, bounds.yMin, true);
        if (count == 0) return 0;
        Copy(clipOutput, source, count);
        return ClipEdge(source, count, clipOutput, 1, bounds.yMax, false);
    }

    private static int ClipEdge(Vector2[] input, int count, Vector2[] output, int axis, float limit, bool keepGreater)
    {
        if (count == 0) return 0;
        var outputCount = 0;
        var previous = input[count - 1];
        var previousValue = axis == 0 ? previous.x : previous.y;
        var previousInside = keepGreater ? previousValue >= limit : previousValue <= limit;

        for (var i = 0; i < count; i++)
        {
            var current = input[i];
            var currentValue = axis == 0 ? current.x : current.y;
            var currentInside = keepGreater ? currentValue >= limit : currentValue <= limit;
            if (currentInside != previousInside)
            {
                var denominator = currentValue - previousValue;
                if (Mathf.Abs(denominator) > 0.000001f && outputCount < output.Length)
                {
                    var t = Mathf.Clamp01((limit - previousValue) / denominator);
                    output[outputCount++] = Vector2.LerpUnclamped(previous, current, t);
                }
            }
            if (currentInside && outputCount < output.Length) output[outputCount++] = current;
            previous = current;
            previousValue = currentValue;
            previousInside = currentInside;
        }
        return outputCount;
    }

    private void AddLoop(VertexHelper vh, float width, Color color)
    {
        ComputeMiterOffsets(width * 0.5f);
        for (var i = 0; i < pointCount; i++)
        {
            var next = (i + 1) % pointCount;
            var a = renderedPoints[i];
            var b = renderedPoints[next];
            var start = vh.currentVertCount;
            vh.AddVert(a + offsets[i], color, Vector2.zero);
            vh.AddVert(a - offsets[i], color, Vector2.zero);
            vh.AddVert(b - offsets[next], color, Vector2.zero);
            vh.AddVert(b + offsets[next], color, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }
    }

    private void ComputeMiterOffsets(float halfWidth)
    {
        for (var i = 0; i < pointCount; i++)
        {
            var previous = renderedPoints[(i + pointCount - 1) % pointCount];
            var current = renderedPoints[i];
            var next = renderedPoints[(i + 1) % pointCount];
            var incoming = current - previous;
            var outgoing = next - current;
            if (incoming.sqrMagnitude < 0.000001f || outgoing.sqrMagnitude < 0.000001f)
            {
                offsets[i] = Vector2.zero;
                continue;
            }

            var incomingNormal = new Vector2(-incoming.y, incoming.x).normalized;
            var outgoingNormal = new Vector2(-outgoing.y, outgoing.x).normalized;
            var miter = incomingNormal + outgoingNormal;
            var denominator = Vector2.Dot(miter, incomingNormal);
            offsets[i] = miter.sqrMagnitude < 0.000001f || Mathf.Abs(denominator) < 0.2f
                ? incomingNormal * halfWidth
                : miter * (halfWidth / denominator);
        }
    }

    private static void Copy(Vector2[] source, Vector2[] destination, int count)
    {
        for (var i = 0; i < count; i++) destination[i] = source[i];
    }

    private static bool IsFinite(Vector2 value)
    {
        return !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
               !float.IsNaN(value.y) && !float.IsInfinity(value.y);
    }
}
