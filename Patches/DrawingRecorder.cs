using HarmonyLib;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace Sts2MapStamps.Patches;

/// <summary>
/// Records the strokes the local player draws, so they can be saved as a stamp.
///
/// Hooks the three public local-input methods on NMapDrawings:
///     BeginLineLocal(Vector2 position, DrawingMode? overrideDrawingMode)
///     UpdateCurrentLinePositionLocal(Vector2 position)
///     StopLineLocal()
///
/// Positions arrive in the NMapDrawings node's LOCAL space -- the game's own input does
/// `_drawings.GetGlobalTransform().Inverse() * mouseEvent.GlobalPosition` -- so recording the
/// values as passed means a paste using the same transform lands correctly.
///
/// Re-entrancy matters: pasting a stamp calls these same methods, so recording is suppressed
/// while <see cref="Suppressed"/> is set, or every paste would be re-recorded as new input.
/// </summary>
[HarmonyPatch]
internal static class DrawingRecorder
{
    /// <summary>Minimum distance between recorded points. Keeps stamps (and paste traffic) small.</summary>
    /// 0.6.1: 2 px, the game's own spacing (was 4, which lost shape on small curves and lettering).
    private const float MinPointDistance = 2f;

    private static readonly List<List<Vector2>> _strokes = new();
    private static List<Vector2>? _current;

    /// <summary>Set while this mod is itself driving the drawing API.</summary>
    internal static bool Suppressed { get; set; }

    internal static int StrokeCount => _strokes.Count;
    internal static int PointCount => _strokes.Sum(s => s.Count);

    /// <summary>A copy of what has been drawn since the last reset.</summary>
    internal static List<List<Vector2>> Snapshot() =>
        _strokes.Select(s => new List<Vector2>(s)).ToList();

    internal static void Reset()
    {
        _strokes.Clear();
        _current = null;
    }

    internal static bool Resolve(out string? error)
    {
        foreach (var name in new[] { "BeginLineLocal", "UpdateCurrentLinePositionLocal", "StopLineLocal" })
        {
            if (AccessTools.Method(typeof(NMapDrawings), name) is null)
            {
                error = $"NMapDrawings.{name} not found";
                return false;
            }
        }
        error = null;
        return true;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapDrawings), nameof(NMapDrawings.BeginLineLocal))]
    private static void AfterBeginLine(NMapDrawings __instance, Vector2 position, DrawingMode? overrideDrawingMode)
    {
        if (Suppressed) return;
        try
        {
            // Erasing is not something we can meaningfully replay as a stamp.
            // 0.6.1: check the mode actually in use. Up to 0.6.0 only the right-click shortcut
            // (the override) was caught, so strokes made with the eraser TOOL were saved as ink.
            var mode = overrideDrawingMode ?? __instance.GetLocalDrawingMode(useOverride: false);
            if (mode == DrawingMode.Erasing) { _current = null; return; }

            _current = new List<Vector2> { position };
            _strokes.Add(_current);
        }
        catch (Exception ex) { Main.Logger.Error($"Recorder (begin) failed: {ex.Message}"); }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapDrawings), nameof(NMapDrawings.UpdateCurrentLinePositionLocal))]
    private static void AfterUpdatePosition(Vector2 position)
    {
        if (Suppressed || _current is null) return;
        try
        {
            if (_current.Count > 0 && _current[^1].DistanceTo(position) < MinPointDistance) return;
            _current.Add(position);
        }
        catch (Exception ex) { Main.Logger.Error($"Recorder (update) failed: {ex.Message}"); }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapDrawings), nameof(NMapDrawings.StopLineLocal))]
    private static void AfterStopLine()
    {
        if (Suppressed) return;
        _current = null;
    }

    /// <summary>Clearing the map should clear what we think is on it.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapDrawings), nameof(NMapDrawings.ClearDrawnLinesLocal))]
    private static void AfterClear()
    {
        if (Suppressed) return;
        Reset();
    }
}
