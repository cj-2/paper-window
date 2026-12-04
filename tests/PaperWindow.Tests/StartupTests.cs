namespace PaperWindow.Tests;

public class StartupTests
{
    static string InTemp(params string[] parts) => Path.Combine([Path.GetTempPath(), .. parts]);

    [Theory]
    [InlineData(@"D:\Apps\PaperWindow\PaperWindow.exe")]
    [InlineData(@"C:\Program Files\PaperWindow\PaperWindow.exe")]
    [InlineData(@"C:\Users\ana\Downloads\PaperWindow\PaperWindow.exe")]
    public void A_normal_folder_is_a_stable_place_to_start_from(string exe)
    {
        Assert.True(Startup.CanRegister(exe));
    }

    [Fact]
    public void An_exe_run_from_a_zip_preview_in_temp_is_not_registered()
    {
        // Windows runs programs opened inside a zip from %TEMP%\Temp1_name.zip\, which is deleted later.
        Assert.False(Startup.CanRegister(InTemp("Temp1_PaperWindow-v1.0.0-win-x64.zip", "PaperWindow.exe")));
        Assert.False(Startup.CanRegister(InTemp("PaperWindow.exe")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Without_a_path_nothing_is_registered(string? exe)
    {
        Assert.False(Startup.CanRegister(exe));
    }

    [Fact]
    public void Startup_is_turned_on_at_the_first_run_from_a_stable_place()
    {
        Assert.True(Startup.ShouldEnableOnFirstRun(firstRun: true, alreadyEnabled: false, @"D:\Apps\PaperWindow.exe"));
    }

    [Fact]
    public void Startup_is_left_alone_after_the_first_run()
    {
        // The user may have turned it off on purpose.
        Assert.False(Startup.ShouldEnableOnFirstRun(firstRun: false, alreadyEnabled: false, @"D:\Apps\PaperWindow.exe"));
    }

    [Fact]
    public void Startup_is_not_registered_twice()
    {
        Assert.False(Startup.ShouldEnableOnFirstRun(firstRun: true, alreadyEnabled: true, @"D:\Apps\PaperWindow.exe"));
    }

    // --- keeping the registered path pointing at the exe that is running ---

    [Fact]
    public void The_registered_command_is_the_exe_path_in_quotes()
    {
        Assert.Equal("\"D:\\Apps\\PaperWindow.exe\"", Startup.Command(@"D:\Apps\PaperWindow.exe"));
    }

    [Fact]
    public void A_registered_path_to_another_place_is_repaired()
    {
        Assert.True(Startup.NeedsRepair("\"D:\\Old\\PaperWindow.exe\"", @"D:\New\PaperWindow.exe"));
    }

    [Theory]
    [InlineData("\"D:\\Apps\\PaperWindow.exe\"")]
    [InlineData("\"d:\\apps\\paperwindow.exe\"")]   // Windows paths ignore case
    [InlineData(@"D:\Apps\PaperWindow.exe")]        // quotes are not significant
    public void A_registered_path_that_is_already_right_is_left_alone(string registered)
    {
        Assert.False(Startup.NeedsRepair(registered, @"D:\Apps\PaperWindow.exe"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Startup_that_is_turned_off_is_not_turned_back_on(string? registered)
    {
        // The user (or the checkbox) removed it; only an existing entry is ever repaired.
        Assert.False(Startup.NeedsRepair(registered, @"D:\New\PaperWindow.exe"));
    }

    [Fact]
    public void The_entry_is_not_pointed_at_an_unstable_place()
    {
        Assert.False(Startup.NeedsRepair("\"D:\\Old\\PaperWindow.exe\"", InTemp("Temp1_x.zip", "PaperWindow.exe")));
        Assert.False(Startup.NeedsRepair("\"D:\\Old\\PaperWindow.exe\"", null));
    }

    [Fact]
    public void Startup_is_not_turned_on_from_an_unstable_place()
    {
        Assert.False(Startup.ShouldEnableOnFirstRun(firstRun: true, alreadyEnabled: false, InTemp("Temp1_x.zip", "PaperWindow.exe")));
        Assert.False(Startup.ShouldEnableOnFirstRun(firstRun: true, alreadyEnabled: false, null));
    }
}
