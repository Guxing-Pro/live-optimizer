using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Management;

// Read the process type only once per instance. Never persist the command line.
static class Roles
{
    static Dictionary<int, Tuple<long, string>> cache = new Dictionary<int, Tuple<long, string>>();
    public static string Classify(string cmd)
    {
        return Native.Labels[Native.live_role(cmd, cmd == null ? 0 : cmd.Length)];
    }

    public static string Get(Process p)
    {
        long stamp = p.StartTime.Ticks;
        Tuple<long, string> entry;
        if (cache.TryGetValue(p.Id, out entry) && entry.Item1 == stamp)
            return entry.Item2;
        using (var search = new ManagementObjectSearcher("SELECT ProcessId,CommandLine FROM Win32_Process WHERE Name='kwailive.exe' AND SessionId=" + p.SessionId))
        using (var results = search.Get())
        {
            var fresh = new Dictionary<int, Tuple<long, string>>();
            foreach (ManagementObject m in results)
                using (m)
                {
                    int id = Convert.ToInt32(m["ProcessId"]);
                    try
                    {
                        using (var proc = Process.GetProcessById(id))
                        {
                            string role = Classify(m["CommandLine"] as string);
                            if (role != "未知")
                                fresh[id] = Tuple.Create(proc.StartTime.Ticks, role);
                        }
                    }
                    catch
                    {
                    }
                }

            cache = fresh;
        }

        return cache.TryGetValue(p.Id, out entry) && entry.Item1 == stamp ? entry.Item2 : "未知";
    }
}
