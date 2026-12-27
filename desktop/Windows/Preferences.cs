using System;
using Microsoft.Win32;
using System.Security.Principal;
using System.Windows.Forms;

static class Options
{
    // Stable preference key shared by installed builds.
    const string Settings = @"Software\Live60Public", Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "直播优化助手";
    public static bool Admin()
    {
        using (var id = WindowsIdentity.GetCurrent())
            return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
    }

    public static int Mode()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(Settings))
                return Math.Max(0, Math.Min(2, Convert.ToInt32(k == null ? 0 : k.GetValue("profile", 0))));
        }
        catch
        {
            return 0;
        }
    }

    public static void SaveMode(int val)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(Settings))
            k.SetValue("profile", val, RegistryValueKind.DWord);
    }

    public static bool Get(string key, bool def)
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(Settings))
                return k == null ? def : Convert.ToInt32(k.GetValue(key, def ? 1 : 0)) == 1;
        }
        catch
        {
            return def;
        }
    }

    public static bool Save(string key, bool value)
    {
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(Settings))
                k.SetValue(key, value ? 1 : 0, RegistryValueKind.DWord);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool Startup(bool? enable)
    {
        string command = "\"" + Application.ExecutablePath + "\" --auto";
        using (var k = Registry.CurrentUser.OpenSubKey(Run, enable.HasValue))
        {
            if (k == null && !enable.HasValue)
                return false;
            using (var created = k == null ? Registry.CurrentUser.CreateSubKey(Run) : null)
            {
                var reg = k ?? created;
                if (enable == true)
                {
                    if (command.Length >= 260 || new Uri(Application.ExecutablePath).IsUnc)
                        throw new InvalidOperationException();
                    reg.SetValue(Name, command, RegistryValueKind.String);
                }
                else if (enable == false && String.Equals(command, reg.GetValue(Name) as string, StringComparison.OrdinalIgnoreCase))
                    reg.DeleteValue(Name, false);
                return String.Equals(command, reg.GetValue(Name) as string, StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
