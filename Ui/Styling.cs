using Godot;
using MegaCrit.Sts2.addons.mega_text;
using Sts2Ui;
using SharedUi = Sts2Ui.Ui;

namespace Sts2MapStamps.Ui;

/// <summary>
/// The widgets our screens are built from: thin forwards to the shared style (src/Shared/Ui.cs), plus the few
/// helpers the compendium entry needs because it clones a game button. A screen sets
/// <c>Theme = SharedUi.Theme</c> on its root, and the plain Labels, Buttons, LineEdits and CheckBoxes made here
/// take the look from it.
/// </summary>
internal static class Styling
{
    /// <summary>A themed button at its natural size, centred in whatever row or column holds it.</summary>
    internal static Button Button(string text, Action onPressed, Kind kind = Kind.Normal)
    {
        var button = SharedUi.Button(text, onPressed, kind);
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        button.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        return button;
    }

    internal static Label Heading(string text) => SharedUi.Title(text);

    /// <summary>A plain Label, not BBCode: stamp and group names are typed by the player and may hold brackets.</summary>
    internal static Label Body(string text) => SharedUi.Text(text);

    /// <summary>One line of text along the bottom of a tile, cut off where the tile ends.</summary>
    internal static Label Caption(string text, float height)
    {
        var caption = SharedUi.Text(text, small: true);
        caption.AddThemeFontSizeOverride("font_size", 18);
        caption.AutowrapMode = TextServer.AutowrapMode.Off;
        caption.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        caption.AnchorTop = 1f;
        caption.AnchorBottom = 1f;
        caption.AnchorRight = 1f;
        caption.OffsetTop = -height;
        caption.MouseFilter = Control.MouseFilterEnum.Ignore;       // or it eats the tile's clicks
        return caption;
    }

    /// <summary>
    /// The background of a list row or tile. The theme's text-field box rather than its frame: the frame's art
    /// needs far more room than a 100 px tile has.
    /// </summary>
    internal static Control EntryBackground()
    {
        var background = new Panel
        {
            AnchorRight = 1f,
            AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        background.AddThemeStyleboxOverride("panel", SharedUi.Theme.GetStylebox("normal", "LineEdit"));
        return background;
    }

    internal static LineEdit TextBox(string text, string placeholder) => new()
    {
        Text = text,
        PlaceholderText = placeholder,
        SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
    };

    internal static CheckBox Tickbox(string label, bool initial, Action<bool> onToggled, string? tooltip = null)
    {
        var box = new CheckBox
        {
            Text = label,
            ButtonPressed = initial,
            TooltipText = tooltip ?? label,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        box.Toggled += pressed => onToggled(pressed);
        return box;
    }

    // ---- for the compendium entry, which clones a compendium button to match the row it sits in

    /// <summary>Null out `_locKeyPrefix` so RefreshLabels() stops re-applying the original button's text.</summary>
    internal static void ClearLocPrefix(Node node)
    {
        var field = node.GetType().GetField("_locKeyPrefix",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.FlattenHierarchy);
        try { field?.SetValue(node, null); }
        catch (Exception ex) { Main.Logger.Warn($"Could not clear _locKeyPrefix: {ex.Message}"); }
    }

    internal static void SetText(Node root, string text)
    {
        if (FindDescendant<MegaLabel>(root) is { } mega)
        {
            // SetTextAutoSize does layout maths that can object to an empty container; plain text is always safe.
            try { mega.SetTextAutoSize(text); } catch { mega.Text = text; }
            return;
        }
        if (FindDescendant<RichTextLabel>(root) is { } rich) { rich.Text = text; return; }
        if (FindDescendant<Label>(root) is { } plain) { plain.Text = text; return; }
        Main.Logger.Warn($"No label found to set '{text}'.");
    }

    internal static T? FindDescendant<T>(Node root) where T : Node
    {
        foreach (var child in root.GetChildren())
        {
            if (child is T hit) return hit;
            var deeper = FindDescendant<T>(child);
            if (deeper != null) return deeper;
        }
        return null;
    }
}
