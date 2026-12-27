using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

sealed class Planner : IDisposable
{
    CpuLoad meter = new CpuLoad();
    public double[] load;
    public int[] primary, obs, web;
    static readonly uint[] Empty = new uint[0];
    readonly ulong[] masks = new ulong[3];
    readonly ulong[] previous = new ulong[3];
    readonly uint[][] targets = { Empty, Empty, Empty };
    readonly List<uint>[] physical = CoreMap.cores.Values.ToArray();
    readonly int[] classes;
    public bool IsHot;
    public int Mode;
    public bool Favor = true;
    bool degraded;
    public Planner() : this(CoreMap.Ready ? CoreMap.Classes : new int[0])
    {
    }

    public Planner(int[] tiers)
    {
        classes = tiers;
    }

    Stopwatch time = Stopwatch.StartNew();
    IntPtr ptr;
    double lastRead = -100;
    int bad;
    public void Dispose()
    {
        meter.Dispose();
        Reset();
    }

    void Reset()
    {
        primary = obs = web = null;
        Array.Clear(previous, 0, previous.Length);
        targets[0] = targets[1] = targets[2] = Empty;
        load = null;
        lastRead = -100;
        if (ptr != IntPtr.Zero)
        {
            Native.live_drop(ptr);
            ptr = IntPtr.Zero;
        }

        bad = 0;
        IsHot = false;
        degraded = false;
    }

    public bool Unavailable
    {
        get
        {
            return degraded;
        }
    }

    public void Step(bool enabled, bool inspect = false)
    {
        bool schedule = enabled && CoreMap.Adaptive;
        if (!CoreMap.Ready || (!schedule && !inspect))
        {
            Dispose();
            return;
        }

        // Drop preferences immediately, even if the next sample is not due.
        if (!schedule && ptr != IntPtr.Zero)
            Reset();

        double now = time.Elapsed.TotalSeconds;
        if (now - lastRead < 2)
            return;
        lastRead = now;
        double[] sample;
        try
        {
            sample = meter.Read();
        }
        catch
        {
            sample = null;
        }

        if (sample == null)
        {
            if (++bad >= 3)
            {
                Dispose();
                degraded = true;
            }

            return;
        }

        bad = 0;
        degraded = false;
        if (schedule)
            Update(sample, now);
        else
            load = sample;
    }

    int[] Get(ulong m)
    {
        return m == 0 ? null : Enumerable.Range(0, classes.Length).Where(i => (m & (1UL << i)) != 0).ToArray();
    }

    public void Update(double[] sample, double now)
    {
        if (classes.Length != sample.Length)
        {
            Reset();
            return;
        }

        if (ptr == IntPtr.Zero)
            ptr = Native.live_plan();
        if (load == null || load.Length != classes.Length)
            load = new double[classes.Length];
        int rc = Native.live_tick(ptr, sample, classes, classes.Length, now, Mode, Favor ? 1 : 0, masks, load);
        if (rc < 0)
        {
            Reset();
            degraded = true;
            return;
        }

        IsHot = rc == 2;
        if (masks[0] == previous[0] && masks[1] == previous[1] && masks[2] == previous[2])
            return;
        primary = Get(masks[0]);
        obs = Get(masks[1]);
        web = Get(masks[2]);
        targets[0] = Expand(primary);
        targets[1] = Expand(obs);
        targets[2] = Expand(web);
        Array.Copy(masks, previous, masks.Length);
    }

    uint[] Expand(int[] pool)
    {
        if (pool == null || physical.Length != classes.Length)
            return Empty;
        return pool.SelectMany(i => physical[i]).OrderBy(id => id).ToArray();
    }

    public uint[] Target(string role)
    {
        return targets[role == "网页" ? 2 : role == "OBS" ? 1 : 0];
    }

    public string Describe(bool hasKwai, bool hasObs, bool allowWeb)
    {
        if (!CoreMap.Ready || classes.Length < 5)
            return "系统选核";
        if (degraded)
            return "计数器不可用 · 系统选核";
        if (load == null)
            return "采样中";
        if (primary == null)
            return "高负载 · 系统选核";
        var parts = new List<string>();
        if (hasKwai)
            parts.Add("快手 " + primary.Length + " 核");
        if (hasObs)
            parts.Add("OBS " + obs.Length + " 核");
        if (hasKwai && allowWeb)
            parts.Add("网页 " + web.Length + " 核");
        return String.Join("   /   ", parts);
    }
}
