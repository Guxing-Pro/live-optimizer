using System;
using System.Diagnostics;

sealed class Lease : IDisposable
{
    public Process p;
    public long stamp;
    public string role;
    IntPtr state;
    public Lease(Process proc, string r)
    {
        p = proc;
        stamp = proc.StartTime.Ticks;
        role = r;
        state = Native.live_open(p.Handle, r == "网页" ? 1 : 0, CoreMap.Adaptive ? 1 : 0);
        if (state == IntPtr.Zero)
            throw new InvalidOperationException();
    }

    public void Apply(uint[] ids, bool boost)
    {
        if (Native.live_apply(state, p.Handle, ids, ids.Length, boost ? 1 : 0) == 0)
            throw new InvalidOperationException();
    }

    public bool Restore()
    {
        return p.HasExited || Native.live_restore(state, p.Handle) != 0;
    }

    public void Dispose()
    {
        if (state != IntPtr.Zero)
        {
            Native.live_close(state);
            state = IntPtr.Zero;
        }

        p.Dispose();
    }
}
