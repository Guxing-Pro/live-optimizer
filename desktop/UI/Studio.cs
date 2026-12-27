using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Shell;
using System.Windows.Input;
using System.Threading;
using System.ComponentModel;
using WF = System.Windows.Forms;

partial class Studio
{
    Grid layout, content;
    TextBlock title;
    WF.NotifyIcon tray;
    WF.ToolStripMenuItem pause;
    Worker worker;
    EventWaitHandle wake;
    DispatcherTimer clock;
    RegisteredWaitHandle onWake;
    bool exiting, closing, done;
    int wait;
    void Change()
    {
        running = !running;
        Request();
        Refresh();
    }

    void Request()
    {
        if (worker != null && !closing)
            worker.Submit(new Settings(opt, mode, running, IsVisible, current == 2, current == 0 || current == 4));

    }

    void Receive(Sample result)
    {
        Dispatcher.BeginInvoke(new Action(delegate
        {
            if (!closing)
            {
                data = result;
                Refresh();
                SetInterval();
            }
        }));
    }

    void Reveal()
    {
        if (closing)
            return;
        EnsurePanel();
        ShowInTaskbar = true;
        Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
        Refresh();
        SetInterval();
        Request();
    }

    void HideTray()
    {
        if (!closing)
        {
            Hide();
            ShowInTaskbar = false;
            SetInterval();
            if (current == 2)
                Request();
        }
    }

    void Exit()
    {
        exiting = true;
        Close();
    }

    void InitTray()
    {
        var menu = new WF.ContextMenuStrip();
        menu.Items.Add("显示面板", null, delegate
        {
            Reveal();
        });
        pause = new WF.ToolStripMenuItem("还原并暂停");
        pause.Click += delegate
        {
            Change();
        };
        menu.Items.Add(pause);
        menu.Items.Add(new WF.ToolStripSeparator());
        menu.Items.Add("还原并退出", null, delegate
        {
            Exit();
        });
        tray = new WF.NotifyIcon
        {
            Text = "直播优化助手",
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(WF.Application.ExecutablePath) ?? System.Drawing.SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true
        };
        tray.DoubleClick += delegate
        {
            Reveal();
        };
    }

    void OnClose(object sender, CancelEventArgs args)
    {
        if (done)
            return;
        if (!exiting && opt["minimize"])
        {
            args.Cancel = true;
            HideTray();
            return;
        }

        args.Cancel = true;
        if (closing)
            return;
        closing = true;
        IsEnabled = false;
        if (railStatus != null)
            railStatus.Text = "还原中";
        if (onWake != null)
            onWake.Unregister(null);
        worker.End();
        clock.Interval = TimeSpan.FromMilliseconds(100);
        clock.Start();
    }

    void Pulse(object sender, EventArgs args)
    {
        if (closing)
        {
            if (!worker.Done && ++wait < 150)
                return;
            if (!worker.Done || !worker.Clean)
            {
                clock.Stop();
                MessageBox.Show("部分调度设置未能还原，请检查相关应用的运行状态。", "直播优化助手");
            }

            done = true;
            clock.Stop();
            tray.Visible = false;
            tray.Dispose();
            Close();
            return;
        }

        Request();
    }

    void SetInterval()
    {
        if (clock == null || closing)
            return;
        if (!running && !IsVisible && data.Errors == 0)
        {
            clock.Stop();
            return;
        }
        var period = TimeSpan.FromSeconds(opt["economy"] && !IsVisible && !data.On && data.Errors == 0 ? 10 : 4);
        if (clock.Interval != period)
            clock.Interval = period;
        if (!clock.IsEnabled)
            clock.Start();
    }

    void Start(bool auto)
    {
        InitTray();
        worker = new Worker(Receive);
        Closing += OnClose;
        StateChanged += delegate
        {
            if (WindowState == WindowState.Minimized)
                HideTray();
        };
        clock = new DispatcherTimer();
        clock.Tick += Pulse;
        if (wake != null)
            onWake = ThreadPool.RegisterWaitForSingleObject(wake, delegate
            {
                if (!Dispatcher.HasShutdownStarted)
                    Dispatcher.BeginInvoke(new Action(Reveal));
            }, null, Timeout.Infinite, false);
        if (!auto)
        {
            EnsurePanel();
            Show();
            Refresh();
        }
        SetInterval();
        Request();
    }

    void Navigation()
    {
        nav.Children.Clear();
        for (int j = 0; j < Names.Length; j++)
        {
            int i = j;
            bool chosen = i == current;
            var icon = IconOf(Symbols[i], chosen ? Blue : "#687387", 20);
            icon.Margin = M(13, 0, 13);
            var btn = Btn(Names[i], H(icon, T(Names[i], 14.5, chosen ? Blue : "#343B49", chosen)), () => Navigate(i));
            btn.HorizontalContentAlignment = HorizontalAlignment.Left;
            btn.Background = chosen ? B("#E3EFFF") : Brushes.Transparent;
            btn.Margin = M(0, 2, 0, 2);
            nav.Children.Add(btn);
        }
    }

    void Move(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
            return;
        if (e.ClickCount == 2)
        {
            Zoom();
            return;
        }

        if (e.LeftButton == MouseButtonState.Pressed)
            try
            {
                DragMove();
            }
            catch (InvalidOperationException)
            {
            }
    }

    void Zoom()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    Button ChromeButton(string key, string desc, Action a)
    {
        var x = Btn(desc, IconOf(key, Gray, 17), a);
        x.Width = 39;
        x.Height = 32;
        x.ToolTip = desc;
        return x;
    }

    public Studio(EventWaitHandle e)
    {
        wake = e;
        ReadPrefs();
        if (e == null)
            EnsurePanel();
    }

    void EnsurePanel()
    {
        if (layout != null)
            return;
        Resources[typeof(ScrollBar)] = ThumbStyle();
        Title = "直播优化助手";
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Brushes.White;
        WindowStyle = WindowStyle.None;
        var area = SystemParameters.WorkArea;
        Width = Math.Min(area.Width, 1000);
        Height = Math.Min(area.Height, 710);
        MinWidth = Math.Min(698, area.Width);
        MinHeight = Math.Min(445, area.Height);
        FontFamily = new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        WindowChrome.SetWindowChrome(this, new WindowChrome { ResizeBorderThickness = new Thickness(6), CaptionHeight = 0, GlassFrameThickness = new Thickness(1), CornerRadius = new CornerRadius(12), UseAeroCaptionButtons = false });
        layout = Row(204, -1);
        var left = Col(90, -1, 0);
        left.Background = B("#F6F7FA");
        var mark = Tile("wave", Blue, 34);
        mark.Background = Gradient("#36AEFF", "#086AFF");
        mark.Margin = M(0, 0, 9);
        var name = T("直播优化助手", 16, Ink, true);
        var brand = H(mark, name);
        brand.Margin = M(15, 0, 0, 0);
        brand.Background = Brushes.Transparent;
        brand.MouseLeftButtonDown += Move;
        Add(left, brand);
        sidebar = new StackPanel
        {
            Margin = M(14, 8, 14, 8)
        };
        nav = new UniformGrid
        {
            Rows = Names.Length,
            Columns = 1,
            Height = 294
        };
        sidebar.Children.Add(nav);
        var sideScroll = new ScrollViewer
        {
            Content = sidebar,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        Add(left, sideScroll, 0, 1);
        light = new Ellipse
        {
            Width = 8,
            Height = 8,
            Margin = M(0, 0, 9),
            VerticalAlignment = VerticalAlignment.Center
        };
        railStatus = T("自动待命", 13, Ink, true);
        var info = H(light, railStatus);
        info.Margin = M(28, 19, 12, 22);
        Add(left, Stack(Rule(18), info), 0, 2);
        Add(layout, new Border { Child = left, BorderBrush = B("#E8EAF0"), BorderThickness = M(0, 0, 1) });
        content = Col(0, -1);
        var top = Row(-1, 0);
        top.Margin = M(32, 0, 14, 0);
        title = T("概览", 26, Ink, true);
        title.Margin = M(0, 22, 0, 17);
        var drag = new Border
        {
            Background = Brushes.Transparent,
            Child = title
        };
        drag.MouseLeftButtonDown += Move;
        Add(top, drag);
        var controls = H(ChromeButton("min", "最小化到托盘", HideTray), ChromeButton("max", "最大化或还原", Zoom), ChromeButton("close", "关闭", Close));
        controls.VerticalAlignment = VerticalAlignment.Top;
        controls.Margin = M(0, 10);
        Add(top, controls, 1);
        Add(content, top);
        panel = new StackPanel
        {
            Margin = M(32, 3, 32, 22),
            MaxWidth = 1040
        };
        scroll = new ScrollViewer
        {
            Content = panel,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            PanningMode = PanningMode.VerticalOnly
        };
        Add(content, scroll, 0, 1);
        Add(layout, content, 1);
        Content = new Border
        {
            Child = layout,
            BorderThickness = new Thickness(1),
            BorderBrush = B("#DDE2E9"),
            Background = Brushes.White
        };
        SizeChanged += delegate
        {
            Adapt(ActualWidth);
        };
        Navigate(0);
    }

    void Adapt(double width)
    {
        bool compact = width < 850;
        UpdateChart();
        nav.Height = ActualHeight > 0 && ActualHeight < 505 ? 245 : 294;
        layout.ColumnDefinitions[0].Width = new GridLength(compact ? 177 : 204);
        double x = compact ? 16 : 32;
        panel.Margin = M(x, 3, x, 20);
        content.Children[0].SetValue(MarginProperty, M(x, 0, 12, 0));
    }

    [STAThread]
    public static int Main(string[] args)
    {
        bool auto = args.Length == 1 && args[0] == "--auto";
        if (args.Length != 0 && !auto)
            return 2;
        try
        {
            bool first;
            // Keep the shared instance ID: two schedulers must not manage the same process.
            using (var single = new Mutex(true, @"Local\Live60_Kwai_8c17", out first))
            using (var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Live60_Kwai_8c17_show"))
            {
                if (!first)
                {
                    if (!auto)
                        signal.Set();
                    return 0;
                }

                if (Native.live_abi() != Native.Abi)
                    throw new BadImageFormatException();
                CoreMap.Init();
                var app = new Application
                {
                    ShutdownMode = ShutdownMode.OnMainWindowClose
                };
                var form = new Studio(signal);
                app.MainWindow = form;
                form.Start(auto);
                return app.Run();
            }
        }
        catch (UnauthorizedAccessException)
        {
            if (!auto)
                MessageBox.Show("请从系统托盘打开已在运行的助手，或检查当前账户权限。", "直播优化助手");
            return 3;
        }
        catch (Exception ex)
        {
            if (!auto)
                MessageBox.Show("启动失败，请确认系统架构与 .NET Framework 环境。\n" + ex.GetBaseException().GetType().Name, "直播优化助手");
            return 1;
        }
    }
}
