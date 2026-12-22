using Godot;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using Sts2Loc;
using Sts2Ui;
using SharedUi = Sts2Ui.Ui;

namespace Sts2MapStamps.Ui;

/// <summary>
/// The stamp picker, opened from the map toolbar: a grid of small previews, grouped exactly as the
/// browser groups them. Clicking one selects it AND arms the paster, so the flow is
/// "pick -> click the map" with no second button press.
///
/// Tiles are clickable Controls rather than cloned game buttons on purpose: the only button art on
/// the map screen is the 60px toolbar icon, which cannot hold a preview. The tile frame + hover
/// highlight is drawn instead, so this stays readable without inventing fake chrome.
/// </summary>
internal static class StampSelector
{
    private const string PanelName = "Sts2StampSelector";
    private const float GroupTileSize = 104f;

    private static EscapeGuard? _guard;

    /// <summary>The picker shows the emoji tab; remembered between openings.</summary>
    private static bool _emojiTab;

    /// <summary>As many as fit where five of the default 128 px do.</summary>
    private static int Columns => 5 * 128 / ModMenuPage.PreviewSize;

    internal static void Toggle(NMapScreen screen, Control toolbar)
    {
        var existing = Find(screen);
        if (existing is not null) { Dismiss(existing); return; }

        try
        {
            var panel = Build(screen, toolbar);
            screen.AddChild(panel);
            // Escape closes the picker, and only the picker (a Back shortcut would let the map close too).
            _guard = EscapeGuard.Take(screen, () => { if (GodotObject.IsInstanceValid(panel)) Dismiss(panel); });
        }
        catch (Exception ex)
        {
            Main.Logger.Error($"Could not open the stamp selector: {ex}");
        }
    }

    /// <summary>
    /// A panel that is mid-QueueFree still answers GetNodeOrNull, which is what made the compendium
    /// browser throw ObjectDisposedException on its second open. Treat a dying panel as absent.
    /// </summary>
    private static Control? Find(Node parent)
    {
        var node = parent.GetNodeOrNull<Control>(PanelName);
        if (node is null || !GodotObject.IsInstanceValid(node) || node.IsQueuedForDeletion())
            return null;
        return node;
    }

    private static void Dismiss(Control panel)
    {
        _guard?.Release();
        _guard = null;
        panel.GetParent()?.RemoveChild(panel);
        panel.QueueFree();
    }

    private static Control Build(NMapScreen screen, Control toolbar)
    {
        var panel = new Control
        {
            Name = PanelName,
            AnchorRight = 1f,
            AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Stop,     // click-off to dismiss
            Theme = SharedUi.Theme,
        };
        panel.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true }) Dismiss(panel);
        };

        panel.AddChild(new ColorRect
        {
            Color = SharedUi.Backdrop,
            AnchorRight = 1f, AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });

        // The frame takes clicks, so only a click outside it dismisses. Wider than the 800 px column, by its margins.
        var frame = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.1f, AnchorBottom = 0.9f,
            OffsetLeft = -460f, OffsetRight = 460f,
        };
        panel.AddChild(frame);

        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Pass };
        column.AddThemeConstantOverride("separation", 8);
        frame.AddChild(column);

        column.AddChild(Styling.Heading(L.T("Choose What to Paste")));

        var tabs = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        tabs.AddThemeConstantOverride("separation", 12);
        foreach (var (label, emoji) in new[] { (L.T("My Stamps"), false), (L.T("Emoji"), true) })
            tabs.AddChild(Styling.Button(label, () =>
            {
                if (_emojiTab == emoji) return;
                _emojiTab = emoji;
                Dismiss(panel);
                Toggle(screen, toolbar);
            }, _emojiTab == emoji ? Kind.Primary : Kind.Normal));
        column.AddChild(tabs);

        if (_emojiTab)
        {
            column.AddChild(EmojiGrid.Build((emoji, save) =>
            {
                if (save)
                {
                    if (StampLibrary.AddEmoji(emoji) is { } stamp)
                        SharedUi.Toast(screen, L.F("Saved {0} to your stamps.", stamp.Name));
                    return;
                }
                StampLibrary.UseEmoji(emoji);
                Main.Logger.Info($"Loaded emoji :{emoji.Name}: for pasting.");
                Picked(panel, screen, toolbar);
            }, L.T("Click to paste. Right-click to save it to your stamps."),
            () => { if (_guard is { } guard) guard.Escaped(); else Dismiss(panel); }));

            var closeEmoji = Styling.Button(L.T("Close"), () => Dismiss(panel), Kind.Cancel);
            column.AddChild(closeEmoji);
            return panel;
        }
        column.AddChild(Styling.Body(ModMenuPage.PagesInMenu
            ? L.F("Loaded: {0}. Groups are set up under Mods in the pause menu.", StampLibrary.PasteTargetName)
            : L.F("Loaded: {0}. Groups are set up in the compendium, under Stamps.", StampLibrary.PasteTargetName)));

        if (StampLibrary.Count == 0)
        {
            column.AddChild(Styling.Body(ModMenuPage.PagesInMenu
                ? L.T("You have no stamps yet. Draw on the map and press Save Drawing below, or open " +
                      "Mods in the pause menu to draw one on a blank pad.")
                : L.T("You have no stamps yet. Draw on the map and press Save Drawing below, or open " +
                      "Stamps in the compendium to draw one on a blank pad.")));
        }

        // Groups are paste material too, so they are loadable here rather than only from the
        // compendium -- switching set mid-run should not mean leaving the map.
        if (StampLibrary.Groups.Count > 0)
        {
            column.AddChild(Styling.Body(L.T("Groups:")));

            var groupStrip = new ScrollContainer
            {
                CustomMinimumSize = new Vector2(0f, GroupTileSize + 34f),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
            };
            column.AddChild(groupStrip);

            var groupRow = new HBoxContainer();
            groupStrip.AddChild(groupRow);

            foreach (var group in StampLibrary.Groups.ToList())
            {
                var captured = group;
                var members = StampLibrary.MembersOf(captured);
                if (members.Count == 0) continue;

                bool chosen = ReferenceEquals(StampLibrary.SelectedGroup, captured);

                // The group's first member stands in as its icon, as on the groups page.
                groupRow.AddChild(Tiles.StampTile(members[0], GroupTileSize, chosen, () =>
                {
                    StampLibrary.UseGroup(captured);
                    Main.Logger.Info($"Loaded group '{captured.Name}' " +
                                     $"({members.Count} stamp(s), " +
                                     $"{(captured.Randomize ? "random" : "in order")}).");
                    Picked(panel, screen, toolbar);
                }, captionOverride: $"{captured.Name} ({members.Count})"));
            }
        }

        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        column.AddChild(scroll);

        var list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(list);

        foreach (var group in StampLibrary.ByGroup())
        {
            if (group.Stamps.Count == 0) continue;
            list.AddChild(Styling.Heading(group.Group));

            var grid = new GridContainer { Columns = Columns };
            list.AddChild(grid);

            foreach (var stamp in group.Stamps)
            {
                var captured = stamp;
                bool chosen = StampLibrary.SelectedGroup is null &&
                              ReferenceEquals(StampLibrary.Selected, captured);

                grid.AddChild(Tiles.StampTile(captured, ModMenuPage.PreviewSize, chosen, () =>
                {
                    StampLibrary.Selected = captured;
                    Main.Logger.Info($"Selected '{captured.Name}'.");
                    Picked(panel, screen, toolbar);
                }));
            }
        }

        var buttons = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 52f), Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 24);
        column.AddChild(buttons);

        // Cancel on the left, like the game's popups.
        var close = Styling.Button(L.T("Close"), () => Dismiss(panel), Kind.Cancel);
        buttons.AddChild(close);

        // Keeps "save what I just drew" available now that the toolbar is down to two buttons.
        buttons.AddChild(Styling.Button(L.T("Save Drawing"), () =>
        {
            SaveCurrentDrawing();
            Dismiss(panel);
            Toggle(screen, toolbar);        // reopen so the new stamp shows up
        }, Kind.Primary));

        return panel;
    }

    /// <summary>Picking arms the paster, unless that's turned off. One already armed is armed again, for its hint.</summary>
    private static void Picked(Control panel, NMapScreen screen, Control toolbar)
    {
        Dismiss(panel);
        if (ModMenuPage.PasteOnPick || PasteMode.Active) PasteMode.Enter(screen, toolbar);
    }

    /// <summary>Promote whatever the player has drawn on the map into a new stamp.</summary>
    internal static void SaveCurrentDrawing()
    {
        try
        {
            // 0.6.1: read the drawing as it actually looks on the map (erasing applied, full
            // detail). The recorder's copy is only the fallback. See MapLineReader.
            var drawings = MegaCrit.Sts2.Core.Nodes.Screens.Map.NMapScreen.Instance?.Drawings;
            var strokes = (drawings is null ? null : MapLineReader.TryRead(drawings))
                          ?? Patches.DrawingRecorder.Snapshot();
            var stamp = StampLibrary.Add(strokes);
            if (stamp is null)
            {
                Main.Logger.Info("Nothing to save -- draw something on the map first.");
                return;
            }

            StampLibrary.Selected = stamp;
            Main.Logger.Info($"Saved '{stamp.Name}': {stamp.Strokes.Count} stroke(s), " +
                             $"{stamp.PointCount} point(s) -> {StampLibrary.FilePath}");
        }
        catch (Exception ex)
        {
            Main.Logger.Error($"Saving a stamp failed: {ex}");
        }
    }
}
