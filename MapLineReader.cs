using System.Collections;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace Sts2MapStamps;

/// <summary>
/// Reads the local player's drawing straight off the map, as it actually looks, for "Save" (0.6.1).
///
/// THE BUG: complex drawings didn't save accurately. Up to 0.6.0 Save used DrawingRecorder's copy of your input, and
/// that copy went wrong exactly when a drawing got involved:
///   * Eraser strokes made with the eraser TOOL were recorded as ink. The recorder only caught
///     the right-click erase shortcut. So the more you fixed up a drawing, the more of the erased
///     marks came back in the stamp.
///   * It kept a point every 4 px, half the game's detail, so small curves and lettering lost shape.
///
/// NOW: Save reads the Line2D nodes the game draws with, in the order they were drawn, and applies
/// each eraser line to the ink that came before it, the same way it renders on screen. Ink
/// drawn after an eraser stroke isn't touched. The recorder is only a fallback if this fails.
///
/// COORDINATES. The game stores line points at half scale in its draw viewport (BeginLine adds
/// `position * 0.5f`), so points and widths are doubled back into the NMapDrawings local space
/// that BeginLineLocal and the paste code use.
/// </summary>
internal static class MapLineReader
{
    private static FieldInfo? _states, _eraserMaterial, _netService;
    private static FieldInfo? _stateViewport, _statePlayer;

    /// <summary>Ink points are re-spaced to this before erasing, so a cut lands where the eraser was.</summary>
    private const float Step = 2f;

    /// <summary>What holds the local player's lines, in drawing order. Null when they've drawn nothing yet.</summary>
    /// <exception cref="MissingFieldException">The game changed.</exception>
    internal static SubViewport? LocalViewport(NMapDrawings drawings)
    {
        _states ??= Field(typeof(NMapDrawings), "_drawingStates");
        _netService ??= Field(typeof(NMapDrawings), "_netService");
        ulong me = (_netService.GetValue(drawings) as INetGameService)?.NetId ?? 0;
        foreach (var state in (IEnumerable)_states.GetValue(drawings)!)
        {
            _statePlayer ??= Field(state.GetType(), "playerId");
            _stateViewport ??= Field(state.GetType(), "drawViewport");
            if ((ulong)_statePlayer.GetValue(state)! == me) return _stateViewport.GetValue(state) as SubViewport;
        }
        return null;
    }

    internal static bool IsEraser(NMapDrawings drawings, Line2D line)
    {
        _eraserMaterial ??= Field(typeof(NMapDrawings), "_eraserMaterial");
        return _eraserMaterial.GetValue(drawings) is Material eraser && line.Material == eraser;
    }

    private static FieldInfo Field(Type type, string name) =>
        AccessTools.Field(type, name) ?? throw new MissingFieldException(type.Name, name);

    internal static List<List<Vector2>>? TryRead(NMapDrawings drawings)
    {
        try
        {
            var viewport = LocalViewport(drawings);
            if (viewport is null) return new List<List<Vector2>>();     // nothing drawn yet

            var ink = new List<Ink>();
            int erasers = 0;
            foreach (var line in viewport.GetChildren().OfType<Line2D>())
            {
                if (line.IsQueuedForDeletion()) continue;        // cleared this frame
                var points = line.Points.Select(p => p * 2f).ToList();
                if (points.Count == 0) continue;
                float width = Math.Max(line.Width * 2f, 1f);

                if (IsEraser(drawings, line))
                {
                    erasers++;
                    ink = Erase(ink, points, width * 0.5f);
                }
                else
                {
                    ink.Add(new Ink(Densify(points), width * 0.5f));
                }
            }

            // A lone point left between two cuts is an eraser-edge crumb, not part of the drawing.
            // (A deliberate dot is never lone: the game starts every line with two points.)
            var result = ink.Where(s => s.Points.Count >= 2).Select(s => Simplify(Thin(s.Points))).ToList();
            Main.Logger.Info($"Read {result.Count} stroke(s) off the map ({erasers} eraser stroke(s) applied).");
            return result;
        }
        catch (Exception ex)
        {
            Main.Logger.Warn($"Could not read the drawing off the map ({ex.Message}); using the recorded strokes.");
            return null;
        }
    }

    private sealed record Ink(List<Vector2> Points, float HalfWidth);

    /// <summary>Removes every ink point the eraser line covers, splitting strokes where it cuts through.</summary>
    private static List<Ink> Erase(List<Ink> ink, List<Vector2> eraser, float radius)
    {
        var box = Bounds(eraser).Grow(radius);
        float r2 = radius * radius;
        var result = new List<Ink>(ink.Count);
        foreach (var stroke in ink)
        {
            if (!Bounds(stroke.Points).Grow(1f).Intersects(box)) { result.Add(stroke); continue; }

            var piece = new List<Vector2>();
            foreach (var p in stroke.Points)
            {
                if (DistanceSquaredToPolyline(p, eraser) <= r2)
                {
                    if (piece.Count > 0) result.Add(stroke with { Points = piece });
                    piece = new List<Vector2>();
                }
                else piece.Add(p);
            }
            if (piece.Count > 0) result.Add(stroke with { Points = piece });
        }
        return result;
    }

    private static float DistanceSquaredToPolyline(Vector2 p, List<Vector2> line)
    {
        if (line.Count == 1) return p.DistanceSquaredTo(line[0]);
        float best = float.MaxValue;
        for (int i = 1; i < line.Count; i++)
        {
            var closest = ClosestOnSegment(p, line[i - 1], line[i]);
            best = Math.Min(best, p.DistanceSquaredTo(closest));
        }
        return best;
    }

    /// <summary>Adds points so no gap is longer than <see cref="Step"/>.</summary>
    private static List<Vector2> Densify(List<Vector2> points)
    {
        var result = new List<Vector2>(points.Count) { points[0] };
        for (int i = 1; i < points.Count; i++)
        {
            var a = points[i - 1];
            var b = points[i];
            int steps = (int)Math.Ceiling(a.DistanceTo(b) / Step);
            for (int k = 1; k < steps; k++) result.Add(a.Lerp(b, k / (float)steps));
            result.Add(b);
        }
        return result;
    }

    /// <summary>Drops points closer than <see cref="Step"/> to the last kept one, keeping the stroke's end.</summary>
    private static List<Vector2> Thin(List<Vector2> points)
    {
        var result = new List<Vector2>(points.Count / 2 + 2) { points[0] };
        for (int i = 1; i < points.Count; i++)
            if (points[i].DistanceTo(result[^1]) >= Step || i == points.Count - 1) result.Add(points[i]);
        return result;
    }

    /// <summary>
    /// Douglas-Peucker: drops points that sit within <see cref="ModMenuPage.Smoothing"/> of the line between
    /// their neighbours. The shape stays put to under a pixel by default, while straight-ish runs shed
    /// most of their points, which keeps the paste a partner receives small.
    /// </summary>
    private static List<Vector2> Simplify(List<Vector2> points) => Simplify(points, ModMenuPage.Smoothing);

    /// <summary>The same with a given tolerance, for emoji detail.</summary>
    internal static List<Vector2> Simplify(List<Vector2> points, double tolerance)
    {
        if (points.Count <= 2) return points;
        var keep = new bool[points.Count];
        keep[0] = keep[^1] = true;
        var stack = new Stack<(int, int)>();
        stack.Push((0, points.Count - 1));
        while (stack.Count > 0)
        {
            var (first, last) = stack.Pop();
            float worst = 0f;
            int index = -1;
            for (int i = first + 1; i < last; i++)
            {
                var closest = ClosestOnSegment(points[i], points[first], points[last]);
                float d = points[i].DistanceSquaredTo(closest);
                if (d > worst) { worst = d; index = i; }
            }
            if (index < 0 || worst <= tolerance * tolerance) continue;
            keep[index] = true;
            stack.Push((first, index));
            stack.Push((index, last));
        }
        var result = new List<Vector2>();
        for (int i = 0; i < points.Count; i++) if (keep[i]) result.Add(points[i]);
        return result;
    }

    /// <summary>Plain C# (Geometry2D is a native call, far too slow for thousands of points).</summary>
    private static Vector2 ClosestOnSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        float length2 = ab.LengthSquared();
        if (length2 <= 1e-6f) return a;
        float t = Math.Clamp((p - a).Dot(ab) / length2, 0f, 1f);
        return a + ab * t;
    }

    private static Rect2 Bounds(List<Vector2> points)
    {
        var rect = new Rect2(points[0], Vector2.Zero);
        foreach (var p in points) rect = rect.Expand(p);
        return rect;
    }
}
