using System;
using System.Reflection;
using System.Runtime.InteropServices;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
[assembly: AssemblyTitle("直播优化助手")]
[assembly: AssemblyProduct("直播优化助手")]
[assembly: AssemblyDescription("快手直播伴侣与 OBS 智能资源调度")]
[assembly: AssemblyVersion("2.1.0.0")]
static class Native
{
    // Only the statically linked exports of this executable. Renaming it is safe.
    internal const uint Abi = 0x2062;
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr GetModuleHandle(string name);
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = true)]
    static extern IntPtr GetProcAddress(IntPtr module, string name);
    static readonly IntPtr Self = GetModuleHandle(null);

    static T Export<T>(string name) where T : class
    {
        IntPtr address = GetProcAddress(Self, name);
        if (address == IntPtr.Zero)
            throw new EntryPointNotFoundException(name);
        return (T)(object)Marshal.GetDelegateForFunctionPointer(address, typeof(T));
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    internal delegate uint PressureFn(uint state, double system, double web);
    internal static readonly PressureFn live_pressure = Export<PressureFn>("live_pressure");

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    internal delegate uint AbiFn();
    internal static readonly AbiFn live_abi = Export<AbiFn>("live_abi");

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    internal delegate int RoleFn(string s, int len);
    internal static readonly RoleFn live_role = Export<RoleFn>("live_role");

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    internal delegate int SelectFn(int role, int flags);
    internal static readonly SelectFn live_select = Export<SelectFn>("live_select");

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    internal delegate IntPtr PlanFn();
    internal static readonly PlanFn live_plan = Export<PlanFn>("live_plan");

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    internal delegate void DropFn(IntPtr p);
    internal static readonly DropFn live_drop = Export<DropFn>("live_drop");

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    internal delegate int TickFn(IntPtr p, double[] input, int[] tiers, int count, double now, int mode, int hybrid, [Out] ulong[] masks, [Out] double[] filtered);
    internal static readonly TickFn live_tick = Export<TickFn>("live_tick");

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    internal delegate IntPtr OpenFn(IntPtr h, int web, int cores);
    internal static readonly OpenFn live_open = Export<OpenFn>("live_open");

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    internal delegate int ApplyFn(IntPtr l, IntPtr h, uint[] ids, int len, int boost);
    internal static readonly ApplyFn live_apply = Export<ApplyFn>("live_apply");

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    internal delegate int RestoreFn(IntPtr l, IntPtr h);
    internal static readonly RestoreFn live_restore = Export<RestoreFn>("live_restore");

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    internal delegate void CloseFn(IntPtr l);
    internal static readonly CloseFn live_close = Export<CloseFn>("live_close");

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int IdleFn(int solo);
    internal static readonly IdleFn live_idle = Export<IdleFn>("live_idle");

    public static string[] Labels =
    {
        "未知",
        "主程序",
        "GPU",
        "Node",
        "网页",
        "OBS",
        "音频",
        "网络",
        "报告",
        "辅助"
    };
    public static int Index(string role)
    {
        return Array.IndexOf(Labels, role);
    }
}
