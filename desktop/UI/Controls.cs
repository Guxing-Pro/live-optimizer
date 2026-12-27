using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Collections.Generic;

partial class Studio
{
    static readonly string[] Names =
    {
        "概览",
        "进程",
        "CPU 核心",
        "直播优化",
        "性能",
        "设置"
    };
    static readonly string[] Symbols =
    {
        "home",
        "layers",
        "cpu",
        "tune",
        "chart",
        "gear"
    };
    static readonly string[] Profiles =
    {
        "均衡",
        "直播优先",
        "低干扰"
    };
    int current, mode;
    bool running = true, login, loginOkay = true;
    Dictionary<string, bool> opt = new Dictionary<string, bool>();
    static readonly Dictionary<string, bool> Defaults = new Dictionary<string, bool>
    {
        { "dynamic", true },
        { "boost", true },
        { "gpu", true },
        { "node", true },
        { "obs", true },
        { "web", true },
        { "split", true },
        { "hybrid", true },
        { "wall", true },
        { "obsSolo", false },
        { "logs", true },
        { "economy", true },
        { "minimize", false }
    };
    Dictionary<string, TextBlock> labels = new Dictionary<string, TextBlock>();
    Dictionary<string, CheckBox> toggles = new Dictionary<string, CheckBox>();
    Dictionary<string, Border> meters = new Dictionary<string, Border>();
    ScrollViewer scroll;
    StackPanel panel;
    UniformGrid nav;
    StackPanel sidebar;
    Border wallBox;
    Sample data = new Sample();
    TextBlock railStatus;
    Ellipse light;
    void ReadPrefs()
    {
        foreach (var kv in Defaults)
            opt[kv.Key] = Options.Get(kv.Key, kv.Value);
        mode = Options.Mode();
        try
        {
            login = Options.Startup(null);
        }
        catch
        {
            loginOkay = false;
        }
    }

    void Save(string key, bool b)
    {
        if (!Options.Save(key, b))
            MessageBox.Show("无法保存此项，下次启动时需要重新选择。", "直播优化助手");
        opt[key] = b;
        Request();
        Refresh();
    }

    void Reset()
    {
        if (MessageBox.Show("恢复默认调度选项？登录启动状态不会改变。", "直播优化助手", MessageBoxButton.OKCancel) != MessageBoxResult.OK)
            return;
        foreach (var kv in Defaults)
        {
            opt[kv.Key] = kv.Value;
            Options.Save(kv.Key, kv.Value);
        }

        SetMode(0);
    }

    void SetMode(int i)
    {
        mode = i;
        try
        {
            Options.SaveMode(i);
        }
        catch
        {
            MessageBox.Show("仅本次运行使用此模式。");
        }

        Navigate(current, false);
        Request();
    }

    TextBlock Bind(string key, int size = 14, string color = Gray, bool strong = false)
    {
        var t = T("", size, color, strong);
        labels[key] = t;
        return t;
    }

    void Put(string k, string text)
    {
        TextBlock t;
        if (labels.TryGetValue(k, out t) && t.Text != text)
            t.Text = text;
        if (k == "hint" && t != null)
            t.Visibility = String.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
    }

    CheckBox Flip(string k, string title, bool enabled = true)
    {
        var c = Switch(title, k == "run" ? running : opt[k] && enabled, b =>
        {
            if (k == "run")
                Change();
            else
                Save(k, b);
        }, enabled);
        toggles[k] = c;
        return c;
    }

    Grid Option(string k, string ico, string c, string title, string desc, bool enabled = true)
    {
        return Setting(ico, c, title, desc, Flip(k, title, enabled));
    }

    UIElement Info(string ico, string color, string title, string key)
    {
        var g = Row(46, -1);
        g.Margin = M(18, 14, 18, 14);
        var i = Tile(ico, color);
        i.HorizontalAlignment = HorizontalAlignment.Left;
        Add(g, i);
        var b = Bind(key, 13);
        b.Margin = M(0, 4);
        Add(g, Stack(T(title, 15, Ink, true), b), 1);
        return g;
    }

    void Append(FrameworkElement item, int top = 0)
    {
        item.Margin = M(0, top);
        panel.Children.Add(item);
    }

    void Section(string name)
    {
        Append(T(name, 17, Ink, true), 21);
        panel.Children.Add(new Border { Height = 11 });
    }

    Border Segments()
    {
        var inner = new UniformGrid
        {
            Rows = 1,
            Columns = Profiles.Length
        };
        var hints = new[]
        {
            "快手和 OBS 各偏好约 80% 的物理核，可共享。",
            "主进程优先，缩小网页进程的偏好范围。",
            "不提升优先级，选核间隔至少 36 秒。"
        };
        for (int j = 0; j < Profiles.Length; j++)
        {
            int i = j;
            var b = Btn(Profiles[i], T(Profiles[i], 13.5, i == mode ? Blue : Gray, i == mode), () => SetMode(i));
            Help(b, hints[i]);
            b.Height = 34;
            b.Background = i == mode ? Brushes.White : Brushes.Transparent;
            inner.Children.Add(b);
        }

        return Card(inner, 3, "#EFF1F5", 12, false);
    }

    Border Banner()
    {
        var r = Row(62, -1, 0);
        r.Margin = M(22, 20, 22, 20);
        var tile = Tile("bolt", Blue, 48);
        tile.Background = Gradient("#39A9FF", "#056AF2");
        tile.HorizontalAlignment = HorizontalAlignment.Left;
        Add(r, tile);
        var line = Bind("sub", 13, Gray);
        line.Margin = M(0, 5, 12);
        Add(r, Stack(T("智能调度", 18, Ink, true), line), 1);
        Add(r, Flip("run", "智能调度"), 2);
        var box = Card(r, 0, "#F1F7FF", 18, false);
        box.Background = Gradient("#EDF5FF", "#F4F9FF");
        return box;
    }

    Border Metric(string key, string name, string icon, string color)
    {
        var ico = IconOf(icon, color, 18);
        ico.Margin = M(0, 0, 7);
        var n = Bind(key, 26, Ink, true);
        n.FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI");
        n.Margin = M(0, 8, 0, 6);
        var desc = Bind(key + "Desc", 12, Gray);
        var track = Card(null, 0, "#EFF2F6", 3, false);
        track.Height = 4;
        track.Margin = M(0, 10);
        var progress = Card(null, 0, color, 3, false);
        progress.Height = 4;
        progress.RenderTransformOrigin = new Point(0, 0.5);
        progress.RenderTransform = new ScaleTransform(0, 1);
        track.Child = progress;
        meters[key] = progress;
        var card = Card(Stack(H(ico, T(name, 13, Gray, true)), n, desc, track), 16);
        return card;
    }

    void Level(string k, double v)
    {
        Border b;
        if (meters.TryGetValue(k, out b))
        {
            var scale = b.RenderTransform as ScaleTransform;
            if (scale == null || scale.IsFrozen)
            {
                scale = new ScaleTransform(0, 1);
                b.RenderTransform = scale;
            }

            scale.ScaleX = Math.Min(1, Math.Max(0, v));
        }
    }

    void Stats()
    {
        var r = Row(-1, 12, -1, 12, -1);
        Add(r, Metric("cpu", "CPU", "cpu", Blue));
        Add(r, Metric("mem", "内存", "memory", Lilac), 2);
        Add(r, Metric("fps", "帧率", "chart", Mint), 4);
        Append(r, 14);
    }

    Grid Dynamic()
    {
        return Option("dynamic", "tune", Lilac, "后台动态调整", "按负载调整快手网页进程和可用的后台组件。");
    }

    Grid CoresToggle()
    {
        return Option("split", "cpu", Blue, "动态选核", CoreMap.Adaptive ? "根据负载选择物理核，同核线程一起调度。" : "此设备由 Windows 选核。", CoreMap.Adaptive);
    }

    Grid ObsToggle()
    {
        return Option("obs", "camera", Mint, "OBS 联动", "快手运行时同步调度 OBS。");
    }

    void Navigate(int index, bool top = true)
    {
        bool refreshCores = (index == 2) != (current == 2) || (index != current && (index == 0 || index == 4));
        current = index;
        bars = null;
        wallBox = null;
        labels.Clear();
        toggles.Clear();
        meters.Clear();
        panel.Children.Clear();
        double offset = top ? 0 : scroll.VerticalOffset;
        title.Text = Names[index];
        Navigation();
        switch (index)
        {
            case 0:
                Overview();
                break;
            case 1:
                Processes();
                break;
            case 2:
                Cores();
                break;
            case 3:
                Stream();
                break;
            case 4:
                Monitor();
                break;
            case 5:
                General();
                break;
        }

        Refresh();
        scroll.ScrollToVerticalOffset(offset);
        if (refreshCores)
            Request();
    }
}
