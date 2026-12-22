using Godot;
using Sts2Loc;
using Sts2Ui;
using SharedUi = Sts2Ui.Ui;

namespace Sts2MapStamps.Ui;

/// <summary>
/// The stamp screen, opened from SSMM's Control Panel, or from the compendium without SSMM: a permanent header of three tabs over a swappable
/// body. Replaces v0.5's StampBrowser.
///
/// WHY IT IS BUILT FROM STOCK GODOT NODES, not a custom class:
///   * `NModalContainer.Add(Node)` does `OpenModal = (IScreenContext)modalToCreate` -- a HARD cast
///     -- so a modal has to implement IScreenContext, i.e. be our own Node subclass.
///   * Our csproj uses Microsoft.NET.Sdk, so Godot's source generators do not run and defining a
///     new Godot node type is not safe here.
///   So the panel is composed from built-in types and parented directly to the screen that opened
///   it. The look comes from the shared style: the root carries its theme, the content sits in its frame.
///
/// The tab buttons are always visible; the current tab's is the primary (highlighted) kind and does nothing when
/// pressed. CLOSE is the cancel kind and answers Escape and the controller's back button.
/// </summary>
internal static class StampScreen
{
    private const string PanelName = "Sts2StampScreen";
    private const string LayerName = "Sts2StampLayer";
    private static EscapeGuard? _layerGuard;

    /// <summary>Over SSMM's panel (85), which stays open underneath and is what closing goes back to.</summary>
    private const int LayerAboveMenu = 86;

    internal enum Tab { NewStamp, Stamps, Groups, Emoji }

    /// <summary>Survives a rebuild, so editing something does not throw you back to a default tab.</summary>
    private static Tab _tab = Tab.Stamps;

    internal static void Toggle(Control parent)
    {
        var existing = Find(parent);
        if (existing is not null) { Dismiss(existing); return; }

        Open(parent);
    }

    /// <summary>Open a tab over whatever is on screen, on a layer of its own that goes when it's closed.</summary>
    internal static void OpenOnTop(Tab tab)
    {
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        if (root.GetNodeOrNull(LayerName) is { } old) { root.RemoveChild(old); old.QueueFree(); }

        var layer = new CanvasLayer { Name = LayerName, Layer = LayerAboveMenu, ProcessMode = Node.ProcessModeEnum.Always };
        // Sized by hand: anchors don't size a control right under a CanvasLayer here.
        var host = new Control { Size = root.GetVisibleRect().Size };
        layer.AddChild(host);
        root.AddChild(layer);

        // Escape closes this and nothing under it: a shortcut is asked before the game's and SSMM's keys.
        var escape = new Button
        {
            Shortcut = new Shortcut { Events = [new InputEventKey { Keycode = Key.Escape }] },
            FocusMode = Control.FocusModeEnum.None,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Modulate = Colors.Transparent,
        };
        escape.Pressed += () => { if (_layerGuard is { } guard) guard.Escaped(); else layer.QueueFree(); };
        host.AddChild(escape);
        // The game also turns Escape into back actions, which would reach the map's Back button under us.
        _layerGuard?.Release();
        _layerGuard = EscapeGuard.Take(root, () => { if (GodotObject.IsInstanceValid(layer)) layer.QueueFree(); });

        Show(host, tab);
    }

    private static void Close(Control parent, Control panel)
    {
        if (parent.GetParent() is CanvasLayer layer && layer.Name == LayerName) { layer.QueueFree(); _layerGuard?.Release(); _layerGuard = null; }
        else Dismiss(panel);
    }

    private static void Open(Control parent)
    {
        try
        {
            parent.AddChild(Build(parent));
        }
        catch (Exception ex)
        {
            Main.Logger.Error($"Could not open the stamp screen: {ex}");
        }
    }

    /// <summary>Close and rebuild in place, keeping the current tab. Used after any edit.</summary>
    internal static void Rebuild(Control parent)
    {
        if (Find(parent) is { } open) Dismiss(open);
        if (GodotObject.IsInstanceValid(parent)) Open(parent);
    }

    internal static void Show(Control parent, Tab tab)
    {
        _tab = tab;
        Rebuild(parent);
    }

    /// <summary>
    /// THE "OPENS ONLY ONCE" BUG, half one. A node that is mid-QueueFree still answers GetNodeOrNull
    /// until the frame ends, so the old code saw the dying panel and reported the screen as already
    /// open -- so reopening did nothing. Reject anything invalid or already queued for deletion.
    ///
    /// (Half two was in Styling, which used to cache live compendium nodes; those are freed with
    /// that screen, which is where the ObjectDisposedException came from. Nothing is borrowed now.)
    /// </summary>
    private static Control? Find(Node parent)
    {
        var node = parent.GetNodeOrNull<Control>(PanelName);
        if (node is null || !GodotObject.IsInstanceValid(node) || node.IsQueuedForDeletion())
            return null;
        return node;
    }

    /// <summary>Detach before freeing, so an immediate rebuild cannot collide with it by name.</summary>
    private static void Dismiss(Control panel)
    {
        panel.GetParent()?.RemoveChild(panel);
        panel.QueueFree();
    }

    private static Control Build(Control parent)
    {
        var panel = new Control
        {
            Name = PanelName,
            AnchorRight = 1f,
            AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Stop,
            Theme = SharedUi.Theme,
        };

        panel.AddChild(new ColorRect
        {
            Color = SharedUi.Backdrop,
            AnchorRight = 1f,
            AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });

        // Wider than the 1000 px column it holds, by the frame's margins.
        var frame = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.05f, AnchorBottom = 0.95f,
            OffsetLeft = -560f, OffsetRight = 560f,
        };
        panel.AddChild(frame);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", SharedUi.Gap);
        frame.AddChild(column);

        column.AddChild(BuildHeader(parent));

        var body = new VBoxContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        column.AddChild(body);

        switch (_tab)
        {
            case Tab.NewStamp: body.AddChild(StampPad.BuildEmbedded(parent)); break;
            case Tab.Groups:   body.AddChild(GroupsTab.Build(parent)); break;
            case Tab.Emoji:
                body.AddChild(EmojiGrid.Build((emoji, _) =>
                {
                    if (StampLibrary.AddEmoji(emoji) is { } stamp)
                        SharedUi.Toast(parent, L.F("Saved {0} to your stamps.", stamp.Name));
                }, L.T("Click an emoji to save it to your stamps. Then you can put it in groups."),
                () => { if (parent.GetParent() is CanvasLayer && _layerGuard is { } guard) guard.Escaped(); else Close(parent, panel); }));
                break;
            default:           body.AddChild(StampsTab.Build(parent)); break;
        }

        var close = Styling.Button(L.T("Close"), () => Close(parent, panel), Kind.Cancel);
        SharedUi.BackOn(close);
        column.AddChild(close);

        return panel;
    }

    /// <summary>The always-visible tab strip.</summary>
    private static Control BuildHeader(Control parent)
    {
        var header = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 56f) };

        header.AddChild(TabButton(parent, L.T("New Stamp"), Tab.NewStamp));
        header.AddChild(TabButton(parent, L.T("Stamps"), Tab.Stamps));
        header.AddChild(TabButton(parent, L.T("Groups"), Tab.Groups));
        header.AddChild(TabButton(parent, L.T("Emoji"), Tab.Emoji));

        return header;
    }

    private static Control TabButton(Control parent, string label, Tab tab)
    {
        bool current = _tab == tab;

        var button = Styling.Button(label, () =>
        {
            if (current) return;
            _tab = tab;
            Rebuild(parent);
        }, current ? Kind.Primary : Kind.Normal);

        button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return button;
    }
}
