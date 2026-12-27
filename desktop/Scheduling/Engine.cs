using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

class Engine
{
    readonly BackgroundLoad bg = new BackgroundLoad();
    readonly Dictionary<int, Lease> active = new Dictionary<int, Lease>();
    Dictionary<int, double> prev = new Dictionary<int, double>();
    Stopwatch watch = Stopwatch.StartNew();
    double lastTick;
    bool canIdle = true;
    readonly HostMeter host = new HostMeter();
    readonly Wallpaper wp = new Wallpaper();
    readonly Planner plan = new Planner();
    public bool Restore()
    {
        prev.Clear();
        bg.Reset();
        Release(new HashSet<int>());
        plan.Dispose();
        return wp.Restore() && active.Count == 0;
    }

    void Release(HashSet<int> keep)
    {
        foreach (var kv in active.ToArray())
        {
            try
            {
                if (!kv.Value.p.HasExited && (keep.Contains(kv.Key) || !kv.Value.Restore()))
                    continue;
                kv.Value.Dispose();
                active.Remove(kv.Key);
            }
            catch
            {
            }
        }
    }

    public Sample Run(Settings cfg)
    {
        var v = new Sample();
        try
        {
            if (!cfg.Visible && !cfg.Running)
            {
                if (!Restore())
                    v.Errors++;
                return v;
            }
            // Never bypass restoration or an active session to save a sample.
            if (!cfg.Visible && canIdle && active.Count == 0 && !wp.Held && Native.live_idle(cfg.Solo ? 1 : 0) == 1)
                return v;
            canIdle = false;
            host.Read(v);
            if (cfg.Mode != plan.Mode || cfg.Hybrid != plan.Favor)
            {
                plan.Dispose();
                plan.Mode = cfg.Mode;
                plan.Favor = cfg.Hybrid;
            }

            if (!cfg.Running)
            {
                if (!Restore())
                    v.Errors++;
                v.Details = "已暂停调度";
                return v;
            }

            using (var batch = new ProcessBatch())
            {
                batch.Read(cfg);
                Scan(cfg, v, batch);
                canIdle = !v.On && !cfg.Inspect && v.Errors == 0;
            }
        }
        catch
        {
            v.Errors++;
            v.Details = "等待下一次采样";
            Restore();
        }

        return v;
    }

    void Scan(Settings cfg, Sample result, ProcessBatch batch)
    {
        double now = watch.Elapsed.TotalSeconds, dt = now - lastTick;
        lastTick = now;
        var list = batch.Items;
        int errors = batch.Errors;
        var main = list.FirstOrDefault(x => x.Item2 == "主程序");
        bool obs = list.Any(x => x.Item2 == "OBS");
        bool on = main != null || (obs && cfg.Solo);
        DateTime start = main == null ? DateTime.MinValue : main.Item1.StartTime;
        var wallpaper = list.Where(x => x.Item2 == "壁纸").Select(x => x.Item1).FirstOrDefault();
        result.HasWall = wallpaper != null;
        if (wallpaper != null || wp.Held)
            wp.Sync(wallpaper, on && cfg.Wall);
        result.HasWeb = main != null && list.Any(p => p.Item2 == "网页");
        plan.Step(on && cfg.Split, cfg.Inspect);
        result.NoCounters = plan.Unavailable;
        Measure(list, dt, result, ref errors);
        result.WebLow = bg.Observe(main == null ? 0 : main.Item1.Id, on && cfg.Web && result.HasWeb, now, result.Processor, result.Web, start.Ticks);
        int bits = cfg.Flags(main != null, obs, result.WebLow);
        Func<string, bool> selected = role => Native.live_select(Native.Index(role), bits) != 0;
        Reconcile(list, selected, cfg, result, errors);
        result.HasKwai = main != null;
        result.HasOBS = obs;
        result.On = on;
        if (!cfg.Visible)
            return;
        result.Wallpaper = cfg.Wall ? wp.Status : "已关闭";
        result.Policy = !on ? "待命" : !cfg.Split ? "系统选核" : plan.Describe(main != null, obs && selected("OBS"), result.WebLow);
        result.Loads = !cfg.Inspect || plan.load == null ? null : plan.load.ToArray();
        result.Hot = plan.IsHot;
        var roles = list.Where(t => t.Item2 != "壁纸").GroupBy(t => t.Item2).Select(g => g.Key + (g.Count() > 1 ? " ×" + g.Count() : "")).ToArray();
        result.Roles = roles.Length == 0 ? "待命" : String.Join("  ·  ", roles);
        if (cfg.Visible && cfg.Logs)
            try
            {
                result.Details = main == null ? (obs ? "仅 OBS" : "待命") : Report.Read(start, result);
            }
            catch
            {
                result.Details = "等待推流";
            }

        if (!cfg.Logs)
            result.Details = "已关闭";
    }

    void Measure(List<Tuple<Process, string>> list, double dt, Sample result, ref int errors)
    {
        var cpu = new Dictionary<int, double>();
        double k = 0, o = 0, w = 0;
        foreach (var pair in list)
        {
            Process p = pair.Item1;
            string role = pair.Item2;
            if (role == "壁纸")
                continue;
            try
            {
                int id = p.Id;
                double v = p.TotalProcessorTime.TotalSeconds;
                cpu[id] = v;
                double usage = prev.ContainsKey(id) && dt > 0.3 ? Math.Max(0, (v - prev[id]) * 100 / (dt * Environment.ProcessorCount)) : 0;
                if (role == "OBS")
                    o += usage;
                else
                {
                    k += usage;
                    if (role == "网页")
                        w += usage;
                }
            }
            catch
            {
                errors++;
            }
        }

        result.Kwai = k;
        result.OBS = o;
        result.Web = w;
        prev = cpu;
    }

    void Reconcile(List<Tuple<Process, string>> list, Func<string, bool> selected, Settings cfg, Sample result, int errors)
    {
        if (list.Count == 0 && active.Count == 0)
        {
            result.Errors = errors;
            return;
        }
        var keep = new HashSet<int>();
        Release(new HashSet<int>(list.Where(x => selected(x.Item2)).Select(x => x.Item1.Id)));
        foreach (var pair in list)
        {
            Process p = pair.Item1;
            string role = pair.Item2;
            try
            {
                int id = p.Id;
                if (!selected(role))
                    continue;
                if (!active.ContainsKey(id))
                {
                    Process held = Process.GetProcessById(id);
                    try
                    {
                        if (held.StartTime != p.StartTime)
                            continue;
                        active[id] = new Lease(held, role);
                        held = null;
                    }
                    finally
                    {
                        if (held != null)
                            held.Dispose();
                    }
                }

                if (active[id].stamp != p.StartTime.Ticks || active[id].role != role)
                {
                    errors++;
                    continue;
                }

                keep.Add(id);
                active[id].Apply(plan.Target(role), cfg.Boost && cfg.Mode != 2);
            }
            catch
            {
                errors++;
            }
        }

        Release(keep);
        result.Active = keep.Count;
        result.Errors = errors + active.Keys.Except(keep).Count();
    }
}
