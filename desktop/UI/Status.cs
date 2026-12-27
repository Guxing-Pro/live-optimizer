using System;
using System.Windows;
using System.Windows.Controls;

partial class Studio
{
    string Pct(double n)
    {
        return n < 0 ? "—" : n.ToString("0") + "%";
    }

    void Refresh()
    {
        var v = data;
        string phase = !running ? "已暂停" : v.Errors > 0 ? "调度异常" : v.On ? "调度中" : "待命";
        if (tray != null)
        {
            string caption = "直播优化助手 · " + phase;
            if (tray.Text != caption)
                tray.Text = caption;
            string label = running ? "还原并暂停" : "继续调度";
            if (pause.Text != label)
                pause.Text = label;
            if (!IsVisible)
                return;
        }

        if (light == null)
            return;
        light.Fill = B(!running ? "#A8B1BE" : v.Errors > 0 ? Orange : Green);
        railStatus.Text = phase;
        switch (current)
        {
            case 0:
                toggles["run"].IsChecked = running;
                Put("sub", !running ? "已暂停" : v.Errors > 0 ? "部分进程未调整，请检查权限" : v.On ? v.Active + " 个进程" : opt["obsSolo"] ? "等待快手或 OBS" : "等待快手启动");
                Put("hint", !running ? "" : !CoreMap.Adaptive ? "系统选核" : v.Hot ? "高负载 · 系统选核" : "");
                Metrics(v);
                break;
            case 1:
                Put("roles", v.Roles);
                Enable("boost", mode != 2);
                break;
            case 2:
                Put("model", CoreMap.Model.Replace("(R)", "").Replace("(TM)", "").Replace("  ", " ") + "   ·   " + CoreMap.Description);
                Put("policy", running ? v.Policy : "已暂停");
                Put("guard", running && v.Hot ? "已交还系统选核" : "平均 ≥ 80%   ·   即时 ≥ 92%");
                Enable("hybrid", opt["split"]);
                UpdateChart();
                break;
            case 3:
                wallBox.Visibility = v.HasWall ? Visibility.Visible : Visibility.Collapsed;
                Enable("web", opt["dynamic"]);
                Enable("wall", opt["dynamic"]);
                Put("background", !opt["dynamic"] ? "已关闭" : !running ? "已暂停" : !v.On ? "待命" : v.WebLow ? "已请求网页降载" : v.HasWeb && opt["web"] ? "监测中" : "无需调整");
                Put("wall", opt["dynamic"] && opt["wall"] ? v.Wallpaper : "已关闭");
                break;
            case 4:
                Metrics(v);
                Put("details", v.Details);
                Put("time", v.Time);
                Put("kwai", !running ? "—" : v.HasKwai ? String.Format("CPU {0:0.0}%   ·   网页 {1:0.0}%", v.Kwai, v.Web) : "未运行");
                Put("obs", !running ? "—" : v.HasOBS ? String.Format("CPU {0:0.0}%", v.OBS) : "未运行");
                break;
            case 5:
                Put("about", "Rust   ·   " + (Environment.Is64BitProcess ? "x64" : "x86") + "   ·   " + (Options.Admin() ? "管理员" : "普通权限"));
                break;
        }
    }

    void Enable(string key, bool enabled)
    {
        CheckBox item;
        if (!toggles.TryGetValue(key, out item))
            return;
        item.IsEnabled = enabled;
        item.IsChecked = enabled && opt[key];
        item.Opacity = enabled ? 1 : 0.5;
    }

    void Metrics(Sample v)
    {
        Put("cpu", Pct(v.Processor));
        Put("cpuDesc", CoreMap.Multi ? "当前处理器组" : CoreMap.Ready ? CoreMap.Count + " 核 · " + CoreMap.Threads + " 线程" : "系统采样");
        Put("mem", Pct(v.Memory));
        Put("memDesc", v.Total <= 0 ? "采样中" : String.Format("{0:0.0} / {1:0.0} GB", v.Used, v.Total));
        bool valid = running && opt["logs"] && v.Fps != "—";
        Put("fps", valid ? v.Fps + " FPS" : "—");
        Put("fpsDesc", !opt["logs"] ? "已关闭" : !running ? "已暂停" : valid ? v.Resolution : "等待推流");
        Level("cpu", v.Processor / 100);
        Level("mem", v.Memory / 100);
        double fps;
        Level("fps", valid && Double.TryParse(v.Fps, out fps) ? fps / 60 : 0);
    }
}
