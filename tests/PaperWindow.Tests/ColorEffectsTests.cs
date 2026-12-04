namespace PaperWindow.Tests;

public class ColorEffectsTests
{
    static int Rgb(float v) => (int)Math.Round(v * 255);

    static void AssertColor(Color expected, Color actual, int tolerance = 1)
    {
        Assert.InRange(actual.R, expected.R - tolerance, expected.R + tolerance);
        Assert.InRange(actual.G, expected.G - tolerance, expected.G + tolerance);
        Assert.InRange(actual.B, expected.B - tolerance, expected.B + tolerance);
    }

    [Fact]
    public void Effect_ids_are_the_ones_saved_in_users_files()
    {
        // Ids are written to settings.json: renaming one silently resets users' profiles.
        Assert.Equal(["eink", "neutro", "sepia", "jornal", "kraft", "colorido"], ColorEffects.All.Select(e => e.Id));
        Assert.Equal(ColorEffects.All.Length, ColorEffects.All.Select(e => e.Id).Distinct().Count());
    }

    [Fact]
    public void Find_falls_back_to_the_first_effect()
    {
        Assert.Same(ColorEffects.All[0], ColorEffects.Find("nao-existe"));
        Assert.Same(ColorEffects.All[2], ColorEffects.Find("sepia"));
    }

    [Fact]
    public void Identity_is_a_5x5_identity_matrix()
    {
        var m = ColorEffects.Identity();

        Assert.Equal(25, m.Length);
        for (int r = 0; r < 5; r++)
        for (int c = 0; c < 5; c++)
            Assert.Equal(r == c ? 1f : 0f, m[r * 5 + c]);
    }

    [Fact]
    public void Matrix_with_zero_strength_leaves_colors_alone()
    {
        foreach (var effect in ColorEffects.All)
            Assert.Equal(ColorEffects.Identity(), ColorEffects.Matrix(effect, 0f));
    }

    [Fact]
    public void Matrix_at_full_strength_maps_black_to_ink_and_white_to_paper()
    {
        foreach (var effect in ColorEffects.All.Where(e => e.Saturation == 0))
        {
            var m = ColorEffects.Matrix(effect, 1f);

            AssertColor(Color.FromArgb(Rgb(effect.Ink[0]), Rgb(effect.Ink[1]), Rgb(effect.Ink[2])),
                ColorEffects.Transform(m, Color.Black));
            AssertColor(Color.FromArgb(Rgb(effect.Paper[0]), Rgb(effect.Paper[1]), Rgb(effect.Paper[2])),
                ColorEffects.Transform(m, Color.White));
        }
    }

    [Fact]
    public void Matrix_at_half_strength_is_halfway_for_black()
    {
        var e = ColorEffects.Find("eink");

        var black = ColorEffects.Transform(ColorEffects.Matrix(e, 0.5f), Color.Black);

        AssertColor(Color.FromArgb(Rgb(e.Ink[0] / 2), Rgb(e.Ink[1] / 2), Rgb(e.Ink[2] / 2)), black);
    }

    [Fact]
    public void Matrix_turns_a_saturated_color_into_gray_when_saturation_is_zero()
    {
        var c = ColorEffects.Transform(ColorEffects.Matrix(ColorEffects.Find("neutro"), 1f), Color.FromArgb(255, 0, 0));

        Assert.Equal(c.R, c.G);
        Assert.Equal(c.G, c.B);
    }

    [Fact]
    public void The_colorful_effect_keeps_some_of_the_original_color()
    {
        var c = ColorEffects.Transform(ColorEffects.Matrix(ColorEffects.Find("colorido"), 1f), Color.FromArgb(255, 0, 0));

        Assert.True(c.R > c.G && c.R > c.B, "o vermelho deveria continuar predominando");
    }

    [Fact]
    public void ReduceBlueLight_by_zero_changes_nothing()
    {
        Assert.Equal(ColorEffects.Identity(), ColorEffects.ReduceBlueLight(ColorEffects.Identity(), 0f));
    }

    [Fact]
    public void ReduceBlueLight_at_full_scales_green_by_75_and_blue_by_35_percent()
    {
        var m = ColorEffects.ReduceBlueLight(ColorEffects.Identity(), 1f);

        Assert.Equal(1f, m[0], 3);
        Assert.Equal(0.75f, m[6], 3);
        Assert.Equal(0.35f, m[12], 3);
    }

    [Fact]
    public void Dim_scales_every_color_column_including_the_offset()
    {
        var m = ColorEffects.Dim(ColorEffects.Matrix(ColorEffects.Find("eink"), 1f), 0.5f);
        var black = ColorEffects.Transform(m, Color.Black);
        var white = ColorEffects.Transform(m, Color.White);

        AssertColor(Color.FromArgb(Rgb(0.16f * 0.5f), Rgb(0.15f * 0.5f), Rgb(0.14f * 0.5f)), black);
        Assert.True(white.R <= 128 && white.G <= 128 && white.B <= 128);
    }

    [Fact]
    public void Dim_by_one_changes_nothing()
    {
        Assert.Equal(ColorEffects.Identity(), ColorEffects.Dim(ColorEffects.Identity(), 1f));
    }

    [Fact]
    public void Transform_clamps_to_the_valid_range_and_keeps_alpha()
    {
        var m = ColorEffects.Identity();
        m[0] = 5f;   // red * 5 would overflow

        var c = ColorEffects.Transform(m, Color.FromArgb(77, 200, 10, 10));

        Assert.Equal(255, c.R);
        Assert.Equal(77, c.A);
    }
}
