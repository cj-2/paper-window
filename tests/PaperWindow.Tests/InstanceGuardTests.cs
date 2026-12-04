namespace PaperWindow.Tests;

public class InstanceGuardTests
{
    // Each test uses its own names, so nothing here touches the real app's mutex.
    static string NewName() => $@"Local\PaperWindowTest.{Guid.NewGuid():N}";
    static readonly TimeSpan Grace = TimeSpan.FromMilliseconds(400);

    [Fact]
    public void The_first_instance_gets_the_guard()
    {
        using var first = InstanceGuard.Acquire(NewName(), () => { }, Grace);

        Assert.NotNull(first);
    }

    [Fact]
    public void A_new_instance_asks_the_running_one_to_exit_and_takes_its_place()
    {
        var name = NewName();
        var replaced = new ManualResetEventSlim();
        InstanceGuard? old = null;
        old = InstanceGuard.Acquire(name, () => { replaced.Set(); old!.Dispose(); }, TimeSpan.FromSeconds(5));

        using var current = InstanceGuard.Acquire(name, () => { }, TimeSpan.FromSeconds(5));

        Assert.NotNull(current);
        Assert.True(replaced.IsSet);   // the old one was told to leave
    }

    [Fact]
    public void The_new_instance_waits_until_the_old_one_has_finished_exiting()
    {
        var name = NewName();
        var oldFinished = false;
        InstanceGuard? old = null;
        old = InstanceGuard.Acquire(name, () =>
        {
            // Closing takes a moment (restoring cursors, removing the filter...).
            Task.Run(() => { Thread.Sleep(300); oldFinished = true; old!.Dispose(); });
        }, TimeSpan.FromSeconds(5));

        using var current = InstanceGuard.Acquire(name, () => { }, TimeSpan.FromSeconds(5));

        Assert.NotNull(current);
        Assert.True(oldFinished);   // never both running at once
    }

    [Fact]
    public void An_old_version_that_ignores_the_request_is_closed_by_force()
    {
        // A version from before this feature just holds the mutex and never listens.
        var name = NewName();
        using var release = new ManualResetEventSlim();
        using var held = new ManualResetEventSlim();
        var holder = new Thread(() =>
        {
            using var m = new Mutex(true, name);
            held.Set();
            release.Wait();
            m.ReleaseMutex();
        });
        holder.Start();
        held.Wait();
        var forced = false;

        using var current = InstanceGuard.Acquire(name, () => { }, Grace, forceClose: () => { forced = true; release.Set(); });

        Assert.NotNull(current);
        Assert.True(forced);
        holder.Join();
    }

    [Fact]
    public void If_nothing_can_close_the_old_one_the_new_one_gives_up()
    {
        var name = NewName();
        using var release = new ManualResetEventSlim();
        using var held = new ManualResetEventSlim();
        var holder = new Thread(() =>
        {
            using var m = new Mutex(true, name);
            held.Set();
            release.Wait();
            m.ReleaseMutex();
        });
        holder.Start();
        held.Wait();

        var current = InstanceGuard.Acquire(name, () => { }, Grace, forceClose: () => { });

        Assert.Null(current);
        release.Set();
        holder.Join();
    }

    [Fact]
    public void An_old_instance_killed_without_releasing_does_not_block_the_new_one()
    {
        // A process killed while holding the mutex leaves it "abandoned"; that must count as free.
        var name = NewName();
        var holder = new Thread(() => { _ = new Mutex(true, name); });   // thread ends still owning it
        holder.Start();
        holder.Join();

        using var current = InstanceGuard.Acquire(name, () => { }, Grace);

        Assert.NotNull(current);
    }

    [Fact]
    public void Disposing_frees_the_place_without_telling_anyone_to_exit()
    {
        var name = NewName();
        var told = false;
        var first = InstanceGuard.Acquire(name, () => told = true, Grace)!;
        first.Dispose();

        using var second = InstanceGuard.Acquire(name, () => { }, Grace);

        Assert.NotNull(second);
        Assert.False(told);
    }

    [Fact]
    public void Each_new_instance_replaces_the_previous_one()
    {
        var name = NewName();
        var exits = 0;
        InstanceGuard? a = null, b = null;
        a = InstanceGuard.Acquire(name, () => { exits++; a!.Dispose(); }, TimeSpan.FromSeconds(5));
        b = InstanceGuard.Acquire(name, () => { exits++; b!.Dispose(); }, TimeSpan.FromSeconds(5));

        using var c = InstanceGuard.Acquire(name, () => { }, TimeSpan.FromSeconds(5));

        Assert.NotNull(c);
        Assert.Equal(2, exits);
    }
}
