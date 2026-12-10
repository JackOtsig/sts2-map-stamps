using HarmonyLib;
using Godot;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using Sts2Loc;

namespace Sts2MapStamps.Patches;

/// <summary>
/// Adds a "Stamps" entry to the compendium, opening the stamp browser. Only without SSMM, which has
/// the stamp pages in its Control Panel (see ModMenuPage).
///
/// Anchor, from NCompendiumSubmenu._Ready():
///     _cardLibraryButton = GetNode&lt;NShortSubmenuButton&gt;("%CardLibraryButton");
///     _cardLibraryButton.Connect(NClickableControl.SignalName.Released, Callable.From&lt;NButton&gt;(OpenCardLibrary));
///     _cardLibraryButton.SetIconAndLocalization("COMPENDIUM_CARD_LIBRARY");
///     _relicCollectionButton = GetNode&lt;NShortSubmenuButton&gt;("%RelicCollectionButton");
///     _potionLabButton       = GetNode&lt;NShortSubmenuButton&gt;("%PotionLabButton");
///
/// We clone %CardLibraryButton and wire our own Released handler. We deliberately do NOT call
/// SetIconAndLocalization: it takes a loc key, and the game throws LocException on a key it does
/// not have (that is what killed an early build of the Ancient Reroll). The clone keeps the card
/// library's icon and we overwrite the visible label text directly instead.
/// </summary>
[HarmonyPatch(typeof(NCompendiumSubmenu), "_Ready")]
internal static class CompendiumButton
{
    private const string ButtonName = "StampsButton";

    internal static bool Resolve(out string? error)
    {
        if (AccessTools.Method(typeof(NCompendiumSubmenu), "_Ready") is null)
        {
            error = "NCompendiumSubmenu._Ready not found";
            return false;
        }
        error = null;
        return true;
    }

    [HarmonyPostfix]
    private static void AddStampsButton(NCompendiumSubmenu __instance)
    {
        try
        {
            if (ModMenuPage.PagesInMenu) return;
            if (__instance.GetNodeOrNull(ButtonName) != null) return;

            // This one button DOES have to clone a compendium button: it sits in the compendium's
            // own bottom row and has to match its neighbours. Our menus get their chrome from the
            // generic popup instead -- see Ui.Styling.
            Control? template = null;
            foreach (var name in new[] { "%RunHistoryButton", "%StatisticsButton",
                                         "%LeaderboardsButton", "%CardLibraryButton" })
            {
                template = __instance.GetNodeOrNull<Control>(name);
                if (template is not null) break;
            }
            if (template is null)
            {
                Main.Logger.Warn("No compendium button to clone; no Stamps entry added.");
                return;
            }

            var parent = template.GetParent();
            if (parent is null) return;

            var button = (Control)template.Duplicate();
            button.Name = ButtonName;
            button.UniqueNameInOwner = false;
            button.TooltipText = L.T("Browse, rename, group and delete your map stamps");

            // The sibling buttons tell us whether this row is laid out automatically or by hand.
            var siblings = parent.GetChildren().OfType<Control>().ToList();
            LogLayoutOnce(parent, siblings);
            if (parent is not Container)
            {
                float spacing = DeduceSpacing(siblings, template);
                float bottomY = siblings.Count > 0 ? siblings.Max(c => c.Position.Y) : template.Position.Y;
                button.Position = new Vector2(template.Position.X, bottomY + spacing);
            }

            // Both NShortSubmenuButton and NCompendiumBottomButton re-apply their label from
            // _locKeyPrefix in RefreshLabels(), including on _Notification(2010)
            // (NOTIFICATION_TRANSLATION_CHANGED) -- so a clone keeps relabelling itself with the
            // original's text until this is cleared. That is why the first Stamps button kept the
            // card library's name.
            Ui.Styling.ClearLocPrefix(button);

            // DO NOT use a generic "find the first TextureRect" here. NCompendiumBottomButton is
            //     BgPanel : Control      <- the button's background art
            //     Icon    : TextureRect
            //     Label   : MegaLabel
            // and a depth-first search finds the TextureRect INSIDE BgPanel first -- hiding it is
            // what left the Stamps button with no background at all. Target "Icon" by name and give
            // it our own glyph, which keeps the background and stops it wearing a borrowed icon.
            if (button.GetNodeOrNull<TextureRect>("Icon") is { } icon)
            {
                if (Ui.Icons.Compendium is { } glyph)
                {
                    icon.Texture = glyph;
                    icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
                    icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
                }
            }
            else
            {
                Main.Logger.Warn("No 'Icon' node on the cloned compendium button; " +
                                 "it will keep the original artwork.");
            }

            parent.AddChild(button);
            Ui.Styling.SetText(button, L.T("Stamps"));

            if (button is NButton clickable)
            {
                clickable.Connect(NClickableControl.SignalName.Released,
                    Callable.From<NButton>(_ => StampScreenToggle(__instance)));
            }
            else
            {
                Main.Logger.Warn("Cloned compendium button is not an NButton; it will not be clickable.");
            }

            Main.Logger.Info($"Added the Stamps button to the compendium ({StampLibrary.Count} stamp(s)).");
        }
        catch (Exception ex)
        {
            // Must never break the stock compendium.
            Main.Logger.Error($"Could not add the Stamps button (compendium unaffected): {ex}");
        }
    }

    private static void StampScreenToggle(NCompendiumSubmenu submenu) =>
        Ui.StampScreen.Toggle(submenu);

    /// <summary>Overwrite the clone's visible text without touching the localization system.</summary>
    private static void SetLabel(Node root, string text)
    {
        foreach (var label in Descendants(root))
        {
            switch (label)
            {
                case RichTextLabel rich: rich.Text = text; return;
                case Label plain: plain.Text = text; return;
            }
        }
        Main.Logger.Warn($"No label found on the cloned compendium button; '{text}' not shown.");
    }

    private static IEnumerable<Node> Descendants(Node root)
    {
        foreach (var child in root.GetChildren())
        {
            yield return child;
            foreach (var deeper in Descendants(child)) yield return deeper;
        }
    }

    private static float DeduceSpacing(List<Control> siblings, Control template)
    {
        var ys = siblings.Select(c => c.Position.Y).Distinct().OrderBy(y => y).ToList();
        if (ys.Count >= 2)
        {
            float gap = ys[1] - ys[0];
            if (gap > 1f) return gap;
        }
        return template.Size.Y > 1f ? template.Size.Y + 8f : 72f;
    }

    private static bool _layoutLogged;

    private static void LogLayoutOnce(Node parent, List<Control> siblings)
    {
        if (_layoutLogged) return;
        _layoutLogged = true;

        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Compendium button row: {parent.Name} : {parent.GetType().Name} " +
                      $"(container={parent is Container})");
        foreach (var c in siblings)
            sb.AppendLine($"   {c.Name} : {c.GetType().Name} pos={c.Position} size={c.Size}");
        Main.Logger.Info(sb.ToString());
    }
}
