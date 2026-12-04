namespace PaperWindow.Tests;

public class CursorThemeTests
{
    [Fact]
    public void Cursor_style_ids_are_the_ones_saved_in_users_files()
    {
        // "pena" keeps its old id so profiles saved before the rename keep their choice.
        Assert.Equal(["seta", "lapis", "pena", "giz"], CursorStyles.All.Select(s => s.Id));
    }

    [Fact]
    public void Find_falls_back_to_the_first_style()
    {
        Assert.Same(CursorStyles.All[0], CursorStyles.Find("nao-existe"));
        Assert.Same(CursorStyles.All[3], CursorStyles.Find("giz"));
    }

    [Fact]
    public void The_palette_with_no_filter_is_the_artworks_own_colors()
    {
        var pal = new CursorTheme.Palette(ColorEffects.Identity());

        Assert.Equal((20, 18, 16), (pal.InkDark.R, pal.InkDark.G, pal.InkDark.B));
        Assert.Equal((104, 94, 84), (pal.InkLight.R, pal.InkLight.G, pal.InkLight.B));
        Assert.Equal((252, 249, 240), (pal.Paper.R, pal.Paper.G, pal.Paper.B));
    }

    [Fact]
    public void The_palette_follows_the_screen_filter()
    {
        var pal = new CursorTheme.Palette(ColorEffects.Matrix(ColorEffects.Find("sepia"), 1f));

        Assert.NotEqual((252, 249, 240), (pal.Paper.R, pal.Paper.G, pal.Paper.B));
        Assert.True(pal.Paper.R > pal.Paper.B, "o papel sépia deveria ser quente");
    }

    [Theory]
    [InlineData("seta", 32)]
    [InlineData("lapis", 32)]
    [InlineData("pena", 40)]
    [InlineData("giz", 48)]
    public void Every_pointer_style_draws_something_at_the_requested_size(string id, int size)
    {
        var pal = new CursorTheme.Palette(ColorEffects.Identity());

        using var bmp = CursorTheme.DrawPointer(CursorStyles.Find(id), size, pal);

        Assert.Equal((size, size), (bmp.Width, bmp.Height));
        Assert.True(HasInk(bmp), $"{id} não desenhou nada");
    }

    [Fact]
    public void The_pointer_tip_is_at_the_top_left()
    {
        var pal = new CursorTheme.Palette(ColorEffects.Identity());

        using var bmp = CursorTheme.DrawPointer(CursorStyles.Find("seta"), 32, pal);

        Assert.True(bmp.GetPixel(3, 3).A > 0);       // the arrow starts at its hotspot
        Assert.Equal(0, bmp.GetPixel(31, 0).A);      // nothing in the opposite corner
    }

    [Theory]
    [InlineData(32)]
    [InlineData(48)]
    public void The_text_cursor_draws_something(int size)
    {
        using var bmp = CursorTheme.DrawIBeam(size, new CursorTheme.Palette(ColorEffects.Identity()));

        Assert.Equal((size, size), (bmp.Width, bmp.Height));
        Assert.True(HasInk(bmp));
    }

    static bool HasInk(Bitmap bmp)
    {
        for (int y = 0; y < bmp.Height; y++)
        for (int x = 0; x < bmp.Width; x++)
            if (bmp.GetPixel(x, y).A > 0) return true;
        return false;
    }
}
