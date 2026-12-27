using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;
using System.Globalization;

static class Report
{
    static Regex qos = new Regex(@"(?m)^(\d\d:\d\d:\d\d).*?\[local-summary\].*?fps=(\d+) resolution=(\d+x\d+) encoded=\d+ lagged=(\d+) skipped=(\d+)");
    public static string Read(DateTime start, Sample result)
    {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"KwaiLive\logs");
        if (!Directory.Exists(dir))
            return "无日志";
        var file = new DirectoryInfo(dir).GetFiles("20*.txt").Where(f => Regex.IsMatch(f.Name, @"^20\d\d-\d\d-\d\d \d\d-\d\d-\d\d\.txt$") && f.CreationTime >= start.AddSeconds(-12)).OrderByDescending(f => f.LastWriteTime).FirstOrDefault();
        if (file == null)
            return "等待日志";
        string buf;
        using (var f = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            f.Position = Math.Max(0, f.Length - 196608);
            using (var reader = new StreamReader(f, Encoding.UTF8))
                buf = reader.ReadToEnd();
        }

        var rows = qos.Matches(buf);
        if (rows.Count == 0)
            return "等待推流";
        var g = rows[rows.Count - 1].Groups;
        TimeSpan t = TimeSpan.ParseExact(g[1].Value, @"hh\:mm\:ss", CultureInfo.InvariantCulture);
        double age = (DateTime.Now.TimeOfDay - t).TotalSeconds;
        if (age < -43200)
            age += 86400;
        if (age > 35 || age < -2 || file.LastWriteTime < DateTime.Now.AddDays(-1))
            return "等待采样";
        result.Fps = g[2].Value;
        result.Resolution = g[3].Value;
        result.Lag = g[4].Value;
        result.Skipped = g[5].Value;
        result.Time = g[1].Value;
        return String.Format("渲染滞后 {0}   ·   编码跳帧 {1}", result.Lag, result.Skipped);
    }
}
