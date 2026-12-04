using System.Reflection;

namespace PaperWindow.Tests;

public class ProfileTests
{
    /// <summary>The look properties: everything a profile stores except its name.</summary>
    static PropertyInfo[] LookProperties() =>
        typeof(Profile).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanWrite && p.Name != nameof(Profile.Name)).ToArray();

    /// <summary>A value different from the current one, so a copy that forgets the property is noticed.</summary>
    static object Different(PropertyInfo p, object current) => current switch
    {
        bool b => !b,
        int i => i + 1,
        string s => s + "x",
        _ => throw new NotSupportedException($"Teste não sabe variar {p.Name} ({p.PropertyType.Name})."),
    };

    [Fact]
    public void Defaults_are_the_documented_ones()
    {
        var p = new Profile();

        Assert.Equal("Padrão", p.Name);
        Assert.Equal("eink", p.Effect);
        Assert.Equal(100, p.FilterStrength);
        Assert.Equal(0, p.BlueLightFilter);
        Assert.Equal(100, p.Brightness);
        Assert.Equal("fibras", p.Texture);
        Assert.Equal(55, p.TextureOpacity);
        Assert.False(p.CursorTheme);
        Assert.Equal(32, p.CursorSize);
        Assert.False(p.InkTrail);
        Assert.False(p.InkDrop);
    }

    [Fact]
    public void Clone_has_the_same_look_under_a_new_name_and_is_independent()
    {
        var original = new Profile { Effect = "sepia", Brightness = 60 };

        var clone = original.Clone("Outro");
        clone.Brightness = 30;

        Assert.Equal("Outro", clone.Name);
        Assert.Equal("sepia", clone.Effect);
        Assert.Equal(60, original.Brightness);
    }

    [Fact]
    public void CopyLookFrom_copies_every_look_property_but_not_the_name()
    {
        // Guards the "new option must be added in CopyLookFrom" pitfall: it fails when a property is forgotten.
        var source = new Profile { Name = "Origem" };
        foreach (var prop in LookProperties()) prop.SetValue(source, Different(prop, prop.GetValue(source)!));
        var target = new Profile { Name = "Destino" };

        target.CopyLookFrom(source);

        Assert.Equal("Destino", target.Name);
        foreach (var prop in LookProperties())
            Assert.True(Equals(prop.GetValue(source), prop.GetValue(target)), $"CopyLookFrom não copiou {prop.Name}");
    }

    [Fact]
    public void SameLook_is_true_for_copies_and_ignores_the_name()
    {
        var a = new Profile { Name = "A" };

        Assert.True(a.SameLook(a.Clone("B")));
    }

    [Fact]
    public void SameLook_notices_a_change_in_each_look_property()
    {
        // Guards the "new option must be added in SameLook" pitfall.
        foreach (var prop in LookProperties())
        {
            var a = new Profile();
            var b = a.Clone("B");
            prop.SetValue(b, Different(prop, prop.GetValue(b)!));

            Assert.False(a.SameLook(b), $"SameLook ignora {prop.Name}");
        }
    }

    [Fact]
    public void Normalize_replaces_unknown_ids_with_the_first_valid_one()
    {
        var p = new Profile { Effect = "nao-existe", Texture = "nao-existe", CursorStyle = "nao-existe" };

        p.Normalize();

        Assert.Equal(ColorEffects.All[0].Id, p.Effect);
        Assert.Equal(TextureStyles.All[0].Id, p.Texture);
        Assert.Equal(CursorStyles.All[0].Id, p.CursorStyle);
    }

    [Fact]
    public void Normalize_clamps_values_into_their_ranges()
    {
        var p = new Profile
        {
            FilterStrength = 500, BlueLightFilter = -5, Brightness = 1, TextureOpacity = 101,
            CursorSize = 41, InkTrailLength = 1, InkTrailWidth = 99,
        };

        p.Normalize();

        Assert.Equal(100, p.FilterStrength);
        Assert.Equal(0, p.BlueLightFilter);
        Assert.Equal(Profile.MinBrightness, p.Brightness);
        Assert.Equal(100, p.TextureOpacity);
        Assert.Equal(32, p.CursorSize);
        Assert.Equal(Profile.MinTrailLength, p.InkTrailLength);
        Assert.Equal(Profile.MaxTrailWidth, p.InkTrailWidth);
    }

    [Fact]
    public void Normalize_gives_a_blank_name_the_default()
    {
        var p = new Profile { Name = "   " };

        p.Normalize();

        Assert.Equal(Profile.DefaultName, p.Name);
    }

    [Theory]
    [InlineData(32)]
    [InlineData(40)]
    [InlineData(48)]
    public void Normalize_keeps_the_allowed_cursor_sizes(int size)
    {
        var p = new Profile { CursorSize = size };

        p.Normalize();

        Assert.Equal(size, p.CursorSize);
    }
}
