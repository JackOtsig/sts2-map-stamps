using Godot;
using Sts2Loc;

namespace Sts2MapStamps.Ui;

/// <summary>
/// Stamp thumbnails, shared by the selector popup, the stamps list and the groups page so a stamp
/// looks identical everywhere it appears.
///
/// Previews draw the stamp's own `Line2D` strokes -- the same primitive the game uses for map
/// drawings -- scaled to fit a box, so a thumbnail really is a small version of what you drew.
/// </summary>
internal static class Tiles
{
    /// <summary>
    /// The stamp's strokes scaled and centred inside a fixed box.
    /// </summary>
    internal static Control Preview(StampLibrary.Stamp stamp, float box, Vector2 offset)
    {
        var holder = new Control
        {
            Position = offset,
            Size = new Vector2(box, box),
            CustomMinimumSize = new Vector2(box, box),
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };

        var size = StampLibrary.SizeOf(stamp);
        float scale = Math.Min(box / size.X, box / size.Y);

        // Centre the scaled drawing inside the box.
        var pad = (new Vector2(box, box) - size * scale) * 0.5f;

        foreach (var stroke in StampLibrary.RawStrokes(stamp))
        {
            if (stroke.Count < 2) continue;
            holder.AddChild(new Line2D
            {
                // Keep thin strokes visible when a stamp is shrunk a long way.
                Width = Math.Max(1.5f, 3f * scale),
                DefaultColor = new Color(0.94f, 0.93f, 0.87f),
                Points = stroke.Select(p => p * scale + pad).ToArray(),
            });
        }

        return holder;
    }

    /// <summary>
    /// A clickable thumbnail with the game's panel art behind it and a caption underneath.
    /// Used for the selector grid and for picking group members.
    /// </summary>
    /// <param name="selected">Draws the gold "chosen" tint.</param>
    internal static Control StampTile(StampLibrary.Stamp stamp, float size, bool selected,
                                      Action onClick, string? captionOverride = null)
    {
        const float CaptionHeight = 26f;

        var tile = new Control
        {
            CustomMinimumSize = new Vector2(size, size + CaptionHeight),
            MouseFilter = Control.MouseFilterEnum.Stop,
            TooltipText = stamp.Strokes.Count == 1
                ? L.F("{0} ({1} stroke)", stamp.Name, stamp.Strokes.Count)
                : L.F("{0} ({1} strokes)", stamp.Name, stamp.Strokes.Count),
        };

        var background = Styling.EntryBackground();
        background.OffsetBottom = -CaptionHeight;
        tile.AddChild(background);

        // The selection tint sits over the panel art, so it reads on both chrome paths.
        var tint = new ColorRect
        {
            Color = SelectionColor(selected),
            AnchorRight = 1f, AnchorBottom = 1f,
            OffsetBottom = -CaptionHeight,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        tile.AddChild(tint);

        tile.AddChild(Preview(stamp, size - 20f, new Vector2(10f, 10f)));

        // Native font, and it must ignore the mouse or it eats the tile's clicks.
        var caption = Styling.Body(captionOverride ?? stamp.Name);
        caption.AnchorTop = 1f;
        caption.AnchorBottom = 1f;
        caption.AnchorRight = 1f;
        caption.OffsetTop = -CaptionHeight;
        caption.MouseFilter = Control.MouseFilterEnum.Ignore;
        if (caption is RichTextLabel rich) rich.ClipContents = true;
        tile.AddChild(caption);

        tile.MouseEntered += () =>
        {
            if (GodotObject.IsInstanceValid(tint)) tint.Color = new Color(1f, 1f, 1f, 0.18f);
        };
        tile.MouseExited += () =>
        {
            if (GodotObject.IsInstanceValid(tint)) tint.Color = SelectionColor(selected);
        };

        tile.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
                onClick();
        };

        return tile;
    }

    private static Color SelectionColor(bool selected) =>
        selected ? new Color(0.88f, 0.74f, 0.33f, 0.34f) : new Color(1f, 1f, 1f, 0f);
}
