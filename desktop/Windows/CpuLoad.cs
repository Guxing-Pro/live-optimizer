using System;
using System.Runtime.InteropServices;
using System.Linq;

// Processor counter IDs are the logical processor indices, not CPU Set IDs.
sealed class CpuLoad : IDisposable
{
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    static extern uint PdhOpenQueryW(string s, IntPtr data, out IntPtr query);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    static extern uint PdhAddEnglishCounterW(IntPtr q, string path, IntPtr data, out IntPtr c);
    [DllImport("pdh.dll")]
    static extern uint PdhCollectQueryData(IntPtr q);
    [StructLayout(LayoutKind.Explicit)]
    struct Value
    {
        [FieldOffset(0)]
        public uint status;
        [FieldOffset(8)]
        public double percent;
    }

    [DllImport("pdh.dll")]
    static extern uint PdhGetFormattedCounterValue(IntPtr c, uint fmt, IntPtr type, out Value v);
    [DllImport("pdh.dll")]
    static extern uint PdhCloseQuery(IntPtr q);
    IntPtr q;
    IntPtr[] counters = new IntPtr[CoreMap.Threads];
    public void Dispose()
    {
        if (q != IntPtr.Zero)
        {
            PdhCloseQuery(q);
            q = IntPtr.Zero;
        }
    }

    public double[] Read()
    {
        if (!CoreMap.Ready)
            return null;
        if (q == IntPtr.Zero)
        {
            if (PdhOpenQueryW(null, IntPtr.Zero, out q) != 0)
                return null;
            for (int i = 0; i < CoreMap.Threads; i++)
                if (PdhAddEnglishCounterW(q, @"\Processor(" + i + @")\% Processor Time", IntPtr.Zero, out counters[i]) != 0)
                {
                    Dispose();
                    return null;
                }

            if (PdhCollectQueryData(q) != 0)
                Dispose();
            return null;
        }

        if (PdhCollectQueryData(q) != 0)
        {
            Dispose();
            return null;
        }

        double[] raw = new double[CoreMap.Threads];
        for (int i = 0; i < CoreMap.Threads; i++)
        {
            Value v;
            if (PdhGetFormattedCounterValue(counters[i], 0x200, IntPtr.Zero, out v) != 0 || v.status > 1 || Double.IsNaN(v.percent))
            {
                Dispose();
                return null;
            }

            raw[i] = Math.Min(100, Math.Max(0, v.percent));
        }

        return CoreMap.cores.Values.Select(group =>
        {
            var pair = group.Select(id => raw[CoreMap.logical[id]]).ToArray();
            return 0.65 * pair.Average() + 0.35 * pair.Max();
        }).ToArray();
    }
}
