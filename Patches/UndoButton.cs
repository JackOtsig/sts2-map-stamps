using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using Sts2Loc;
using Sts2MapStamps.Ui;

namespace Sts2MapStamps.Patches;

/// <summary>
/// Turns the map toolbar's "erase all" button into Undo (ModMenuPage.UndoButton). The game's own button stays, with
/// its place in the row: only its picture, its tip and what a press does change.
/// </summary>
[HarmonyPatch]
internal static class UndoButton
{
    /// <summary>Taken when the map is made, so the picture and what a press does always agree.</summary>
    private static bool _on;

    [HarmonyPostfix, HarmonyPatch(typeof(NMapClearButton), nameof(NMapClearButton._Ready))]
    private static void AfterReady(NMapClearButton __instance)
    {
        _on = ModMenuPage.UndoButton;
        if (!_on) return;
        try
        {
            // The game's tips take their text from its own language files, so ours goes in through the setters.
            var field = AccessTools.Field(typeof(NMapClearButton), "_hoverTip");
            object tip = field.GetValue(__instance)!;
            AccessTools.PropertySetter(typeof(HoverTip), nameof(HoverTip.Title)).Invoke(tip, [L.T("Undo")]);
            AccessTools.PropertySetter(typeof(HoverTip), nameof(HoverTip.Description)).Invoke(tip, [L.T("Take back your last stroke or stamp.")]);
            field.SetValue(__instance, tip);
        }
        catch (Exception ex) { Main.Logger.Warn($"Could not change the undo button's tip: {ex.Message}"); }
        Icons.Apply(__instance, Icons.Undo);
    }

    /// <summary>The game puts the broom back each time.</summary>
    [HarmonyPostfix, HarmonyPatch(typeof(NMapClearButton), "OnFocus")]
    private static void AfterFocus(NMapClearButton __instance) => Draw(__instance);

    [HarmonyPostfix, HarmonyPatch(typeof(NMapClearButton), "OnUnfocus")]
    private static void AfterUnfocus(NMapClearButton __instance) => Draw(__instance);

    private static void Draw(NMapClearButton button)
    {
        if (_on) Icons.Apply(button, Icons.Undo);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(NMapScreen), "OnClearMapDrawingButtonPressed")]
    private static bool InsteadOfClear(NMapScreen __instance)
    {
        if (!_on) return true;
        try
        {
            if (MapUndo.Undo(__instance.Drawings)) SfxCmd.Play("event:/sfx/ui/map/map_erase");
        }
        catch (Exception ex) { Main.Logger.Error($"Undo failed: {ex}"); }
        return false;       // never erase everything from a button that says Undo
    }
}
