using Godot;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using Sts2MapStamps.Patches;
using Sts2Loc;
using SharedUi = Sts2Ui.Ui;

namespace Sts2MapStamps.Ui;

/// <summary>
/// "Paster selected" mode: while armed, a left click anywhere on the map pastes the selected stamp
/// at the cursor. Right-click or Escape disarms it.
///
/// WHY AN OVERLAY, AND WHY IT HAS A HOLE IN IT:
/// the stock tools arm themselves with `NMapDrawingInput.Create(Drawings, DrawingMode.Drawing)`,
/// a game node type we cannot make variants of (no Godot source generators under
/// Microsoft.NET.Sdk -- see StampBrowser). So we emulate it with a plain Control that swallows
/// mouse input, the technique already proven in StampPad.
///
/// The overlay MUST swallow the click: if the event reached the map underneath, pasting a stamp
/// would also tell the party to travel to whatever room was under the cursor. But one full-screen
/// Control would also swallow clicks on the drawing toolbar, leaving no way to press the button
/// again to disarm. So the overlay is tiled as up to four panels AROUND the toolbar rectangle,
/// leaving it reachable.
/// </summary>
internal static class PasteMode
{
    private const string OverlayName = "Sts2StampPasteOverlay";
    private const string HintName = "Sts2StampPasteHint";

    private static Control? _overlay;
    private static Control? _button;
    private static bool _pasted;         // since it was armed

    internal static bool Active => _overlay is not null && GodotObject.IsInstanceValid(_overlay);

    /// <summary>The toolbar button, so it can show armed/disarmed state.</summary>
    internal static void BindButton(Control button) => _button = button;

    internal static void Toggle(NMapScreen screen, Control toolbar)
    {
        if (Active) Exit();
        else Enter(screen, toolbar);
    }

    internal static void Enter(NMapScreen screen, Control toolbar)
    {
        Exit();

        if (StampLibrary.Count == 0)
        {
            Main.Logger.Info("No stamps saved yet -- use the stamp selector, or the Stamps page " +
                             "in the compendium, to make one first.");
            return;
        }

        if (!StampLibrary.HasPasteMaterial)
        {
            Main.Logger.Info("Nothing loaded to paste -- pick a stamp or a group first.");
            return;
        }

        // Drop any stock tool first, so we are not fighting NMapDrawingInput for the same clicks.
        StopStockDrawing(screen);

        var overlay = new Control
        {
            Name = OverlayName,
            AnchorRight = 1f,
            AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Ignore,   // the child panels do the swallowing
        };

        overlay.Ready += () => BuildPanels(overlay, screen, toolbar);
        screen.AddChild(overlay);                            // last child == on top
        _overlay = overlay;
        _pasted = false;
        BindEscape(overlay, true);

        SetButtonArmed(true);
        ApplyCursor(true);
        Main.Logger.Info($"Paste mode armed with {StampLibrary.PasteTargetName}. Left-click the " +
                         "map to paste; right-click or Escape to stop.");
    }

    internal static void Exit()
    {
        if (_overlay is not null && GodotObject.IsInstanceValid(_overlay))
        {
            BindEscape(_overlay, false);
            _overlay.GetParent()?.RemoveChild(_overlay);
            _overlay.QueueFree();
        }
        _overlay = null;
        SetButtonArmed(false);
        ApplyCursor(false);
    }

    /// <summary>
    /// Escape stops pasting. Through the game's own hotkeys, where the newest screen gets the key: without
    /// this it closes the map, and with the pause menu open over the map it's still the pause menu's.
    /// </summary>
    private static void BindEscape(Control overlay, bool on)
    {
        if (NHotkeyManager.Instance is not { } hotkeys) return;
#if STS2_BETA
        if (on) hotkeys.PushHotkeyPressedBinding(MegaInput.pauseAndBack, overlay, Exit);
        else hotkeys.RemoveHotkeyPressedBinding(MegaInput.pauseAndBack, overlay, Exit);
#else
        if (on) hotkeys.PushHotkeyPressedBinding(MegaInput.pauseAndBack, Exit);
        else hotkeys.RemoveHotkeyPressedBinding(MegaInput.pauseAndBack, Exit);
#endif
    }

    /// <summary>
    /// Show the stamp as the mouse cursor while the tool is armed.
    ///
    /// This is the game's own mechanism, not a bolt-on: NMapDrawings.UpdateLocalCursor does
    ///     _cursorManager.OverrideCursor(tilted, notTilted, hotspot)
    /// to swap in cursor_quill while drawing and cursor_eraser while erasing, and
    /// StopOverridingCursor() when the mode goes back to None. NCursorManager is reachable as the
    /// public NGame.Instance.CursorManager, and it keeps the override in _overriddenCursor*, so
    /// hover state, controller switching and cursor hiding all keep working around us.
    ///
    /// Ordering note: entering paste mode calls StopDrawing() first, which makes the stock tool run
    /// UpdateLocalCursor -> StopOverridingCursor. So our override must be applied AFTER that, or it
    /// would be immediately cleared.
    /// </summary>
    private static void ApplyCursor(bool armed)
    {
        try
        {
            var cursors = NGame.Instance?.CursorManager;
            if (cursors is null) return;

            if (!armed) { cursors.StopOverridingCursor(); return; }
            if (!ModMenuPage.StampCursor) return;

            var lifted = Icons.Cursor;
            var pressed = Icons.CursorTilted;
            if (lifted is null || pressed is null) return;

            // Argument order is (tilted, notTilted) -- as in the stock call, which passes the
            // tilted image first.
            cursors.OverrideCursor(pressed, lifted, Icons.CursorHotspot);
        }
        catch (Exception ex)
        {
            // A missing cursor must not stop the tool working.
            Main.Logger.Warn($"Could not change the cursor: {ex.Message}");
        }
    }

    private static void SetButtonArmed(bool armed)
    {
        if (_button is null || !GodotObject.IsInstanceValid(_button)) return;
        // Like the game's draw button while drawing: the glowing icon in the tool's blue. SetIsDrawing gives the
        // button its active colour (and keeps it through hover), then our icon goes back over the quill it sets.
        if (_button is NMapDrawButton draw) draw.SetIsDrawing(armed);
        Icons.Apply(_button, armed ? Icons.PasteGlow : Icons.Paste);
    }

    private static void BuildPanels(Control overlay, NMapScreen screen, Control toolbar)
    {
        try
        {
            var full = new Rect2(Vector2.Zero, overlay.GetViewportRect().Size);

            // The toolbar rect in the overlay's own space, padded so clicks near its edge still
            // reach the buttons instead of pasting.
            var hole = new Rect2(Vector2.Zero, Vector2.Zero);
            if (GodotObject.IsInstanceValid(toolbar))
            {
                var global = toolbar.GetGlobalRect();
                var local = overlay.GetGlobalTransform().AffineInverse() * global.Position;
                hole = new Rect2(local - new Vector2(8f, 8f), global.Size + new Vector2(16f, 16f));
            }

            foreach (var region in Tile(full, hole))
            {
                var panel = new Control
                {
                    Position = region.Position,
                    Size = region.Size,
                    MouseFilter = Control.MouseFilterEnum.Stop,
                };
                panel.GuiInput += e => OnInput(e, screen);
                overlay.AddChild(panel);
            }

            if (ModMenuPage.ShowHint) overlay.AddChild(BuildHint());
        }
        catch (Exception ex)
        {
            Main.Logger.Error($"Could not arm paste mode: {ex}");
            Exit();
        }
    }

    /// <summary>
    /// <paramref name="full"/> minus <paramref name="hole"/>, as up to four non-overlapping
    /// rectangles (above, below, left, right of the hole). Empty slices are skipped.
    /// </summary>
    private static List<Rect2> Tile(Rect2 full, Rect2 hole)
    {
        var regions = new List<Rect2>();

        if (hole.Size.X <= 0f || hole.Size.Y <= 0f || !full.Intersects(hole))
        {
            regions.Add(full);
            return regions;
        }

        float left = Math.Max(full.Position.X, hole.Position.X);
        float right = Math.Min(full.End.X, hole.End.X);
        float top = Math.Max(full.Position.Y, hole.Position.Y);
        float bottom = Math.Min(full.End.Y, hole.End.Y);

        Add(full.Position.X, full.Position.Y, full.Size.X, top - full.Position.Y);     // above
        Add(full.Position.X, bottom, full.Size.X, full.End.Y - bottom);                // below
        Add(full.Position.X, top, left - full.Position.X, bottom - top);               // left
        Add(right, top, full.End.X - right, bottom - top);                             // right

        return regions;

        void Add(float x, float y, float w, float h)
        {
            if (w > 0.5f && h > 0.5f) regions.Add(new Rect2(x, y, w, h));
        }
    }

    /// <summary>
    /// The armed-mode caption: a small framed banner under the top bar, in the shared style. None of it
    /// takes clicks, so a click on it still pastes.
    /// </summary>
    private static Control BuildHint()
    {
        var place = new CenterContainer { Name = HintName, Theme = SharedUi.Theme, MouseFilter = Control.MouseFilterEnum.Ignore };
        place.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        place.OffsetTop = 92f;

        var banner = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        place.AddChild(banner);

        var caption = Styling.Body(L.F(
            "Pasting {0}  --  click the map to place it, right-click or Escape to stop.",
            StampLibrary.PasteTargetName));
        caption.AutowrapMode = TextServer.AutowrapMode.Off;     // one line, sized to the text
        caption.MouseFilter = Control.MouseFilterEnum.Ignore;
        banner.AddChild(caption);

        return place;
    }

    private static void OnInput(InputEvent e, NMapScreen screen)
    {
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click:
                PasteAt(screen, click.GlobalPosition);
                _pasted = true;
                break;

            // On letting go, so the map never sees half of the click that pasted.
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }
                when _pasted && !ModMenuPage.KeepPasting:
                Exit();
                break;

            case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true }:
                Exit();
                break;
        }
    }

    /// <summary>Paste the selected stamp, centred on a viewport-global point.</summary>
    internal static void PasteAt(NMapScreen screen, Vector2 globalPosition)
    {
        try
        {
            // Advances the group's sequential walk, or rolls the dice when Randomize is on.
            var stamp = StampLibrary.NextPaste();
            if (stamp is null) { Main.Logger.Info("Nothing loaded to paste."); return; }

            var drawings = screen.Drawings;
            if (drawings is null) { Main.Logger.Warn("Map drawings node unavailable."); return; }

            // Exactly the transform the game's own mouse handling uses, so a pasted stamp and a
            // hand-drawn line share one coordinate space:
            //   _drawings.GetGlobalTransform().Inverse() * mouseEvent.GlobalPosition
            Vector2 anchor = drawings.GetGlobalTransform().AffineInverse() * globalPosition;

            // Centre the stamp on the cursor; anchoring its top-left corner there felt offset.
            float scale = ModMenuPage.StampSize / 100f;
            anchor -= StampLibrary.SizeOf(stamp) * scale * 0.5f;

            // Pasting drives the very API the recorder listens to, so mute it for the duration or
            // every pasted stroke is re-recorded as fresh player input.
            DrawingRecorder.Suppressed = true;
            try
            {
                foreach (var stroke in StampLibrary.StrokesAt(stamp, anchor, scale))
                {
                    if (stroke.Count < 2) continue;
                    drawings.BeginLineLocal(stroke[0], DrawingMode.Drawing);
                    for (int i = 1; i < stroke.Count; i++)
                        drawings.UpdateCurrentLinePositionLocal(stroke[i]);
                    drawings.StopLineLocal();
                }
            }
            finally
            {
                DrawingRecorder.Suppressed = false;
            }

            // THE CURSOR MUST BE RE-APPLIED HERE, and this is not belt-and-braces.
            // Every one of BeginLineLocal / UpdateCurrentLinePositionLocal / StopLineLocal funnels
            // through NMapDrawings.QueueOrSendEvent, which ends with UpdateLocalCursor(). Our local
            // drawing mode is None (we never set one), so that lands in the `else` branch and calls
            // StopOverridingCursor() -- which is exactly why the stamp cursor survived the first
            // paste and then reverted to the normal pointer.
            if (Active) ApplyCursor(true);

            Main.Logger.Info($"Pasted '{stamp.Name}' ({stamp.Strokes.Count} stroke(s)) at {anchor}.");
        }
        catch (Exception ex)
        {
            Main.Logger.Error($"Pasting a stamp failed: {ex}");
        }
    }

    /// <summary>
    /// Ask the map screen to drop whatever stock tool is active. Reflection because StopDrawing is
    /// private; a missing method just means there was nothing to stop.
    /// </summary>
    private static void StopStockDrawing(NMapScreen screen)
    {
        try
        {
            HarmonyLib.AccessTools.Method(typeof(NMapScreen), "StopDrawing")?.Invoke(screen, null);
            HarmonyLib.AccessTools.Method(typeof(NMapScreen), "UpdateDrawingButtonStates")
                ?.Invoke(screen, null);
        }
        catch (Exception ex)
        {
            Main.Logger.Warn($"Could not stop the stock drawing tool: {ex.Message}");
        }
    }
}
