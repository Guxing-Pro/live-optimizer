using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class Studio
{
    internal static string LicenseText()
    {
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("GXLicense"))
        {
            if (stream == null) throw new InvalidDataException("GXLicense");
            using (var reader = new StreamReader(stream, Encoding.UTF8))
                return reader.ReadToEnd();
        }
    }

    Button LicenseButton()
    {
        var button = Btn("查看许可协议", T("查看协议", 14, Blue, true), ShowLicense);
        button.Padding = new Thickness(12, 8, 12, 8);
        button.Background = B("#EEF6FF");
        return button;
    }

    void ShowLicense()
    {
        var text = new TextBox {
            Text = LicenseText(), IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Padding = new Thickness(22, 16, 22, 18), FontFamily = FontFamily, FontSize = 14,
            Foreground = B(Ink), BorderThickness = new Thickness(0), Background = Brushes.White
        };
        var dialog = new Window {
            Title = "许可协议 · GX-NOClaude", Owner = this, Content = text,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = Math.Min(620, SystemParameters.WorkArea.Width),
            Height = Math.Min(580, SystemParameters.WorkArea.Height),
            ShowInTaskbar = false
        };
        dialog.ShowDialog();
    }
}
