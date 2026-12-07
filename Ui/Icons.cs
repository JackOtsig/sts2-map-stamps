using Godot;

namespace Sts2MapStamps.Ui;

/// <summary>
/// Icons and cursors drawn in code, because we have no art and no way to add assets to the game's
/// .pck.
///
/// v0.3.0 cloned %DrawButton and left its icon in place, so every stamp button wore the pencil.
/// Painting a white glyph into an Image gives each button its own
/// shape while still being tinted by the button's own modulate, so it darkens and highlights along
/// with the stock buttons.
///
/// The same glyph doubles as the paste-mode cursor. The game's own drawing tools do exactly this --
/// NMapDrawings.UpdateLocalCursor swaps in cursor_quill / cursor_eraser (plus a "tilted" variant
/// for mouse-down) whenever a drawing mode is active -- so a stamp cursor is the established
/// pattern here, not an invention. Stock hotspots sit at the business end of the tool
/// (drawingCursorHotspot = (2, 56), erasingCursorHotspot = (24, 58)), hence
/// <see cref="CursorHotspot"/> at the stamp's pressing face.
/// </summary>
internal static class Icons
{
    private const int ButtonSize = 48;
    private const int CursorSize = 64;

    /// <summary>Where the stamp actually presses: bottom centre, matching the stock convention.</summary>
    internal static readonly Vector2 CursorHotspot = new(32f, 58f);

    private static ImageTexture? _select;
    private static ImageTexture? _paste;
    private static Image? _cursor;
    private static Image? _cursorTilted;

    /// <summary>A 3x3 grid: "pick a stamp from a list".</summary>
    internal static ImageTexture? Select => Texture(ref _select, ButtonSize, PaintGrid);

    /// <summary>A rubber stamp seen side-on: handle, body, plate.</summary>
    internal static ImageTexture? Paste => Texture(ref _paste, ButtonSize, i => PaintStamp(i, 0));

    /// <summary>Paste-mode cursor, lifted.</summary>
    internal static Image? Cursor => Picture(ref _cursor, CursorSize, i => PaintCursorStamp(i, 0));

    /// <summary>
    /// Paste-mode cursor, pressed. The game shows a "tilted" cursor while a mouse button is held,
    /// so this is the stamp pushed down against the page.
    /// </summary>
    internal static Image? CursorTilted =>
        Picture(ref _cursorTilted, CursorSize, i => PaintCursorStamp(i, 6));

    private static ImageTexture? Texture(ref ImageTexture? slot, int size, Action<Image> paint)
    {
        if (slot is not null && GodotObject.IsInstanceValid(slot)) return slot;

        var image = Build(size, paint);
        if (image is null) return null;

        try { slot = ImageTexture.CreateFromImage(image); }
        catch (Exception ex) { Main.Logger.Warn($"Could not build an icon texture: {ex.Message}"); }
        return slot;
    }

    /// <summary>
    /// Cursor images are cached deliberately: NCursorManager.UpdateCursor compares the incoming
    /// Image by reference against _lastSetCursor, so handing it the same instance every time stops
    /// it re-uploading the cursor on every mouse press.
    /// </summary>
    private static Image? Picture(ref Image? slot, int size, Action<Image> paint)
    {
        if (slot is not null && GodotObject.IsInstanceValid(slot)) return slot;
        slot = Build(size, paint);
        return slot;
    }

    private static Image? Build(int size, Action<Image> paint)
    {
        try
        {
            var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
            image.Fill(new Color(1f, 1f, 1f, 0f));
            paint(image);
            return image;
        }
        catch (Exception ex)
        {
            // No icon is survivable; a crash here is not.
            Main.Logger.Warn($"Could not build a stamp image: {ex.Message}");
            return null;
        }
    }

    private static void PaintGrid(Image image)
    {
        // 3 cells of 12px with 6px gutters == 48px exactly.
        for (int row = 0; row < 3; row++)
        for (int col = 0; col < 3; col++)
            Box(image, col * 18, row * 18, 12, 12);
    }

    private static void PaintStamp(Image image, int drop)
    {
        Box(image, 19, 4 + drop, 10, 16);      // handle
        Box(image, 8, 20 + drop, 32, 10);      // plate
        Box(image, 13, 32 + drop, 22, 6);      // body
        Box(image, 6, 40, 36, 5);              // the page line stays put
    }

    /// <summary>
    /// The 64px cursor glyph. Outlined, because unlike a button icon this is drawn over whatever
    /// the map happens to look like underneath.
    /// </summary>
    private static void PaintCursorStamp(Image image, int drop)
    {
        // Handle, body and plate drop together when pressed; the page line does not.
        Outlined(image, 26, 8 + drop, 12, 22);     // handle
        Outlined(image, 18, 30 + drop, 28, 10);    // body
        Outlined(image, 10, 40 + drop, 44, 8);     // plate
        Outlined(image, 6, 54, 52, 4);             // page line
    }

    private static void Outlined(Image image, int x, int y, int width, int height)
    {
        Box(image, x - 2, y - 2, width + 4, height + 4, new Color(0f, 0f, 0f, 0.95f));
        Box(image, x, y, width, height, Colors.White);
    }

    private static void Box(Image image, int x0, int y0, int width, int height, Color? color = null)
    {
        var fill = color ?? Colors.White;
        int size = image.GetWidth();

        for (int x = Math.Max(x0, 0); x < x0 + width && x < size; x++)
        for (int y = Math.Max(y0, 0); y < y0 + height && y < size; y++)
            image.SetPixel(x, y, fill);
    }

    /// <summary>Swap a cloned button's icon. Handles both TextureRect and Sprite2D children.</summary>
    internal static void Apply(Node button, Texture2D? texture)
    {
        if (texture is null) return;

        if (Styling.FindDescendant<TextureRect>(button) is { } rect)
        {
            rect.Texture = texture;
            rect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            rect.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
            rect.Visible = true;
            return;
        }

        if (Styling.FindDescendant<Sprite2D>(button) is { } sprite)
        {
            sprite.Texture = texture;
            sprite.Visible = true;
            return;
        }

        Main.Logger.Warn($"No icon node on '{button.Name}'; it will keep the template's artwork.");
    }
}
