using Godot;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Screens.CustomRun;
using MegaCrit.Sts2.addons.mega_text;
using Sts2Loc;

namespace Sts2MapStamps.Ui;

/// <summary>
/// Native widgets for our own screens, harvested from the game's generic popup.
///
/// HOW THIS WORKS, AND WHY IT IS BETTER THAN v0.4:
/// `NGenericPopup.Create()` is public and instantiates the popup scene WITHOUT adding it to the
/// tree, so we can stand one up purely to copy widgets out of it, then throw it away:
///
///     NVerticalPopup "VerticalPopup"
///        Header      : MegaLabel              -> our headings
///        Description : MegaRichTextLabel      -> our body text
///        YesButton   : NPopupYesNoButton      -> our buttons
///        NoButton    : NPopupYesNoButton
///
/// The duplicates we keep are OUR orphan nodes. Nothing in the game owns them, so unlike v0.4 --
/// which cached live compendium nodes and threw ObjectDisposedException the second time the browser
/// opened -- these cannot be freed underneath us. It also means the same chrome is available on the
/// map screen, which has no compendium buttons to borrow from at all.
///
/// WHY NPopupYesNoButton RATHER THAN THE COMPENDIUM BUTTONS (this is the click-offset fix):
/// NCompendiumBottomButton is 280x200 of card-sized artwork. v0.4 cloned it and forced
/// CustomMinimumSize down to roughly 220x46, which left the clickable region and the drawn artwork
/// disagreeing -- so the button had to be clicked above where it appeared. NPopupYesNoButton is
/// already a text button sized for a popup row, so it is used at its NATURAL size and never
/// resized. Hit box and art agree by construction.
///
/// Bonus: NPopupYesNoButton has no `_locKeyPrefix`, so none of the relabelling trouble that forced
/// ClearLocPrefix on the compendium clones, and its SetText takes a plain string -- no LocString,
/// therefore no LocException risk from an unknown key.
/// </summary>
internal static class Styling
{
    private static NPopupYesNoButton? _buttonTemplate;
    private static MegaLabel? _headingTemplate;
    private static MegaRichTextLabel? _bodyTemplate;
    private static NinePatchRect? _panelTemplate;
    private static bool _attempted;
    private static bool _sizeLogged;

    /// <summary>
    /// Stand up a throwaway popup and keep private copies of its widgets. Safe to call repeatedly;
    /// it only does work the first time, or if a template somehow went invalid.
    /// </summary>
    private static void EnsureTemplates()
    {
        if (_attempted && Valid(_buttonTemplate) && Valid(_headingTemplate) && Valid(_bodyTemplate))
            return;

        _attempted = true;

        NGenericPopup? donor = null;
        try
        {
            donor = NGenericPopup.Create();
            if (donor is null)
            {
                Main.Logger.Warn("NGenericPopup.Create returned null; menus will use plain controls.");
                return;
            }

            var vertical = donor.GetNodeOrNull<Control>("VerticalPopup");
            if (vertical is null)
            {
                Main.Logger.Warn("No VerticalPopup in the generic popup; menus will use plain controls.");
                return;
            }

            _buttonTemplate = Copy<NPopupYesNoButton>(vertical, "YesButton");
            _headingTemplate = Copy<MegaLabel>(vertical, "Header");
            _bodyTemplate = Copy<MegaRichTextLabel>(vertical, "Description");

            // The popup's own frame art, reused as the background for list entries. Found by type
            // rather than by name because its node name is not referenced anywhere in the assembly.
            if (FindDescendant<NinePatchRect>(vertical) is { } frame)
            {
                _panelTemplate = (NinePatchRect)frame.Duplicate();
                _panelTemplate.UniqueNameInOwner = false;
            }

            Main.Logger.Info("Captured native popup chrome: " +
                             $"button={(_buttonTemplate is null ? "no" : "yes")} " +
                             $"heading={(_headingTemplate is null ? "no" : "yes")} " +
                             $"body={(_bodyTemplate is null ? "no" : "yes")} " +
                             $"panel={(_panelTemplate is null ? "no" : "yes")}");
        }
        catch (Exception ex)
        {
            Main.Logger.Warn($"Could not harvest popup chrome, falling back to plain controls: {ex.Message}");
        }
        finally
        {
            // Never entered the tree, so this just releases it.
            if (donor is not null && GodotObject.IsInstanceValid(donor)) donor.Free();
        }
    }

    private static T? Copy<T>(Node parent, string childName) where T : Node
    {
        var original = parent.GetNodeOrNull<T>(childName);
        if (original is null)
        {
            Main.Logger.Warn($"Popup chrome missing '{childName}'.");
            return null;
        }

        var copy = (T)original.Duplicate();
        if (copy is Control control) control.UniqueNameInOwner = false;
        return copy;
    }

    private static bool Valid(Node? node) => node is not null && GodotObject.IsInstanceValid(node);

    /// <summary>
    /// A real game button at its natural size. Never resized -- see the class remarks for why that
    /// matters.
    /// </summary>
    /// <param name="primary">
    /// True styles it as the popup's confirm button, false as its dismiss button.
    /// </param>
    internal static Control Button(string text, Action onPressed, bool primary = false)
    {
        EnsureTemplates();

        if (!Valid(_buttonTemplate))
        {
            var fallback = L.Font(new Button { Text = text, CustomMinimumSize = new Vector2(150f, 44f) });
            fallback.Pressed += onPressed;
            return fallback;
        }

        var copy = (NPopupYesNoButton)_buttonTemplate!.Duplicate();
        copy.UniqueNameInOwner = false;
        copy.Visible = true;                 // NoButton ships hidden; YesButton may too
        copy.IsYes = primary;
        copy.TooltipText = text;

        copy.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(_ => onPressed()));

        // SetText goes through _label, which is only resolved in _Ready -- so wait for the tree.
        copy.Ready += () =>
        {
            try
            {
                copy.SetText(text);
                LogButtonSizeOnce(copy);
            }
            catch (Exception ex)
            {
                Main.Logger.Warn($"Could not label the '{text}' button: {ex.Message}");
            }
        };

        return copy;
    }

    /// <summary>A heading in the game's own display font.</summary>
    internal static Control Heading(string text)
    {
        EnsureTemplates();

        if (!Valid(_headingTemplate))
            return Plain(text, 26);

        var copy = (MegaLabel)_headingTemplate!.Duplicate();
        copy.UniqueNameInOwner = false;
        copy.Visible = true;
        copy.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        ForgetPlace(copy);
        copy.AutoSizeEnabled = false;
        copy.AddThemeFontSizeOverride("font_size", 28);
        copy.Ready += () => SetAutoSize(copy, text);
        return copy;
    }

    /// <summary>
    /// A copied label keeps where it was in the popup, which squeezed tile captions to one letter a line, and
    /// fits its font to a box that has no height yet in our containers, which made headings tiny. So its
    /// place is cleared, and Heading and Body set a font size of their own.
    /// </summary>
    private static void ForgetPlace(Control copy)
    {
        copy.AnchorLeft = copy.AnchorTop = copy.AnchorRight = copy.AnchorBottom = 0f;
        copy.OffsetLeft = copy.OffsetTop = copy.OffsetRight = copy.OffsetBottom = 0f;
    }

    /// <summary>One line of text along the bottom of a tile, cut off where the tile ends.</summary>
    internal static Control Caption(string text, float height)
    {
        var caption = Body(text, 17);
        if (caption is RichTextLabel rich)
        {
            rich.FitContent = false;
            rich.ScrollActive = false;
            rich.AutowrapMode = TextServer.AutowrapMode.Off;
        }
        caption.ClipContents = true;
        caption.AnchorTop = 1f;
        caption.AnchorBottom = 1f;
        caption.AnchorRight = 1f;
        caption.OffsetTop = -height;
        caption.MouseFilter = Control.MouseFilterEnum.Ignore;       // or it eats the tile's clicks
        return caption;
    }

    /// <summary>Body text in the game's own body font.</summary>
    internal static Control Body(string text, int fontSize = 22)
    {
        EnsureTemplates();

        if (!Valid(_bodyTemplate))
            return Plain(text, Math.Min(fontSize, 16));

        var copy = (MegaRichTextLabel)_bodyTemplate!.Duplicate();
        copy.UniqueNameInOwner = false;
        copy.Visible = true;
        copy.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        // A RichTextLabel collapses to zero height inside a container unless it is told to size
        // itself to its text. This is the same trap that made the Room Filter headings invisible.
        copy.FitContent = true;
        ForgetPlace(copy);
        copy.AutoSizeEnabled = false;
        copy.AddThemeFontSizeOverride("normal_font_size", fontSize);

        copy.Ready += () => SetAutoSize(copy, text);
        return copy;
    }

    private static Control Plain(string text, int fontSize) => L.Font(new Label
    {
        Text = text,
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        LabelSettings = new LabelSettings
        {
            FontSize = fontSize,
            OutlineSize = 5,
            OutlineColor = new Color(0f, 0f, 0f, 0.9f),
        },
    });

    private static void SetAutoSize(Node label, string text)
    {
        try
        {
            switch (label)
            {
                case MegaLabel mega: mega.SetTextAutoSize(text); return;
                case MegaRichTextLabel rich: rich.SetTextAutoSize(text); return;
            }
        }
        catch
        {
            // SetTextAutoSize does layout maths that can object to an empty container; the plain
            // text assignment below is always safe.
        }

        switch (label)
        {
            case RichTextLabel rich: rich.Text = text; break;
            case Label plain: plain.Text = text; break;
        }
    }

    /// <summary>
    /// One-time proof that the drawn button and its clickable rect agree. A mismatch
    /// here means clicks only land above the button, so it is worth being able to see it.
    /// </summary>
    private static void LogButtonSizeOnce(Control button)
    {
        if (_sizeLogged) return;
        _sizeLogged = true;

        Main.Logger.Info($"Menu button geometry: natural size={button.Size} " +
                         $"customMin={button.CustomMinimumSize} " +
                         $"combinedMin={button.GetCombinedMinimumSize()} " +
                         $"globalRect={button.GetGlobalRect()}");
    }

    /// <summary>
    /// Grey out a button to show it is the page you are already on.
    ///
    /// NClickableControl.Disable() both stops it taking clicks (SetProcessInput(false)) and lets the
    /// button restyle itself through the virtual OnDisable(). It MUST run after the clone is in the
    /// tree: NPopupYesNoButton resolves _hsv and _outline in its _Ready, and OnDisable touches them.
    /// The modulate dim is belt-and-braces, so the state reads even if OnDisable is a no-op.
    /// </summary>
    internal static void MarkAsCurrent(Control button)
    {
        void Apply()
        {
            try
            {
                if (!GodotObject.IsInstanceValid(button)) return;
                if (button is NClickableControl clickable) clickable.Disable();
                button.Modulate = new Color(0.62f, 0.62f, 0.62f);
            }
            catch (Exception ex)
            {
                Main.Logger.Warn($"Could not grey out a tab button: {ex.Message}");
            }
        }

        if (button.IsNodeReady()) Apply();
        else button.Ready += Apply;
    }

    /// <summary>
    /// A background for a list entry, so rows read as panels instead of floating text. Uses the
    /// popup's own frame art when it was harvested, and a flat tint otherwise.
    /// </summary>
    internal static Control EntryBackground()
    {
        EnsureTemplates();

        if (Valid(_panelTemplate))
        {
            var copy = (NinePatchRect)_panelTemplate!.Duplicate();
            copy.UniqueNameInOwner = false;
            copy.Visible = true;
            copy.AnchorRight = 1f;
            copy.AnchorBottom = 1f;
            copy.MouseFilter = Control.MouseFilterEnum.Ignore;
            return copy;
        }

        return new ColorRect
        {
            Color = new Color(1f, 1f, 1f, 0.06f),
            AnchorRight = 1f,
            AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
    }

    /// <summary>
    /// A text field that borrows the game's font. Godot's bare LineEdit looked out
    /// of place next to the native buttons.
    /// </summary>
    internal static LineEdit TextBox(string text, string placeholder)
    {
        EnsureTemplates();

        var box = new LineEdit
        {
            Text = text,
            PlaceholderText = placeholder,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0f, 40f),
        };

        if (HeadingFont() is { } font) box.AddThemeFontOverride("font", font);
        box.AddThemeFontSizeOverride("font_size", 18);
        box.AddThemeColorOverride("font_color", new Color(0.96f, 0.94f, 0.88f));
        box.AddThemeColorOverride("font_placeholder_color", new Color(0.75f, 0.72f, 0.64f, 0.7f));

        // A dark inset so the field reads as a field without inventing fake chrome.
        var normal = new StyleBoxFlat
        {
            BgColor = new Color(0f, 0f, 0f, 0.45f),
            BorderColor = new Color(0.62f, 0.55f, 0.38f, 0.75f),
            ContentMarginLeft = 10f, ContentMarginRight = 10f,
            ContentMarginTop = 4f, ContentMarginBottom = 4f,
        };
        normal.SetBorderWidthAll(2);
        normal.SetCornerRadiusAll(3);
        box.AddThemeStyleboxOverride("normal", normal);

        var focused = (StyleBoxFlat)normal.Duplicate();
        focused.BorderColor = new Color(0.95f, 0.82f, 0.45f);
        box.AddThemeStyleboxOverride("focus", focused);

        // After the heading-font override above: in Chinese this swaps in the game's CJK font,
        // which the borrowed (English) heading font lacks. Typed names can be Chinese too.
        return L.Font(box);
    }

    /// <summary>The font the game's own headings use, if we can get at it.</summary>
    private static Font? HeadingFont()
    {
        try
        {
            if (Valid(_headingTemplate))
            {
                if (_headingTemplate!.LabelSettings?.Font is { } fromSettings) return fromSettings;
                if (_headingTemplate.GetThemeFont("font") is { } fromTheme) return fromTheme;
            }
        }
        catch (Exception ex)
        {
            Main.Logger.Warn($"Could not borrow the game font: {ex.Message}");
        }
        return null;
    }

    /// <summary>
    /// A real game tickbox, instantiated from the Custom Run screen's modifier row -- the same
    /// widget the Room Filter's 147 toggles use.
    ///
    /// Two traps, both learned there: the caption lives on a MegaRichTextLabel at "%Description"
    /// (NOT a Label), and NRunModifierTickbox._Ready() forces IsTicked = false at the very end --
    /// so the initial value has to be applied after it is in the tree.
    /// </summary>
    internal static Control Tickbox(string label, bool initial, Action<bool> onToggled,
                                    string? tooltip = null)
    {
        try
        {
            var scene = GD.Load<PackedScene>("res://scenes/screens/custom_run/modifier_tickbox.tscn");
            if (scene is null) throw new InvalidOperationException("tickbox scene not found");

            // Modifier stays null on purpose: _Ready() guards on `if (Modifier != null)`.
            var box = scene.Instantiate<NRunModifierTickbox>(PackedScene.GenEditState.Disabled);
            box.CustomMinimumSize = new Vector2(box.CustomMinimumSize.X, 46f);
            // Without room to grow, the label is 1 px wide and hundreds high.
            box.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            box.TooltipText = tooltip ?? label;

            box.Ready += () =>
            {
                try
                {
                    if (box.GetNodeOrNull<MegaRichTextLabel>("%Description") is { } caption)
                        caption.Text = label;

                    box.IsTicked = initial;     // after _Ready, which resets it
                }
                catch (Exception ex)
                {
                    Main.Logger.Warn($"Could not set up the '{label}' tickbox: {ex.Message}");
                }
            };

            box.Connect(NClickableControl.SignalName.Released,
                Callable.From<NButton>(_ => onToggled(box.IsTicked)));

            return box;
        }
        catch (Exception ex)
        {
            Main.Logger.Warn($"Falling back to a plain checkbox for '{label}': {ex.Message}");

            var fallback = L.Font(new CheckBox
            {
                Text = label,
                ButtonPressed = initial,
                TooltipText = tooltip ?? label,
            });
            fallback.Toggled += pressed => onToggled(pressed);
            return fallback;
        }
    }

    /// <summary>
    /// Null out `_locKeyPrefix` so RefreshLabels() stops re-applying the original button's text.
    /// Still needed for the compendium entry, which has to clone a compendium button to match the
    /// row it sits in.
    /// </summary>
    internal static void ClearLocPrefix(Node node)
    {
        var field = node.GetType().GetField("_locKeyPrefix",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.FlattenHierarchy);
        try { field?.SetValue(node, null); }
        catch (Exception ex) { Main.Logger.Warn($"Could not clear _locKeyPrefix: {ex.Message}"); }
    }

    /// <summary>Hide a cloned button's icon, so it does not wear the original's artwork.</summary>
    internal static void HideIcon(Node node)
    {
        var icon = FindDescendant<TextureRect>(node);
        if (icon is not null) icon.Visible = false;
    }

    internal static void SetText(Node root, string text)
    {
        if (FindDescendant<MegaLabel>(root) is { } mega) { SetAutoSize(mega, text); return; }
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
