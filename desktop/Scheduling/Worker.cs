using System;
using System.Threading;

// One STA worker owns all leases, wallpaper commands and sampling; no WMI on the UI thread.
sealed class Worker
{
    readonly Engine engine = new Engine();
    readonly AutoResetEvent signal = new AutoResetEvent(false);
    readonly Thread thread;
    readonly object gate = new object ();
    Settings latest;
    bool ending;
    public bool Clean = true;
    readonly Action<Sample> receive;
    public Worker(Action<Sample> callback)
    {
        receive = callback;
        thread = new Thread(Loop)
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    public void Submit(Settings cfg)
    {
        lock (gate)
        {
            if (ending)
                return;
            latest = cfg;
        }

        signal.Set();
    }

    void Loop()
    {
        try
        {
            for (;;)
            {
                signal.WaitOne();
                Settings cfg;
                lock (gate)
                {
                    if (ending)
                        break;
                    cfg = latest;
                    latest = null;
                }

                if (cfg == null)
                    continue;
                var v = engine.Run(cfg);
                receive(v);
            }
        }
        finally
        {
            Clean = engine.Restore();
            signal.Dispose();
        }
    }

    public void End()
    {
        lock (gate)
        {
            if (!ending)
            {
                ending = true;
                signal.Set();
            }
        }
    }

    public bool Done
    {
        get
        {
            return !thread.IsAlive;
        }
    }
}
