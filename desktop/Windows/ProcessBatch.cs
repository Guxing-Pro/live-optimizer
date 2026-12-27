using System;
using System.Collections.Generic;
using System.Diagnostics;

// Enumerate once. The batch owns temporary process wrappers, never the long-lived leases.
sealed class ProcessBatch : IDisposable
{
    static readonly HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "kwailive",
        "obs64",
        "obs32",
        "kwaiwebview",
        "QtWebEngineProcess",
        "wallpaper64",
        "wallpaper32"
    };
    public readonly List<Tuple<Process, string>> Items = new List<Tuple<Process, string>>();
    public int Errors;
    public void Read(Settings cfg)
    {
        int session;
        using (var me = Process.GetCurrentProcess())
            session = me.SessionId;
        foreach (var p in Process.GetProcesses())
        {
            bool keep = false, optional = false, candidate = false;
            try
            {
                string name = p.ProcessName;
                if (!names.Contains(name))
                    continue;
                optional = name.StartsWith("wallpaper", StringComparison.OrdinalIgnoreCase);
                if (optional && !cfg.Visible && !cfg.Wall)
                    continue;
                if (p.SessionId != session)
                    continue;
                candidate = true;
                string role = Role(p);
                if (role == "未知")
                    Errors++;
                if (role == null)
                    continue;
                Items.Add(Tuple.Create(p, role));
                keep = true;
            }
            catch
            {
                if (candidate && !optional)
                    Errors++;
            }
            finally
            {
                if (!keep)
                    p.Dispose();
            }
        }
    }

    public void Dispose()
    {
        foreach (var item in Items)
            item.Item1.Dispose();
        Items.Clear();
    }

    static string Role(Process p)
    {
        string path = p.MainModule.FileName, n = p.ProcessName.ToLowerInvariant();
        if (n == "wallpaper64" || n == "wallpaper32")
        {
            var info = FileVersionInfo.GetVersionInfo(path);
            return String.Equals(info.ProductName, "Wallpaper Engine", StringComparison.OrdinalIgnoreCase) ? "壁纸" : null;
        }

        if (n == "kwailive" || n == "obs64" || n == "obs32")
        {
            var info = FileVersionInfo.GetVersionInfo(path);
            if (n == "kwailive")
            {
                if ((info.ProductName ?? "").Contains("快手直播伴侣") || path.IndexOf(@"\KwaiLive\bin\", StringComparison.OrdinalIgnoreCase) >= 0)
                    return Roles.Get(p);
            }
            else if ((info.ProductName ?? "").StartsWith("OBS", StringComparison.OrdinalIgnoreCase) || path.IndexOf(@"\obs-studio\bin\", StringComparison.OrdinalIgnoreCase) >= 0)
                return "OBS";
        }

        if ((n == "kwaiwebview" || n == "qtwebengineprocess") && path.IndexOf(@"\KwaiLive\bin\", StringComparison.OrdinalIgnoreCase) >= 0)
            return "网页";
        return null;
    }
}
