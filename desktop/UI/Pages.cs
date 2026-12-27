using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;

partial class Studio
{
    void Overview()
    {
        Append(Banner());
        Stats();
        Section("模式");
        Append(Segments());
        Section("快捷设置");
        Append(Group(CoresToggle(), Dynamic(), ObsToggle()));
        Append(Bind("hint", 12, Gray), 10);
    }

    void Processes()
    {
        Append(Group(Info("layers", Blue, "已识别", "roles")));
        Section("快手直播伴侣");
        Append(Group(Option("boost", "bolt", Orange, "优先级提升", "仅提升普通优先级的受管进程。低干扰模式下不提升。"), Option("gpu", "layers", Blue, "图形进程", "调度图形子进程的 CPU，不改变显卡频率。"), Option("node", "tune", Lilac, "Node 服务", "让快手的 Node 服务跟随主进程。")));
        Section("OBS Studio");
        Append(Group(ObsToggle(), Option("obsSolo", "play", Blue, "独立调度", "只打开 OBS 时也启动调度。")));
    }

    void Cores()
    {
        Append(Group(Info("cpu", Blue, "处理器", "model"), Info("chart", Mint, "核心偏好", "policy")));
        var rows = new List<UIElement>
        {
            CoresToggle()
        };
        if (CoreMap.Adaptive && CoreMap.Classes.Distinct().Count() > 1)
            rows.Add(Option("hybrid", "layers", Lilac, "性能核优先", "参考各核心负载，优先让主进程使用性能核。"));
        Append(Group(rows.ToArray()), 14);
        CoreChart();
        var guard = Info("shield", Green, "负载保护", "guard");
        Append(Group(guard), 12);
    }

    void Stream()
    {
        Append(Group(Dynamic(), Info("chart", Mint, "后台状态", "background")));
        Section("按需优化");
        Append(Group(Option("web", "browser", Blue, "网页降载", "持续高负载时降低快手网页进程优先级，负载回落后还原。不关闭弹幕或礼物。")));
        wallBox = Group(Option("wall", "photo", Mint, "暂停动态壁纸", "仅在 Wallpaper Engine 有播放活动时请求暂停。调度结束后请求恢复。"), Info("play", Green, "Wallpaper Engine", "wall"));
        Append(wallBox, 12);
        Section("推流");
        Append(Group(Option("logs", "chart", Blue, "读取帧率", "仅从快手本地推流日志读取统计。")));
    }

    void Monitor()
    {
        Stats();
        Section("快手推流");
        Append(Group(Info("chart", Blue, "渲染与编码", "details"), Info("clock", Orange, "采样时间", "time")));
        Section("进程占用");
        Append(Group(Info("layers", Blue, "快手直播伴侣", "kwai"), Info("camera", Lilac, "OBS Studio", "obs")));
    }

    void General()
    {
        var startup = Switch("登录时启动", login, b =>
        {
            try
            {
                login = Options.Startup(b);
            }
            catch
            {
                MessageBox.Show("无法修改登录项，请检查权限与路径。", "直播优化助手");
            }

            Navigate(5, false);
        }, loginOkay);
        Append(Group(Setting("play", Blue, "登录时启动", "仅当前用户，普通权限。请将应用放在固定目录。", startup), Option("minimize", "moon", Lilac, "关闭到托盘", "右击托盘图标，选择“还原并退出”以结束程序。"), Option("economy", "clock", Mint, "托盘节能", "后台待命时每 10 秒检测一次，调度时仍为 4 秒。")));
        Section("关于");
        var reset = Btn("恢复默认", T("恢复默认", 14, Blue, true), Reset);
        reset.Padding = new Thickness(12, 8, 12, 8);
        reset.Background = B("#EEF6FF");
        Append(Group(Info("wave", Blue, "直播优化助手", "about"),
            Setting("shield", Green, "GX-NOClaude", "个人非商业用途免费，限制 Claude 相关使用。", LicenseButton()),
            Setting("back", "#8A94A6", "调度偏好", "保留登录启动设置。", reset)));
    }
}
