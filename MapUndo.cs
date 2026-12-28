using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.PeerInput;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game.Flavor;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace Sts2MapStamps;

/// <summary>
/// Takes back the local player's last stroke on the map. A pasted stamp or emoji is one step, and undoing an eraser
/// stroke brings the ink back, since the game keeps eraser strokes as lines too.
///
/// On this player's map only the undone line goes. The game has no "remove one line" message, so the other players get
/// its own "clear my drawings" message followed by the lines that are left: they don't need the mod.
/// </summary>
internal static class MapUndo
{
    /// <summary>On every line of a paste: which paste it came from. Lines loaded from a save have none.</summary>
    private static readonly StringName PasteTag = "sts2_stamp_paste";
    private static int _pastes;

    private static NMapDrawings? _syncing;

    /// <summary>True while the remaining lines are being sent (see <see cref="SendReliably"/>).</summary>
    private static bool _sending;

    internal static List<Line2D> LocalLines(NMapDrawings drawings) =>
        MapLineReader.LocalViewport(drawings)?.GetChildren().OfType<Line2D>().Where(l => !l.IsQueuedForDeletion()).ToList() ?? [];

    /// <summary>Makes the lines after the first <paramref name="before"/> one step.</summary>
    internal static void TagPaste(NMapDrawings drawings, int before)
    {
        _pastes++;
        foreach (var line in LocalLines(drawings).Skip(before)) line.SetMeta(PasteTag, _pastes);
    }

    /// <returns>False when there was nothing to undo.</returns>
    internal static bool Undo(NMapDrawings drawings)
    {
        if (drawings.IsLocalDrawing()) return false;       // mid-stroke: the game still adds points to that line
        var lines = LocalLines(drawings);
        if (lines.Count == 0) return false;

        int paste = Paste(lines[^1]);
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            lines[i].QueueFree();
            if (paste == 0 || i == 0 || Paste(lines[i - 1]) != paste) break;
        }

        if (_syncing != drawings) { _syncing = drawings; SyncSoon(drawings); }
        return true;
    }

    private static int Paste(Line2D line) => line.HasMeta(PasteTag) ? line.GetMeta(PasteTag).AsInt32() : 0;

    /// <summary>After a moment, so quick undos are sent once, and never between a stroke's points.</summary>
    private static void SyncSoon(NMapDrawings drawings) =>
        ((SceneTree)Engine.GetMainLoop()).CreateTimer(0.3).Timeout += () =>
        {
            if (!GodotObject.IsInstanceValid(drawings) || !drawings.IsInsideTree()) { if (_syncing == drawings) _syncing = null; return; }
            // The game still has points of its own to send: they'd arrive after the clear as a stray line.
            if (drawings.IsLocalDrawing() || AccessTools.Field(typeof(NMapDrawings), "_queuedMessage")?.GetValue(drawings) is not null)
            {
                SyncSoon(drawings);
                return;
            }
            _syncing = null;
            try { Sync(drawings); }
            catch (Exception ex) { Main.Logger.Error($"Could not send the undo to the other players: {ex}"); }
        };

    private static void Sync(NMapDrawings drawings)
    {
        if (AccessTools.Field(typeof(NMapDrawings), "_netService")?.GetValue(drawings) is not INetGameService net || !net.IsConnected) return;
        var toNet = AccessTools.MethodDelegate<Func<Vector2, Vector2>>(AccessTools.Method(typeof(NMapDrawings), "ToNetPosition"), drawings);

        _sending = true;
        try
        {
            net.SendMessage(default(ClearMapDrawingsMessage));
            var message = new MapDrawingMessage { drawingMode = drawings.GetLocalDrawingMode(useOverride: false) };
            void Send(NetMapDrawingEvent ev)
            {
                if (message.TryAddEvent(ev)) return;
                net.SendMessage(message);
                message = new MapDrawingMessage { drawingMode = message.drawingMode };
                message.TryAddEvent(ev);
            }

            foreach (var line in LocalLines(drawings))
            {
                var mode = MapLineReader.IsEraser(drawings, line) ? DrawingMode.Erasing : DrawingMode.Drawing;
                var points = line.Points;
                // Lines hold half-size points, and BeginLine makes the second one itself.
                for (int i = 0; i < points.Length; i++)
                    if (i != 1)
                        Send(new NetMapDrawingEvent
                        {
                            type = i == 0 ? MapDrawingEventType.BeginLine : MapDrawingEventType.ContinueLine,
                            position = toNet(points[i] * 2f),
                            overrideDrawingMode = mode,
                        });
                Send(new NetMapDrawingEvent { type = MapDrawingEventType.EndLine });
            }
            if (message.Events.Count > 0) net.SendMessage(message);
        }
        finally { _sending = false; }
    }

    /// <summary>
    /// The game sends drawings unreliably, so after a clear some could be lost, or arrive before it and be wiped.
    /// While an undo is being sent they go reliably, on the clear's own channel, and so in order.
    /// shortcut: a host without the mod still passes them on to a third player unreliably; there the game's own
    /// behaviour is the limit.
    /// </summary>
    [HarmonyPatch(typeof(MapDrawingMessage), nameof(MapDrawingMessage.Mode), MethodType.Getter)]
    private static class SendReliably
    {
        [HarmonyPostfix]
        private static void Postfix(ref NetTransferMode __result)
        {
            if (_sending) __result = NetTransferMode.Reliable;
        }
    }
}
