using HarmonyLib;
using Godot;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using Sts2MapStamps.Ui;
using Sts2Loc;

namespace Sts2MapStamps.Patches;

/// <summary>
/// Adds a stamp selector and a stamp paster to the map's existing drawing toolbar.
///
/// Anchors, from NMapScreen._Ready():
///     Drawings           = GetNode&lt;NMapDrawings&gt;("TheMap/Drawings");   // public property
///     _drawingTools      = GetNode&lt;Control&gt;("%DrawingTools");
///     _mapDrawingButton  = GetNode&lt;NMapDrawButton&gt;("%DrawButton");
///     _mapErasingButton  = GetNode&lt;NMapEraseButton&gt;("%EraseButton");
///     _mapClearButton    = GetNode&lt;NMapClearButton&gt;("%ClearButton");
///
/// WHERE v0.3.0 WENT WRONG: it drew a second bar over the first. The .tscn is not in the
/// decompiled assembly, so a one-time runtime dump was the only way to see the real shape:
///
///     DrawingTools : NinePatchRect pos=(56, 972) size=(208, 68)     &lt;- the BAR ARTWORK
///        HBoxContainer : HBoxContainer pos=(10, 4) size=(188, 60)   &lt;- where buttons actually live
///
/// %DrawingTools is the nine-patch background, not the button row. Adding clones to it made them
/// siblings of the row, hand-positioned past its right edge, each dragging the bar texture along --
/// hence a second bar. Buttons must be parented to the inner HBoxContainer, which then lays them
/// out for us (no manual positions at all), and the nine-patch has to be widened to cover them.
///
/// The stock buttons' behaviour lives in NMapScreen's handlers rather than in the button classes,
/// so a clone has no side effects of its own -- unlike NFastModeTickbox, which writes a setting on
/// click. Connecting an extra Released handler to the stock buttons is additive, not a replacement.
/// </summary>
[HarmonyPatch(typeof(NMapScreen), "_Ready")]
internal static class MapToolbarButtons
{
    private const string SelectButtonName = "StampSelectButton";
    private const string PasteButtonName = "StampPasteButton";

    internal static bool Resolve(out string? error)
    {
        if (AccessTools.Method(typeof(NMapScreen), "_Ready") is null)
        {
            error = "NMapScreen._Ready not found";
            return false;
        }
        error = null;
        return true;
    }

    [HarmonyPostfix]
    private static void AddStampButtons(NMapScreen __instance)
    {
        try
        {
            if (!ModMenuPage.ShowButtons) return;

            // A fresh map screen each run, so look inside this instance rather than a cached node.
            if (__instance.FindChild(SelectButtonName, recursive: true, owned: false) != null) return;

            var bar = __instance.GetNodeOrNull<Control>("%DrawingTools");
            var template = __instance.GetNodeOrNull<NMapDrawButton>("%DrawButton");
            if (bar is null || template is null)
            {
                Main.Logger.Warn("Map drawing toolbar not found (%DrawingTools / %DrawButton); " +
                                 "no stamp buttons added.");
                return;
            }

            // The stock buttons' own parent IS the row, whatever it is called. Taking it from the
            // template rather than hunting for a node named HBoxContainer means this survives a
            // scene reshuffle.
            var row = template.GetParent() as Control ?? bar;
            LogToolbarLayout(bar, row);

            var select = Clone(template, SelectButtonName,
                L.T("Choose which stamp to paste"), Icons.Select);
            var paste = Clone(template, PasteButtonName,
                L.T("Paste the selected stamp -- then click anywhere on the map"), Icons.Paste);

            row.AddChild(select);
            row.AddChild(paste);

            // Grow the nine-patch so the two extra buttons sit on bar artwork instead of hanging
            // off its right edge. The row keeps the scene's own padding on both sides.
            Widen(bar, row, template, added: 2);

            select.Connect(NClickableControl.SignalName.Released,
                Callable.From<NButton>(_ => StampSelector.Toggle(__instance, bar)));
            paste.Connect(NClickableControl.SignalName.Released,
                Callable.From<NButton>(_ => PasteMode.Toggle(__instance, bar)));

            PasteMode.BindButton(paste);

            // Picking up a stock tool must disarm ours, or the overlay would swallow the clicks
            // that NMapDrawingInput is waiting for.
            // Undo isn't a tool: undoing a paste and pasting again shouldn't need re-arming.
            foreach (var name in new[] { "%DrawButton", "%EraseButton", "%ClearButton" })
            {
                if (name == "%ClearButton" && ModMenuPage.UndoButton) continue;
                if (__instance.GetNodeOrNull<NButton>(name) is not { } stock) continue;
                stock.Connect(NClickableControl.SignalName.Released,
                    Callable.From<NButton>(_ => PasteMode.Exit()));
            }

            // Leaving the map tears the overlay down with the screen, but the static reference
            // would survive; clear it so Active cannot report a freed node.
            __instance.TreeExiting += PasteMode.Exit;

            Main.Logger.Info($"Added the stamp selector and paster to the map toolbar " +
                             $"({StampLibrary.Count} stamp(s) in the library).");
        }
        catch (Exception ex)
        {
            // A failure here must leave the stock map screen working.
            Main.Logger.Error($"Could not add stamp buttons (map screen unaffected): {ex}");
        }
    }

    /// <summary>
    /// Widen the bar artwork (and the row, if the scene sized it by hand) to fit
    /// <paramref name="added"/> more buttons.
    /// </summary>
    private static void Widen(Control bar, Control row, Control template, int added)
    {
        float button = template.Size.X > 1f ? template.Size.X : 60f;
        float separation = row is HBoxContainer box ? box.GetThemeConstant("separation") : 4f;
        float extra = added * (button + separation);

        bar.CustomMinimumSize = new Vector2(bar.Size.X + extra, bar.CustomMinimumSize.Y);
        bar.Size = new Vector2(bar.Size.X + extra, bar.Size.Y);

        // If the row is anchored it follows the parent; if the scene gave it a fixed size it does
        // not, so set it either way. Harmless when anchors already cover it.
        if (!Mathf.IsZeroApprox(row.Size.X) && row != bar)
            row.Size = new Vector2(row.Size.X + extra, row.Size.Y);

        Main.Logger.Info($"Widened the drawing bar by {extra}px for {added} stamp button(s) " +
                         $"(button={button}, separation={separation}).");
    }

    private static NMapDrawButton Clone(NMapDrawButton template, string name, string tooltip,
                                        Texture2D? icon)
    {
        var copy = (NMapDrawButton)template.Duplicate();
        copy.Name = name;
        // Without this the clone also answers to %DrawButton, so NMapScreen's own GetNode could
        // pick ours up instead of the real one.
        copy.UniqueNameInOwner = false;
        copy.TooltipText = tooltip;

        // The clone would otherwise wear the pencil icon, which is what made all the stamp buttons
        // look like duplicates of the draw tool.
        Icons.Apply(copy, icon);
        return copy;
    }

    private static bool _layoutLogged;

    /// <summary>
    /// One-time dump of the toolbar's real layout. The .tscn is not in the decompiled assembly, so
    /// this is the only way to see node types, parenting, positions and sizes. This dump is what
    /// identified the nine-patch/HBoxContainer split above -- keep it.
    /// </summary>
    private static void LogToolbarLayout(Control bar, Control row)
    {
        if (_layoutLogged) return;
        _layoutLogged = true;

        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Drawing bar: {bar.Name} : {bar.GetType().Name} pos={bar.Position} " +
                      $"size={bar.Size} container={bar is Container}");
        sb.AppendLine($"Button row: {row.Name} : {row.GetType().Name} pos={row.Position} " +
                      $"size={row.Size} container={row is Container}");
        foreach (var child in row.GetChildren().OfType<Control>())
            sb.AppendLine($"   {child.Name} : {child.GetType().Name} pos={child.Position} " +
                          $"size={child.Size} visible={child.Visible}");
        Main.Logger.Info(sb.ToString());
    }
}
