using System;
using System.Collections.Generic;

sealed class Settings
{
    public int Flags(bool kwai, bool hasObs, bool relief)
    {
        int flags = 0;
        if (kwai)
            flags |= 1;
        if (hasObs)
            flags |= 2;
        if (Solo)
            flags |= 4;
        if (Gpu)
            flags |= 8;
        if (Node)
            flags |= 16;
        if (relief)
            flags |= 32;
        if (Obs)
            flags |= 64;
        return flags;
    }

    public readonly bool Running, Web, Dynamic, Split, Boost, Node, Gpu, Obs, Solo, Wall, Hybrid, Logs, Economy, Visible, Inspect;
    public readonly int Mode;
    public Settings(Dictionary<string, bool> values, int mode, bool run, bool shown, bool cores = false, bool metrics = true)
    {
        Running = run;
        Visible = shown;
        Inspect = shown && cores;
        Mode = mode;
        Dynamic = values["dynamic"];
        Web = Dynamic && values["web"];
        Split = values["split"] && CoreMap.Adaptive;
        Boost = values["boost"];
        Node = values["node"];
        Gpu = values["gpu"];
        Obs = values["obs"];
        Solo = values["obsSolo"];
        Wall = Dynamic && values["wall"];
        Hybrid = values["hybrid"];
        Logs = shown && metrics && values["logs"];
        Economy = values["economy"];
    }
}

sealed class Sample
{
    public double Processor = -1, Memory = -1, Used, Total, Kwai, OBS, Web;
    public int Active, Errors;
    public bool On, HasKwai, HasOBS, Hot, HasWall, HasWeb, WebLow, NoCounters;
    public string Wallpaper = "待命", Policy = "由系统选核", Fps = "—", Resolution = "暂无数据", Lag = "—", Skipped = "—", Time = "—", Details = "等待直播程序", Roles = "暂无进程";
    public double[] Loads;
}
