using System.Drawing.Imaging;

namespace PaperWindow.Tests;

public class PaperTextureTests
{
    [Fact]
    public void Texture_ids_are_the_ones_saved_in_users_files()
    {
        Assert.Equal(["fibras", "grao", "jornal", "aquarela"], TextureStyles.All.Select(s => s.Id));
    }

    [Fact]
    public void Find_falls_back_to_the_first_style()
    {
        Assert.Same(TextureStyles.All[0], TextureStyles.Find("nao-existe"));
        Assert.Same(TextureStyles.All[3], TextureStyles.Find("aquarela"));
    }

    [Fact]
    public void Create_makes_a_bitmap_of_the_requested_size_even_when_not_a_multiple_of_the_tile()
    {
        using var bmp = PaperTexture.Create(TextureStyles.All[0], 700, 600);

        Assert.Equal(700, bmp.Width);
        Assert.Equal(600, bmp.Height);
        Assert.Equal(PixelFormat.Format32bppArgb, bmp.PixelFormat);
    }

    [Fact]
    public void The_texture_repeats_every_512_pixels()
    {
        using var bmp = PaperTexture.Create(TextureStyles.All[0], 600, 600);

        foreach (var (x, y) in new[] { (3, 7), (40, 80), (77, 12) })
        {
            Assert.Equal(bmp.GetPixel(x, y), bmp.GetPixel(x + 512, y));
            Assert.Equal(bmp.GetPixel(x, y), bmp.GetPixel(x, y + 512));
        }
    }

    [Fact]
    public void The_texture_is_the_same_every_time()
    {
        using var a = PaperTexture.Create(TextureStyles.All[1], 64, 64);
        using var b = PaperTexture.Create(TextureStyles.All[1], 64, 64);

        for (int y = 0; y < 64; y += 7)
        for (int x = 0; x < 64; x += 5)
            Assert.Equal(a.GetPixel(x, y), b.GetPixel(x, y));
    }

    [Fact]
    public void Grain_is_faint_and_tinted_with_the_styles_color()
    {
        foreach (var style in TextureStyles.All)
        {
            using var bmp = PaperTexture.Create(style, 128, 128);
            int visible = 0;
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                var c = bmp.GetPixel(x, y);
                Assert.True(c.A <= 64, $"alfa acima do máximo em {style.Id}");
                if (c.A == 0) continue;
                visible++;
                Assert.Equal((style.R, style.G, style.B), (c.R, c.G, c.B));
            }
            Assert.True(visible > 0, $"{style.Id} não desenhou nada");
        }
    }

    [Fact]
    public void Different_styles_look_different()
    {
        using var a = PaperTexture.Create(TextureStyles.Find("fibras"), 64, 64);
        using var b = PaperTexture.Create(TextureStyles.Find("jornal"), 64, 64);

        bool differs = false;
        for (int y = 0; y < 64 && !differs; y++)
        for (int x = 0; x < 64 && !differs; x++)
            differs = a.GetPixel(x, y) != b.GetPixel(x, y);
        Assert.True(differs);
    }
}
