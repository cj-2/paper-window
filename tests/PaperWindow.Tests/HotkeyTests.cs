namespace PaperWindow.Tests;

public class HotkeyTests
{
    static Hotkey Parse(string text)
    {
        Assert.True(Hotkey.TryParse(text, out var hk), $"deveria aceitar \"{text}\"");
        return hk!.Value;
    }

    [Fact]
    public void The_default_is_Ctrl_Alt_Win_P()
    {
        Assert.Equal("Ctrl+Alt+Win+P", Hotkey.Default.ToString());
        Assert.True(Hotkey.Default.IsValid);
    }

    [Theory]
    [InlineData("Ctrl+Alt+Win+P")]
    [InlineData("Ctrl+Shift+F9")]
    [InlineData("F5")]
    [InlineData("Alt+Win+Insert")]
    [InlineData("Ctrl+1")]
    public void Valid_hotkeys_round_trip_through_text(string text)
    {
        Assert.Equal(text, Parse(text).ToString());
    }

    [Fact]
    public void Parsing_ignores_case_and_spaces()
    {
        Assert.Equal("Ctrl+Alt+P", Parse(" ctrl + ALT + p ").ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Empty_text_means_no_hotkey(string? text)
    {
        Assert.True(Hotkey.TryParse(text, out var hk));
        Assert.Null(hk);
    }

    [Theory]
    [InlineData("P")]             // a letter alone would steal typing
    [InlineData("Shift+P")]       // Shift alone is not enough
    [InlineData("Ctrl")]          // no real key
    [InlineData("Ctrl+Shift")]
    [InlineData("Ctrl+Alt+Foo")]  // unknown key
    [InlineData("Ctrl+P+Q")]      // two keys
    [InlineData("Ctrl+123")]      // numbers are digits only
    public void Invalid_hotkeys_are_rejected(string text)
    {
        Assert.False(Hotkey.TryParse(text, out _));
    }

    [Fact]
    public void Function_keys_are_valid_without_modifiers()
    {
        Assert.True(new Hotkey(Keys.F1, false, false, false, false).IsValid);
        Assert.True(new Hotkey(Keys.F24, false, false, false, false).IsValid);
    }

    [Fact]
    public void A_modifier_cannot_be_the_key()
    {
        Assert.False(new Hotkey(Keys.ControlKey, true, false, false, false).IsValid);
        Assert.False(new Hotkey(Keys.LWin, false, false, false, true).IsValid);
        Assert.False(new Hotkey(Keys.None, true, false, false, false).IsValid);
    }

    [Fact]
    public void Modifiers_map_to_the_win32_flags()
    {
        var hk = new Hotkey(Keys.P, Ctrl: true, Alt: true, Shift: true, Win: true);

        Assert.Equal(Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_SHIFT | Native.MOD_WIN, hk.Modifiers);
        Assert.Equal(Native.MOD_ALT, new Hotkey(Keys.P, false, true, false, false).Modifiers);
    }
}
