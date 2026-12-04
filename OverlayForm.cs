namespace PaperWindow;

/// <summary>Layered window that draws the paper grain over one monitor.</summary>
internal sealed class OverlayForm : LayeredWindow
{
    readonly Rectangle _bounds;
    readonly TextureStyle _style;

    public OverlayForm(Rectangle bounds, TextureStyle style, byte alpha) : base(alpha)
    {
        // One pixel short of the monitor's height: a window that exactly covers its monitor is taken by Windows
        // for a full-screen app, which turns on "Do not disturb" (Focus Assist) for as long as the overlay is open.
        _bounds = new Rectangle(bounds.X, bounds.Y, bounds.Width, bounds.Height - 1);
        _style = style;
        Bounds = _bounds;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        using var bmp = PaperTexture.Create(_style, _bounds.Width, _bounds.Height);
        Present(bmp, _bounds.Location);
    }
}
