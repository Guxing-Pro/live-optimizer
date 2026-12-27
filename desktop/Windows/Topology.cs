using System;
using Microsoft.Win32;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

static class CoreMap
{
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GetSystemCpuSetInformation(IntPtr ptr, uint bytes, out uint used, IntPtr process, uint flags);
    public static readonly SortedDictionary<int, List<uint>> cores = new SortedDictionary<int, List<uint>>();
    public static Dictionary<uint, int> logical = new Dictionary<uint, int>();
    public static Dictionary<uint, int> quality = new Dictionary<uint, int>();
    public static bool Ready;
    public static int Count
    {
        get
        {
            return cores.Count;
        }
    }

    public static int Threads
    {
        get
        {
            return logical.Count;
        }
    }

    public static int[] Classes
    {
        get
        {
            return cores.Values.Select(g => quality[g[0]]).ToArray();
        }
    }

    public static string Description
    {
        get
        {
            if (!Ready)
                return Total + " 线程 · 兼容模式";
            var classes = Classes;
            return Count + " 核 / " + Threads + " 线程" + (classes.Distinct().Count() > 1 ? " · 混合架构" : "");
        }
    }

    [DllImport("kernel32.dll")]
    static extern uint GetActiveProcessorCount(ushort group);
    [DllImport("kernel32.dll")]
    static extern ushort GetActiveProcessorGroupCount();
    [DllImport("kernel32.dll")]
    static extern void GetNativeSystemInfo(IntPtr data);
    public static string Arch = "Windows", Model = "处理器";
    public static int Total = Environment.ProcessorCount;
    public static bool Multi = false;
    public static void Init()
    {
        try
        {
            IntPtr data = Marshal.AllocHGlobal(128);
            try
            {
                GetNativeSystemInfo(data);
                short arch = Marshal.ReadInt16(data);
                Arch = arch == 12 ? "ARM64" : arch == 9 ? "x64" : arch == 0 ? "x86" : "Windows";
            }
            finally
            {
                Marshal.FreeHGlobal(data);
            }

            Model = Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", "处理器")).Trim();
        }
        catch
        {
        }

        try
        {
            Multi = GetActiveProcessorGroupCount() > 1;
            Total = (int)GetActiveProcessorCount(0xffff);
            if (!Multi)
                Load();
        }
        catch
        {
            Ready = false;
        }
    }

    public static bool Adaptive
    {
        get
        {
            return Ready && Count >= 5;
        }
    }

    static void Load()
    {
        uint size;
        GetSystemCpuSetInformation(IntPtr.Zero, 0, out size, IntPtr.Zero, 0);
        if (size == 0 || size > 1048576)
            return;
        IntPtr mem = Marshal.AllocHGlobal((int)size);
        try
        {
            uint len;
            if (!GetSystemCpuSetInformation(mem, size, out len, IntPtr.Zero, 0))
                return;
            for (int off = 0; off + 20 <= len;)
            {
                IntPtr p = IntPtr.Add(mem, off);
                int bytes = Marshal.ReadInt32(p);
                if (bytes < 20 || off + bytes > len)
                    return;
                if (Marshal.ReadInt32(p, 4) == 0)
                {
                    if (Marshal.ReadInt16(p, 12) != 0 || (Marshal.ReadByte(p, 19) & 2) != 0)
                        return;
                    int core = Marshal.ReadByte(p, 15);
                    if (!cores.ContainsKey(core))
                        cores.Add(core, new List<uint>());
                    cores[core].Add((uint)Marshal.ReadInt32(p, 8));
                    logical[(uint)Marshal.ReadInt32(p, 8)] = Marshal.ReadByte(p, 14);
                    quality[(uint)Marshal.ReadInt32(p, 8)] = Marshal.ReadByte(p, 18);
                }

                off += bytes;
            }

            Ready = Threads == Total && Count >= 1 && Threads >= Count && Threads <= 64 && Threads == Environment.ProcessorCount && logical.Values.OrderBy(i => i).SequenceEqual(Enumerable.Range(0, Threads)) && cores.Values.Sum(g => g.Count) == Threads;
        }
        finally
        {
            Marshal.FreeHGlobal(mem);
        }
    }
}
