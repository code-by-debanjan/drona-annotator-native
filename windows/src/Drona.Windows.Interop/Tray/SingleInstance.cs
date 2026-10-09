namespace Drona.Windows.Interop.Tray;

public sealed class SingleInstance : IDisposable
{
    private readonly Mutex _mutex;
    private readonly EventWaitHandle _show;
    private readonly ManualResetEvent _stop = new(false);
    private readonly Thread _owner;
    private Thread? _listener;
    private volatile bool _disposed;

    public SingleInstance(string name = "DronaAnnotator")
    {
        _show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\" + name + ".Show");
        _mutex = new Mutex(false, @"Local\" + name);
        var acquired = false;
        Exception? error = null;
        using var ready = new ManualResetEventSlim();
        _owner = new Thread(() =>
        {
            try
            {
                try { acquired = _mutex.WaitOne(0); }
                catch (AbandonedMutexException) { acquired = true; }
            }
            catch (Exception exception) { error = exception; }
            finally { ready.Set(); }
            if (acquired)
            {
                _stop.WaitOne();
                _mutex.ReleaseMutex();
            }
        }) { IsBackground = true, Name = "Drona instance mutex owner" };
        _owner.Start();
        ready.Wait();
        if (error is not null)
        {
            Dispose();
            throw new InvalidOperationException("Could not acquire the app instance mutex.", error);
        }
        IsPrimary = acquired;
    }

    public bool IsPrimary { get; }

    public void NotifyPrimary()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _show.Set();
    }

    public void StartListening(Action showToolbar)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!IsPrimary) { throw new InvalidOperationException("Only the primary instance can listen."); }
        if (_listener is not null) { throw new InvalidOperationException("The instance listener is already running."); }
        _listener = new Thread(() =>
        {
            WaitHandle[] handles = [_stop, _show];
            while (WaitHandle.WaitAny(handles) == 1)
            {
                if (_disposed) { return; }
                showToolbar();
            }
        }) { IsBackground = true, Name = "Drona instance activation" };
        _listener.Start();
    }

    public void Dispose()
    {
        if (_disposed) { return; }
        _disposed = true;
        _stop.Set();
        if (_listener is not null && _listener != Thread.CurrentThread) { _listener.Join(); }
        _owner.Join();
        _show.Dispose();
        _mutex.Dispose();
        _stop.Dispose();
    }
}