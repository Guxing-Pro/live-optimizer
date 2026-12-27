using System;
using System.Runtime.InteropServices;

class HostMeter
{
    [StructLayout(LayoutKind.Sequential)]
    struct MemoryInfo
    {
        public uint Size, Load;
        public ulong Total, Free, PageTotal, PageFree, VirtualTotal, VirtualFree, Extra;
    }

    [DllImport("kernel32.dll")]
    static extern bool GlobalMemoryStatusEx(ref MemoryInfo m);
    [DllImport("kernel32.dll")]
    static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    long priorIdle, priorTotal;
    public void Read(Sample v)
    {
        var m = new MemoryInfo
        {
            Size = (uint)Marshal.SizeOf(typeof(MemoryInfo))
        };
        if (GlobalMemoryStatusEx(ref m) && m.Total > 0)
        {
            v.Total = m.Total / 1073741824.0;
            v.Used = (m.Total - m.Free) / 1073741824.0;
            v.Memory = v.Used * 100 / v.Total;
        }

        long idle, k, u;
        if (GetSystemTimes(out idle, out k, out u))
        {
            long total = k + u, delta = total - priorTotal;
            if (priorTotal > 0 && delta > 0)
                v.Processor = Math.Min(100, Math.Max(0, 100.0 * (1 - (double)(idle - priorIdle) / delta)));
            if (priorTotal == 0 || delta > 100000)
            {
                priorTotal = total;
                priorIdle = idle;
            }
        }
    }
}
