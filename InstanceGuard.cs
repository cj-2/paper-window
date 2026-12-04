namespace PaperWindow;

/// <summary>
/// Keeps a single copy of the program running, and lets the newest one win: a new copy asks the running
/// one to exit, waits for it to finish and takes its place. A copy from before this feature (it never
/// listens) is closed by <c>forceClose</c>.
/// </summary>
/// <remarks>
/// A mutex belongs to the thread that took it, so one background thread owns it for the whole life of the
/// guard. It also listens for the "please exit" signal (a named event next to the mutex).
/// The mutex is released only on <see cref="Dispose"/>, i.e. after the program has really closed, so the
/// new copy never starts while the old one is still restoring cursors and the screen filter.
/// </remarks>
internal sealed class InstanceGuard : IDisposable
{
    readonly string _name;
    readonly Action _onReplaced;
    readonly TimeSpan _wait;
    readonly Action? _forceClose;
    readonly ManualResetEventSlim _ready = new();
    readonly ManualResetEventSlim _stop = new();
    readonly Thread _thread;
    bool _acquired;

    InstanceGuard(string name, Action onReplaced, TimeSpan wait, Action? forceClose)
    {
        (_name, _onReplaced, _wait, _forceClose) = (name, onReplaced, wait, forceClose);
        _thread = new Thread(Run) { IsBackground = true, Name = "PaperWindow.InstanceGuard" };
    }

    /// <param name="name">Mutex name; the "please exit" event is <c>name + ".Quit"</c>.</param>
    /// <param name="onReplaced">Called (on another thread) when a newer copy asks this one to exit. It must end up disposing the guard.</param>
    /// <param name="wait">How long to wait for the old copy to leave, both after asking and after forcing.</param>
    /// <param name="forceClose">Last resort for a copy that does not answer (a version without this feature).</param>
    /// <returns>The guard, or <c>null</c> if the place could not be taken (the caller should just exit).</returns>
    public static InstanceGuard? Acquire(string name, Action onReplaced, TimeSpan? wait = null, Action? forceClose = null)
    {
        var guard = new InstanceGuard(name, onReplaced, wait ?? TimeSpan.FromSeconds(5), forceClose);
        guard._thread.Start();
        guard._ready.Wait();
        return guard._acquired ? guard : null;
    }

    void Run()
    {
        using var mutex = new Mutex(false, _name);
        using var quit = new EventWaitHandle(false, EventResetMode.AutoReset, _name + ".Quit");

        _acquired = TakeOwnership(mutex, quit);
        _ready.Set();
        if (!_acquired) return;

        quit.Reset();   // a signal left over from a copy that was killed must not make us leave
        if (WaitHandle.WaitAny([quit, _stop.WaitHandle]) == 0)
        {
            try { _onReplaced(); } catch { /* the request is best effort; the newcomer can still force us */ }
            _stop.Wait();
        }
        mutex.ReleaseMutex();
    }

    bool TakeOwnership(Mutex mutex, EventWaitHandle quit)
    {
        if (Own(mutex, TimeSpan.Zero)) return true;

        quit.Set();                              // polite: ask the running copy to exit
        if (Own(mutex, _wait)) return true;

        if (_forceClose is null) return false;
        _forceClose();                           // it did not answer: close it
        return Own(mutex, _wait);
    }

    // A copy killed while holding the mutex leaves it "abandoned"; for us that simply means free.
    static bool Own(Mutex mutex, TimeSpan timeout)
    {
        try { return mutex.WaitOne(timeout); }
        catch (AbandonedMutexException) { return true; }
    }

    public void Dispose()
    {
        _stop.Set();
        if (Thread.CurrentThread != _thread) _thread.Join(TimeSpan.FromSeconds(2));
    }
}
