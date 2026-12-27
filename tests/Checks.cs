using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Runtime.InteropServices;

partial class Studio
{
    internal void Mock(Sample s)
    {
        data = s;
        Refresh();
    }

    internal bool OptionalShown()
    {
        return current == 3 && wallBox != null && wallBox.Visibility == Visibility.Visible;
    }

    internal bool OverviewOK()
    {
        return current == 0 && toggles.ContainsKey("dynamic") && !toggles.ContainsKey("wall");
    }

    internal void Page(int i)
    {
        Navigate(i);
    }

    internal void CheckDependencies()
    {
        bool dynamicEnabled = opt["dynamic"];
        opt["dynamic"] = false;
        Refresh();
        if (toggles["web"].IsEnabled || toggles["wall"].IsEnabled)
            throw new Exception("background gating");
        opt["dynamic"] = true;
        Refresh();
        if (!toggles["web"].IsEnabled || !toggles["wall"].IsEnabled)
            throw new Exception("background restore");
        opt["dynamic"] = dynamicEnabled;
        Refresh();
    }

    internal void Render(string file, int w, int h, double scale)
    {
        nav.Height = h < 505 ? 245 : 294;
        Adapt(w);
        nav.Height = h < 505 ? 245 : 294;
        var root = (FrameworkElement)Content;
        var sz = new Size(w, h);
        root.Measure(sz);
        root.Arrange(new Rect(sz));
        root.UpdateLayout();
        var bmp = new RenderTargetBitmap((int)(w * scale), (int)(h * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bmp.Render(root);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using (var f = File.Open(file, FileMode.CreateNew))
            encoder.Save(f);
        CheckSize(root, w);
    }

    static void CheckSize(DependencyObject el, double max)
    {
        var t = el as TextBlock;
        if (t != null && t.Visibility == Visibility.Visible && t.ActualWidth > max + 2)
            throw new Exception("Width: " + t.Text);
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(el); i++)
            CheckSize(VisualTreeHelper.GetChild(el, i), max);
    }
}

class Checks
{
    static void Needs(bool ok, string message)
    {
        if (!ok)
            throw new Exception(message);
    }

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            var bg = new BackgroundLoad();
            Needs(!bg.Observe(7, true, 0, 75, 0), "single spike");
            Needs(!bg.Observe(7, true, 0.1, 90, 0), "duplicate event");
            Needs(!bg.Observe(7, true, 4, 40, 1), "small load");
            Needs(!bg.Observe(7, true, 8, 70, 0) && bg.Observe(7, true, 12, 71, 0), "cpu sustained");
            Needs(bg.Observe(7, true, 16, 30, 2) && bg.Observe(7, true, 20, 32, 2) && !bg.Observe(7, true, 24, 30, 2), "recovery");
            Needs(!bg.Observe(7, true, 28, 30, 6) && bg.Observe(7, true, 32, 30, 7), "web sustained");
            Needs(!bg.Observe(7, false, 33, 90, 12), "toggle");
            Needs(!bg.Observe(7, true, 36, 90, 12) && !bg.Observe(8, true, 40, 90, 12), "session");
            Needs(!bg.Observe(0, true, 44, 99, 12), "no session");
            Needs(!bg.Observe(7, true, 48, 90, 12, 11) && !bg.Observe(7, true, 52, 90, 12, 12), "reused PID");
            Console.WriteLine("Background policy checks OK");
            Needs(Native.live_abi() == Native.Abi, "ABI");
            int idle = Native.live_idle(1);
            Needs(idle == 0 || idle == 1, "idle snapshot");
            string license = Studio.LicenseText();
            Needs(license.Contains("GX-NOClaude") && license.Contains("禁止商用") && license.Contains("Anthropic"), "license");
            if (File.Exists("LICENSE")) Needs(license == File.ReadAllText("LICENSE"), "embedded license mismatch");
            Console.WriteLine("GX-NOClaude OK");
            CoreMap.Init();
            Console.WriteLine(CoreMap.Description);
            Needs(Roles.Classify("kwailive.exe --type=renderer") == "网页", "role");
            Needs(Roles.Classify("kwailive.exe --type=gpu-process") == "GPU", "gpu");
            Needs(Native.live_select(1, 1) == 1 && Native.live_select(4, 1) == 0, "selection");
            using (var plan = new Planner())
            {
                plan.Update(Enumerable.Repeat(23.0, CoreMap.Count).ToArray(), 0);
                Console.WriteLine(plan.Describe(true, true, true));
                if (args.Length > 0 && args[0] == "native")
                {
                    using (var meter = new CpuLoad())
                    {
                        meter.Read();
                        Thread.Sleep(1200);
                        var load = meter.Read();
                        Needs(load != null, "meter");
                        plan.Update(load, 4);
                    }

                    using (var p = Process.GetCurrentProcess())
                    {
                        var old = p.PriorityClass;
                        foreach (var role in new[]
                        {
                            "网页",
                            "主程序",
                            "OBS",
                            "GPU",
                            "Node"
                        }

                        )
                        {
                            using (var lease = new Lease(Process.GetProcessById(p.Id), role))
                            {
                                var target = plan.Target(role);
                                try
                                {
                                    lease.Apply(target, true);
                                    p.Refresh();
                                    Console.WriteLine(role + " " + p.PriorityClass + " " + target.Length);
                                }
                                finally
                                {
                                    Needs(lease.Restore(), "restore");
                                }

                                p.Refresh();
                                Needs(p.PriorityClass == old, "priority mismatch");
                            }
                        }
                    }

                    var cached = plan.Target("主程序");
                    Needs(Object.ReferenceEquals(cached, plan.Target("GPU")), "cached CPU sets");
                    plan.Step(false, true);
                    Needs(plan.primary == null && plan.Target("主程序").Length == 0, "read-only mode");
                    Thread.Sleep(2100);
                    plan.Step(false, true);
                    Needs(plan.load != null && plan.load.Length == CoreMap.Count, "standby meter");
                    plan.Step(false, false);
                    Needs(plan.load == null, "stop standby");
                    Console.WriteLine("Native checks OK");
                    return 0;
                }
            }

            var app = new Application();
            var studio = new Studio(null);
            Needs(studio.Title == "直播优化助手", "product title");
            var v = new Sample();
            var sys = new HostMeter();
            sys.Read(v);
            Thread.Sleep(300);
            sys.Read(v);
            studio.Mock(v);
            string prefix = args.Length > 0 ? args[0] : "test";
            Needs(studio.OverviewOK(), "home");
            studio.Page(3);
            studio.CheckDependencies();
            Needs(!studio.OptionalShown(), "hidden without plugin");
            v.HasWall = true;
            studio.Mock(v);
            Needs(studio.OptionalShown(), "running plugin");
            studio.Render(prefix + "-present.png", 1000, 710, 1);
            v.HasWall = false;
            studio.Mock(v);
            Needs(!studio.OptionalShown(), "plugin exit");
            Console.WriteLine("Optional UI checks OK");
            studio.Page(0);
            studio.Render(prefix + "-main.png", 1000, 710, 1.5);
            for (int i = 0; i < 6; i++)
            {
                studio.Page(i);
                studio.Render(prefix + i + ".png", 760, 620, 1.25);
                studio.Render(prefix + i + "a.png", 1000, 710, 1);
                studio.Render(prefix + i + "s.png", 698, 456, 1.5);
                studio.Render(prefix + i + "d.png", 1000, 696, 2.0);
            }

            v.On = true;
            v.HasKwai = true;
            v.HasOBS = true;
            v.HasWeb = true;
            v.Active = 8;
            v.Fps = "60";
            v.Resolution = "1920x1080";
            v.Policy = "快手 8 核   /   OBS 8 核   /   网页 3 核";
            v.Roles = "主程序  ·  GPU  ·  Node  ·  网页 ×4  ·  OBS";
            studio.Mock(v);
            studio.Page(0);
            studio.Render(prefix + "-active.png", 698, 456, 1.25);
            studio.Page(2);
            var standby = new Sample
            {
                Policy = "待命"
            };
            using (var plan = new Planner())
            {
                plan.Step(false, true);
                Thread.Sleep(2100);
                plan.Step(false, true);
                standby.Loads = plan.load;
                standby.NoCounters = plan.Unavailable;
            }

            studio.Mock(standby);
            studio.Render(prefix + "chart.png", 1000, 710, 1);
            Console.WriteLine("Rendered all 6 pages");
            return 0;
        }
        catch (Exception e)
        {
            Console.WriteLine(e.GetBaseException().GetType().Name + " " + e.GetBaseException().Message);
            return 1;
        }
    }
}
