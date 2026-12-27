using System;
using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using System.IO;
using System.Security.Cryptography.X509Certificates;

static class WallpaperIdentity
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct FileInfoNative
    {
        public uint size;
        public IntPtr path, handle, subject;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct TrustData
    {
        public uint size;
        public IntPtr policy, client;
        public uint ui, revocation, type;
        public IntPtr file;
        public uint action;
        public IntPtr state, url;
        public uint flags, context;
        public IntPtr settings;
    }

    [DllImport("wintrust.dll", ExactSpelling = true, PreserveSig = true)]
    static extern int WinVerifyTrust(IntPtr parent, ref Guid id, ref TrustData data);
    public static bool Check(string file)
    {
        string name = Path.GetFileName(file).ToLowerInvariant();
        if ((name != "wallpaper32.exe" && name != "wallpaper64.exe") || new Uri(file).IsUnc || !File.Exists(file))
            return false;
        var guid = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
        var fi = new FileInfoNative
        {
            size = (uint)Marshal.SizeOf(typeof(FileInfoNative)),
            path = Marshal.StringToCoTaskMemUni(file)
        };
        var data = new TrustData
        {
            size = (uint)Marshal.SizeOf(typeof(TrustData)),
            ui = 2,
            type = 1,
            action = 1,
            flags = 0x1000
        };
        try
        {
            data.file = Marshal.AllocCoTaskMem((int)fi.size);
            Marshal.StructureToPtr(fi, data.file, false);
            if (WinVerifyTrust(new IntPtr(-1), ref guid, ref data) != 0)
                return false;
            using (var cert = new X509Certificate2(X509Certificate.CreateFromSignedFile(file)))
                return String.Equals(cert.GetNameInfo(X509NameType.SimpleName, false), "Skutta Software GmbH", StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            if (data.state != IntPtr.Zero)
            {
                data.action = 2;
                WinVerifyTrust(new IntPtr(-1), ref guid, ref data);
            }

            Marshal.FreeCoTaskMem(data.file);
            Marshal.FreeCoTaskMem(fi.path);
        }
    }
}

sealed class Wallpaper
{
    int heldPid;
    long heldStart;
    int lastPid;
    DateTime retry;
    int checks;
    public string Status = "待命";
    public bool Held
    {
        get
        {
            return heldPid != 0;
        }
    }

    public static int VideoLoad(int pid)
    {
        int level = 0;
        using (var query = new ManagementObjectSearcher("SELECT Name,UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine WHERE Name LIKE 'pid_" + pid + "_%'"))
        using (var rows = query.Get())
        {
            foreach (ManagementObject m in rows)
                using (m)
                {
                    string name = (string)m["Name"];
                    if (!name.StartsWith("pid_" + pid + "_"))
                        continue;
                    int pct = Convert.ToInt32(m["UtilizationPercentage"]);
                    if (name.EndsWith("_VideoDecode") || name.EndsWith("_3D") && pct > 1)
                        level = Math.Max(pct, level);
                }
        }

        return level;
    }

    // Dispatch through the interactive desktop, not through the elevated helper.
    static void Desktop(string fileName, bool pause)
    {
        dynamic shell = null, wins = null, desktop = null, doc = null, app = null;
        try
        {
            shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            wins = shell.Windows();
            object loc = 0, root = null;
            int hwnd = 0;
            desktop = wins.FindWindowSW(ref loc, ref root, 8, out hwnd, 1);
            doc = desktop.Document;
            app = doc.Application;
            if (app == null || hwnd == 0)
                throw new InvalidOperationException("desktop");
            app.ShellExecute(fileName, pause ? "-control pause" : "-control play", Path.GetDirectoryName(fileName), "open", 0);
        }
        finally
        {
            foreach (object x in new object[]
            {
                app,
                doc,
                desktop,
                wins,
                shell
            }

            )
                if (x != null && Marshal.IsComObject(x))
                    Marshal.ReleaseComObject(x);
        }
    }

    static void Command(Process p, bool pause)
    {
        string path = p.MainModule.FileName;
        using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            if (!WallpaperIdentity.Check(path) || p.HasExited)
                throw new InvalidOperationException("Wallpaper unavailable");
            Desktop(path, pause);
        }
    }

    public bool Restore()
    {
        retry = DateTime.MinValue;
        checks = 0;
        if (!Held)
        {
            Status = "壁纸待命";
            return true;
        }

        try
        {
            using (var p = Process.GetProcessById(heldPid))
            {
                if (p.StartTime.Ticks == heldStart && !p.HasExited)
                    Command(p, false);
            }
        }
        catch (ArgumentException)
        {
        }
        catch
        {
            Status = "恢复壁纸失败，等待重试";
            return false;
        }

        heldPid = 0;
        Status = "已发送恢复播放";
        return true;
    }

    public void Sync(Process p, bool needed)
    {
        if (!needed)
        {
            Restore();
            return;
        }

        if (p == null)
        {
            if (Held && !Restore())
                return;
            Status = "未运行";
            return;
        }

        try
        {
            int id = p.Id;
            long start = p.StartTime.Ticks;
            if (Held)
            {
                if (id == heldPid && start == heldStart)
                    return;
                if (!Restore())
                    return;
            }

            if (lastPid == id && retry > DateTime.UtcNow)
                return;
            lastPid = id;
            retry = DateTime.UtcNow.AddSeconds(20);
            if (VideoLoad(id) <= 0)
            {
                if (++checks < 3)
                    retry = DateTime.UtcNow.AddSeconds(3);
                Status = "无播放活动";
                return;
            }

            Command(p, true);
            heldStart = start;
            heldPid = id;
            Status = "已发送暂停壁纸";
        }
        catch
        {
            Status = "壁纸控制不可用，稍后重试";
        }
    }
}
