namespace PaperWindow.Tests;

public class InkDropTests
{
    static InkDrops.Drop DropAt(long time = 1000) => new(new Point(200, 200), time, 42);

    [Fact]
    public void A_drop_lives_for_900_ms()
    {
        var d = DropAt(1000);

        Assert.True(d.Alive(1000));
        Assert.True(d.Alive(1899));
        Assert.False(d.Alive(1900));
    }

    [Fact]
    public void The_blot_spreads_in_140_ms_and_scales_with_dpi()
    {
        var d = DropAt(1000);

        Assert.Equal(0f, d.CurrentRadius(1000, 1f), 3);
        Assert.InRange(d.CurrentRadius(1070, 1f), 0.1f, 5.9f);
        Assert.Equal(6f, d.CurrentRadius(1140, 1f), 3);
        Assert.Equal(6f, d.CurrentRadius(1800, 1f), 3);
        Assert.Equal(12f, d.CurrentRadius(1200, 2f), 3);
    }

    [Fact]
    public void Strength_holds_until_260_ms_then_fades_to_zero()
    {
        var d = DropAt(1000);

        Assert.Equal(1f, d.Strength(1000));
        Assert.Equal(1f, d.Strength(1260));
        Assert.InRange(d.Strength(1580), 0.01f, 0.99f);
        Assert.True(d.Strength(1400) > d.Strength(1700));
        Assert.Equal(0f, d.Strength(1900));
    }

    [Fact]
    public void Full_radius_and_reach_follow_the_scale()
    {
        Assert.Equal(6f, InkDrops.FullRadius(1f));
        Assert.Equal(12f, InkDrops.FullRadius(2f));
        Assert.Equal(6f * 2.3f, InkDrops.Reach(1f), 3);
    }
}

public class InkTrailTests
{
    [Fact]
    public void The_filter_returns_the_first_sample_unchanged()
    {
        var f = new InkTrail.OneEuroFilter();

        Assert.Equal(new PointF(10, 20), f.Next(new PointF(10, 20), 0));
    }

    [Fact]
    public void The_filter_stays_put_on_a_constant_input()
    {
        var f = new InkTrail.OneEuroFilter();
        f.Next(new PointF(5, 5), 0);

        var p = f.Next(new PointF(5, 5), 16);

        Assert.Equal(5f, p.X, 3);
        Assert.Equal(5f, p.Y, 3);
    }

    [Fact]
    public void The_filter_lags_behind_a_jump_but_moves_toward_it()
    {
        var f = new InkTrail.OneEuroFilter();
        f.Next(new PointF(0, 0), 0);

        var p = f.Next(new PointF(100, 0), 16);

        Assert.InRange(p.X, 1f, 99f);
        var later = f.Next(new PointF(100, 0), 32);
        Assert.True(later.X > p.X);
    }

    [Fact]
    public void A_stroke_starts_exactly_where_the_button_went_down()
    {
        var s = new InkTrail.Stroke();

        s.Add(new Point(50, 60), 1000, 1f);

        Assert.Equal(new PointF(50, 60), Assert.Single(s.Points).Pos);
    }

    [Fact]
    public void A_stroke_only_keeps_a_point_after_moving_a_few_pixels()
    {
        var s = new InkTrail.Stroke();
        s.Add(new Point(50, 60), 1000, 1f);

        s.Add(new Point(51, 60), 1015, 1f);
        Assert.Single(s.Points);

        for (int i = 1; i <= 10; i++) s.Add(new Point(50 + i * 20, 60), 1000 + i * 15, 1f);
        Assert.True(s.Points.Count > 1);
    }

    [Fact]
    public void PathPoints_ends_at_the_real_cursor_while_the_button_is_held()
    {
        var s = new InkTrail.Stroke();
        s.Add(new Point(0, 0), 1000, 1f);
        s.Add(new Point(100, 0), 1015, 1f);

        var path = s.PathPoints();

        Assert.Equal(new PointF(100, 0), path[^1].Pos);
    }

    [Fact]
    public void Release_closes_the_stroke_at_the_cursor_and_is_idempotent()
    {
        var s = new InkTrail.Stroke();
        s.Add(new Point(0, 0), 1000, 1f);
        s.Add(new Point(100, 0), 1015, 1f);

        s.Release(1030);
        int count = s.Points.Count;
        s.Release(2000);

        Assert.Equal(1030, s.ReleasedAt);
        Assert.Null(s.Tip);
        Assert.Equal(new PointF(100, 0), s.Points[^1].Pos);
        Assert.Equal(count, s.Points.Count);
    }

    [Fact]
    public void Pressure_is_full_while_held_then_thins_to_30_percent()
    {
        var s = new InkTrail.Stroke();
        s.Add(new Point(0, 0), 1000, 1f);
        Assert.Equal(1f, s.Pressure(5000));

        s.Release(1000);

        Assert.Equal(1f, s.Pressure(1000), 3);
        Assert.InRange(s.Pressure(1110), 0.31f, 0.99f);
        Assert.True(s.Pressure(1050) > s.Pressure(1150));
        Assert.Equal(0.3f, s.Pressure(1220), 3);
        Assert.Equal(0.3f, s.Pressure(9999), 3);
    }

    [Fact]
    public void Expire_drops_old_points_and_counts_the_length_it_removed()
    {
        var s = new InkTrail.Stroke();
        s.Points.Add((new PointF(0, 0), 1000));
        s.Points.Add((new PointF(30, 40), 1100));
        s.Points.Add((new PointF(60, 80), 1900));

        s.Expire(2000, 600);

        Assert.Single(s.Points);
        Assert.Equal(50f + 50f, s.Trimmed, 2);
    }

    [Fact]
    public void Smooth_keeps_the_endpoints_and_adds_points_along_the_way()
    {
        var pts = new List<(PointF Pos, long Time)> { (new PointF(0, 0), 0), (new PointF(30, 0), 100) };

        var path = InkTrail.Smooth(pts, 1f);

        Assert.Equal(11, path.Count);   // 30 px in steps of 3
        Assert.Equal((0f, 0f), (path[0].X, path[0].Y));
        Assert.Equal(30f, path[^1].X, 3);
        Assert.Equal(0f, path[^1].Y, 3);
        for (int i = 1; i < path.Count; i++) Assert.True(path[i].Time >= path[i - 1].Time);
    }

    [Fact]
    public void Smooth_of_a_single_point_is_that_point()
    {
        var path = InkTrail.Smooth([(new PointF(5, 6), 7)], 1f);

        Assert.Single(path);
    }
}

public class InkLayerRenderTests
{
    [Fact]
    public void A_spread_drop_is_drawn_in_the_ink_color_at_full_strength()
    {
        var drop = new InkDrops.Drop(new Point(200, 200), 1000, 42);

        using var bmp = InkLayer.Render([], [drop], 1200, 600, 6f, 1f, out var origin);

        var center = bmp.GetPixel(200 - origin.X, 200 - origin.Y);
        Assert.Equal(210, center.A);   // MaxAlpha
        Assert.Equal((34, 30, 26), (center.R, center.G, center.B));
    }

    [Fact]
    public void The_bitmap_covers_the_drop_and_its_splatters()
    {
        var drop = new InkDrops.Drop(new Point(200, 200), 1000, 42);

        using var bmp = InkLayer.Render([], [drop], 1200, 600, 6f, 1f, out var origin);

        Assert.True(origin.X <= 200 - InkDrops.Reach(1f));
        Assert.True(origin.Y <= 200 - InkDrops.Reach(1f));
        Assert.True(bmp.Width >= 2 * InkDrops.Reach(1f));
    }

    [Fact]
    public void A_held_stroke_is_drawn_along_its_path_and_not_in_the_corners()
    {
        var s = new InkTrail.Stroke();
        s.Add(new Point(100, 100), 1000, 1f);
        s.Add(new Point(200, 100), 1016, 1f);

        using var bmp = InkLayer.Render([s], [], 1016, 600, 6f, 1f, out var origin);

        Assert.True(bmp.GetPixel(150 - origin.X, 100 - origin.Y).A > 0, "o traço deveria passar pelo meio");
        Assert.Equal(0, bmp.GetPixel(0, 0).A);
    }

    [Fact]
    public void Ink_never_exceeds_the_maximum_alpha()
    {
        var drop = new InkDrops.Drop(new Point(100, 100), 1000, 7);
        var s = new InkTrail.Stroke();
        s.Add(new Point(90, 100), 1000, 1f);
        s.Add(new Point(130, 100), 1016, 1f);

        using var bmp = InkLayer.Render([s], [drop], 1100, 600, 6f, 1f, out _);

        for (int y = 0; y < bmp.Height; y++)
        for (int x = 0; x < bmp.Width; x++)
            Assert.True(bmp.GetPixel(x, y).A <= 210);
    }
}
