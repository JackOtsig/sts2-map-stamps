using Godot;
using Sts2Loc;

namespace Sts2MapStamps.Ui;

/// <summary>
/// The GROUPS tab. Three bands, top to bottom:
///
///   1. A second header: one tile per group, then a "+" tile. Clicking "+" makes a new group and
///      selects it, and the "+" shifts right to sit after the new tile.
///   2. A controls row for the selected group: rename, USE GROUP, DELETE GROUP, and the Randomize
///      tickbox.
///   3. The body: every stamp as an icon, like the in-game collection screens. Clicking a stamp
///      toggles its membership of the selected group, so you can sit on one group and click all the
///      hearts you have drawn.
///
/// A group is paste material in its own right. With Randomize off, successive pastes walk the
/// members in order and loop; with it on, each paste picks a member at random. See
/// StampLibrary.NextPaste.
/// </summary>
internal static class GroupsTab
{
    private const float GroupTileSize = 108f;
    private const float StampTileSize = 118f;
    private const int Columns = 7;

    /// <summary>Which group the page is editing. Not persisted; it is a cursor, not a setting.</summary>
    private static string? _editing;

    private static StampLibrary.StampGroup? Current
    {
        get
        {
            if (_editing is not null && StampLibrary.FindGroup(_editing) is { } found) return found;
            return StampLibrary.Groups.Count > 0 ? StampLibrary.Groups[0] : null;
        }
    }

    internal static Control Build(Control parent)
    {
        var root = new VBoxContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };

        root.AddChild(BuildGroupHeader(parent));

        var group = Current;
        if (group is null)
        {
            root.AddChild(Styling.Body(L.T(
                "No groups yet. Press + above to make one, then click stamps below to add them. " +
                "A group can be pasted as a set: in order, or at random.")));
            return root;
        }

        root.AddChild(BuildControls(parent, group));
        root.AddChild(BuildRandomizeNote(group));
        root.AddChild(BuildStampGrid(parent, group));

        return root;
    }

    // ------------------------------------------------------------------ band 1: the group header

    private static Control BuildGroupHeader(Control parent)
    {
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(0f, GroupTileSize + 34f),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };

        var strip = new HBoxContainer();
        scroll.AddChild(strip);

        var current = Current;
        foreach (var group in StampLibrary.Groups.ToList())
            strip.AddChild(BuildGroupTile(parent, group, ReferenceEquals(group, current)));

        // The "+" always comes last, so it moves right as groups are added.
        strip.AddChild(BuildAddTile(parent));

        return scroll;
    }

    private static Control BuildGroupTile(Control parent, StampLibrary.StampGroup group, bool selected)
    {
        var members = StampLibrary.MembersOf(group);

        var tile = new Control
        {
            CustomMinimumSize = new Vector2(GroupTileSize, GroupTileSize + 28f),
            MouseFilter = Control.MouseFilterEnum.Stop,
            TooltipText = (members.Count == 1, group.Randomize) switch
            {
                (true, true)   => L.F("{0} - {1} stamp, random order", group.Name, members.Count),
                (true, false)  => L.F("{0} - {1} stamp, in order", group.Name, members.Count),
                (false, true)  => L.F("{0} - {1} stamps, random order", group.Name, members.Count),
                (false, false) => L.F("{0} - {1} stamps, in order", group.Name, members.Count),
            },
        };

        var background = Styling.EntryBackground();
        background.OffsetBottom = -28f;
        tile.AddChild(background);

        var tint = new ColorRect
        {
            Color = selected ? new Color(0.88f, 0.74f, 0.33f, 0.34f) : new Color(1f, 1f, 1f, 0f),
            AnchorRight = 1f, AnchorBottom = 1f, OffsetBottom = -28f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        tile.AddChild(tint);

        // A group's icon is its first member, so the strip is scannable at a glance.
        if (members.Count > 0)
            tile.AddChild(Tiles.Preview(members[0], GroupTileSize - 20f, new Vector2(10f, 10f)));

        var caption = Styling.Body($"{group.Name}  ({members.Count})");
        caption.AnchorTop = 1f;
        caption.AnchorBottom = 1f;
        caption.AnchorRight = 1f;
        caption.OffsetTop = -28f;
        caption.MouseFilter = Control.MouseFilterEnum.Ignore;
        if (caption is RichTextLabel rich) rich.ClipContents = true;
        tile.AddChild(caption);

        tile.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
                return;

            _editing = group.Name;
            StampScreen.Rebuild(parent);
        };

        return tile;
    }

    private static Control BuildAddTile(Control parent)
    {
        var tile = new Control
        {
            CustomMinimumSize = new Vector2(GroupTileSize, GroupTileSize + 28f),
            MouseFilter = Control.MouseFilterEnum.Stop,
            TooltipText = L.T("Create a new group"),
        };

        var background = Styling.EntryBackground();
        background.OffsetBottom = -28f;
        tile.AddChild(background);

        var plus = Styling.Heading("+");
        plus.AnchorRight = 1f;
        plus.AnchorBottom = 1f;
        plus.OffsetBottom = -28f;
        plus.MouseFilter = Control.MouseFilterEnum.Ignore;
        tile.AddChild(plus);

        tile.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
                return;

            var group = StampLibrary.CreateGroup();
            _editing = group.Name;
            Main.Logger.Info($"Created '{group.Name}'.");
            StampScreen.Rebuild(parent);
        };

        return tile;
    }

    // ------------------------------------------------------------------ band 2: group controls

    private static Control BuildControls(Control parent, StampLibrary.StampGroup group)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 56f) };

        var name = Styling.TextBox(group.Name, L.T("group name"));
        // Narrower than the default: it only ever holds a short name, and at full width it pushed
        // the buttons and the tickbox off to the right.
        name.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        name.CustomMinimumSize = new Vector2(240f, 40f);
        name.TextSubmitted += text =>
        {
            if (StampLibrary.RenameGroup(group, text))
            {
                _editing = group.Name;
                Main.Logger.Info($"Renamed a group to '{group.Name}'.");
                StampScreen.Rebuild(parent);
            }
            else
            {
                Main.Logger.Info($"Could not rename to '{text}' - that name is taken or empty.");
            }
        };
        row.AddChild(name);

        bool loaded = ReferenceEquals(StampLibrary.SelectedGroup, group);
        if (loaded)
        {
            row.AddChild(Styling.Body(L.T("Loaded")));
        }
        else
        {
            row.AddChild(Styling.Button(L.T("USE GROUP"), () =>
            {
                StampLibrary.UseGroup(group);
                Main.Logger.Info($"Loaded group '{group.Name}' for pasting " +
                                 $"({StampLibrary.MembersOf(group).Count} stamp(s), " +
                                 $"{(group.Randomize ? "random" : "in order")}).");
                StampScreen.Rebuild(parent);
            }, primary: true));
        }

        row.AddChild(Styling.Button(L.T("DELETE GROUP"), () =>
        {
            string name2 = group.Name;
            StampLibrary.DeleteGroup(group);
            _editing = null;
            Main.Logger.Info($"Deleted group '{name2}'. The stamps themselves are untouched.");
            StampScreen.Rebuild(parent);
        }));

        row.AddChild(Styling.Tickbox(L.T("Randomize order"), group.Randomize, ticked =>
        {
            StampLibrary.SetRandomize(group, ticked);
            Main.Logger.Info($"'{group.Name}' now pastes {(ticked ? "at random" : "in order")}.");
            StampScreen.Rebuild(parent);        // refresh the caption below
        }, tooltip: L.T("On: each paste puts down a random stamp from this group. " +
                        "Off: pastes cycle through the group in order, then loop back to the first.")));

        return row;
    }

    /// <summary>
    /// Spell out what Randomize currently does for this group. The tickbox caption alone did not
    /// make it obvious, and this doubles as a readout of the live setting.
    /// </summary>
    private static Control BuildRandomizeNote(StampLibrary.StampGroup group)
    {
        int count = StampLibrary.MembersOf(group).Count;

        if (!group.Randomize)
            return Styling.Body(L.F(
                "Randomize is OFF: pastes cycle through \"{0}\" in order -- 1st paste the " +
                "first stamp, 2nd the second, and so on through all {1}, then back to the first.",
                group.Name, count));

        return Styling.Body(count == 1
            ? L.F("Randomize is ON: every paste puts down a random one of the {0} stamp in \"{1}\".",
                  count, group.Name)
            : L.F("Randomize is ON: every paste puts down a random one of the {0} stamps in \"{1}\".",
                  count, group.Name));
    }

    // ------------------------------------------------------------------ band 3: membership grid

    private static Control BuildStampGrid(Control parent, StampLibrary.StampGroup group)
    {
        var root = new VBoxContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };

        root.AddChild(Styling.Body(L.F(
            "Click a stamp to add or remove it from \"{0}\". {1} of {2} selected.",
            group.Name, StampLibrary.MembersOf(group).Count, StampLibrary.Count)));

        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        root.AddChild(scroll);

        var grid = new GridContainer { Columns = Columns };
        scroll.AddChild(grid);

        foreach (var stamp in StampLibrary.Stamps.ToList())
        {
            var captured = stamp;
            bool member = StampLibrary.IsInGroup(captured, group);

            grid.AddChild(Tiles.StampTile(captured, StampTileSize, member, () =>
            {
                StampLibrary.ToggleMembership(captured, group);
                Main.Logger.Info($"'{captured.Name}' is {(StampLibrary.IsInGroup(captured, group) ? "now in" : "no longer in")} " +
                                 $"'{group.Name}'.");
                StampScreen.Rebuild(parent);
            }));
        }

        return root;
    }
}
