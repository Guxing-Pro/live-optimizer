using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Shapes;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Input;
using System.Windows.Automation;
using System.Collections.Generic;

partial class Studio : Window
{
    const string Blue = "#007AFF", Ink = "#191C23", Gray = "#697486", Line = "#E4E8EE", Green = "#21BC67", Lilac = "#8556EF", Orange = "#F39232", Mint = "#00A89A";
    static readonly Dictionary<string, Brush> palette = new Dictionary<string, Brush>();
    static Brush B(string s)
    {
        Brush cached;
        if (!palette.TryGetValue(s, out cached))
        {
            cached = (Brush)new BrushConverter().ConvertFrom(s);
            cached.Freeze();
            palette[s] = cached;
        }

        return cached;
    }

    static LinearGradientBrush Gradient(string a, string b)
    {
        return new LinearGradientBrush((Color)ColorConverter.ConvertFromString(a), (Color)ColorConverter.ConvertFromString(b), 38);
    }

    static Thickness M(double x, double y = 0, double w = 0, double h = 0)
    {
        return new Thickness(x, y, w, h);
    }

    static TextBlock T(string s, double size = 14, string color = Ink, bool strong = false)
    {
        return new TextBlock
        {
            Text = s,
            FontSize = size,
            TextWrapping = TextWrapping.Wrap,
            Foreground = B(color),
            FontWeight = strong ? FontWeights.SemiBold : FontWeights.Normal,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    static TextBlock Number(string s, int sz)
    {
        var x = T(s, sz, Ink, true);
        x.FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI");
        return x;
    }

    static Border Card(UIElement child, double pad = 18, string bg = "#FFFFFF", int radius = 16, bool stroke = true)
    {
        return new Border
        {
            Child = child,
            CornerRadius = new CornerRadius(radius),
            BorderThickness = new Thickness(stroke ? 1 : 0),
            BorderBrush = B(Line),
            Background = B(bg),
            Padding = new Thickness(pad)
        };
    }

    static Grid Row(params double[] widths)
    {
        var g = new Grid();
        foreach (double w in widths)
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = w == 0 ? GridLength.Auto : w < 0 ? new GridLength(-w, GridUnitType.Star) : new GridLength(w) });
        return g;
    }

    static Grid Col(params double[] heights)
    {
        var g = new Grid();
        foreach (double w in heights)
            g.RowDefinitions.Add(new RowDefinition { Height = w == 0 ? GridLength.Auto : w < 0 ? new GridLength(-w, GridUnitType.Star) : new GridLength(w) });
        return g;
    }

    static void Add(Grid g, UIElement x, int col = 0, int row = 0)
    {
        Grid.SetColumn(x, col);
        Grid.SetRow(x, row);
        g.Children.Add(x);
    }

    static StackPanel Stack(params UIElement[] items)
    {
        var s = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center
        };
        foreach (var e in items)
            s.Children.Add(e);
        return s;
    }

    static StackPanel H(params UIElement[] items)
    {
        var s = Stack(items);
        s.Orientation = Orientation.Horizontal;
        return s;
    }

    static Dictionary<string, string> paths = new Dictionary<string, string>
    {
        {
            "wave",
            "M2,12 L5,12 M6,7 L6,17 M10,3 L10,21 M14,7 L14,17 M18,5 L18,19 M21,10 L21,14"
        },
        {
            "home",
            "M5,3 H9 Q10,3 10,4 V9 Q10,10 9,10 H4 Q3,10 3,9 V5 Q3,3 5,3 Z M15,3 H19 Q21,3 21,5 V9 Q21,10 20,10 H15 Q14,10 14,9 V4 Q14,3 15,3 Z M4,14 H9 Q10,14 10,15 V20 Q10,21 9,21 H5 Q3,21 3,19 V15 Q3,14 4,14 Z M15,14 H20 Q21,14 21,15 V19 Q21,21 19,21 H15 Q14,21 14,20 V15 Q14,14 15,14 Z"
        },
        {
            "cpu",
            "M7,5 H17 Q19,5 19,7 V17 Q19,19 17,19 H7 Q5,19 5,17 V7 Q5,5 7,5 Z M9,9 H15 V15 H9 Z M9,2 V5 M15,2 V5 M9,19 V22 M15,19 V22 M2,9 H5 M2,15 H5 M19,9 H22 M19,15 H22"
        },
        {
            "tune",
            "M3,6 H7 M11,6 H21 M3,12 H13 M17,12 H21 M3,18 H7 M11,18 H21 M7,6 A2,2 0 1 0 11,6 A2,2 0 1 0 7,6 M13,12 A2,2 0 1 0 17,12 A2,2 0 1 0 13,12 M7,18 A2,2 0 1 0 11,18 A2,2 0 1 0 7,18"
        },
        {
            "camera",
            "M4,5 H13 Q15,5 15,7 V17 Q15,19 13,19 H4 Q2,19 2,17 V7 Q2,5 4,5 Z M15,10 L22,6 V18 L15,14"
        },
        {
            "chart",
            "M2,12 H7 L10,4 L14,20 L17,12 H22"
        },
        {
            "gear",
            "M10,2 H14 L14.6,4.4 L16.7,5.3 L19,4.1 L21.3,7.4 L19.7,9.3 L20,11 L22,12 V15 L19.3,15.7 L18.3,17.4 L19,19.4 L16,21.3 L14.4,19.8 L12,20.2 L11,22 H8.4 L7.7,19.5 L5.6,18.5 L3.8,19.1 L2.1,15.9 L4.2,14.1 L4,11.5 L2,10.2 L3,6.9 L5.4,6.9 L7.5,5 L7.4,3.2 Z M8.5,12 A3.5,3.5 0 1 0 15.5,12 A3.5,3.5 0 1 0 8.5,12"
        },
        {
            "memory",
            "M2,6 H22 V18 H2 Z M6,10 V13 M10,10 V13 M14,10 V13 M18,10 V13 M6,18 V21 M10,18 V21 M14,18 V21 M18,18 V21"
        },
        {
            "photo",
            "M5,3 H19 Q21,3 21,5 V19 Q21,21 19,21 H5 Q3,21 3,19 V5 Q3,3 5,3 Z M3,17 L9,11 L15,17 M13,15 L17,11 L21,15 M14,8 A1.5,1.5 0 1 0 17,8 A1.5,1.5 0 1 0 14,8"
        },
        {
            "bolt",
            "M14,2 L4,14 H11 L10,22 L20,9 H13 Z"
        },
        {
            "browser",
            "M4,4 H20 Q22,4 22,6 V18 Q22,20 20,20 H4 Q2,20 2,18 V6 Q2,4 4,4 Z M2,9 H22 M6,6.5 H6.2 M9,6.5 H9.2"
        },
        {
            "layers",
            "M2,7 L12,2 L22,7 L12,12 Z M2,12 L12,17 L22,12 M2,17 L12,22 L22,17"
        },
        {
            "shield",
            "M12,2 L21,5 V11 Q20,18 12,22 Q4,18 3,11 V5 Z M8,12 L11,15 L16,9"
        },
        {
            "play",
            "M6,4 L20,12 L6,20 Z"
        },
        {
            "min",
            "M5,12 H19"
        },
        {
            "max",
            "M5,5 H19 V19 H5 Z"
        },
        {
            "close",
            "M5,5 L19,19 M5,19 L19,5"
        },
        {
            "back",
            "M9,4 L4,9 L9,14 M4,9 H14 A5,5 0 1 1 14,19 H9"
        },
        {
            "moon",
            "M20,15 A9,9 0 0 1 9,3 A9.5,9.5 0 1 0 20,15 Z"
        },
        {
            "clock",
            "M3,12 A9,9 0 1 1 21,12 A9,9 0 1 1 3,12 M12,6 V12 L16,15"
        }
    };
    static Viewbox IconOf(string name, string color, int size)
    {
        var path = new Path
        {
            Data = Geometry.Parse(paths[name]),
            Stroke = B(color),
            StrokeThickness = size < 17 ? 1.9 : 1.8,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        };
        var canvas = new Canvas
        {
            Width = 24,
            Height = 24
        };
        canvas.Children.Add(path);
        return new Viewbox
        {
            Child = canvas,
            Width = size,
            Height = size,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    static Border Tile(string name, string color, int size = 32)
    {
        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size * .27),
            Child = IconOf(name, "White", (int)(size * .64)),
            Background = B(color),
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    static readonly Lazy<ControlTemplate> buttonTemplate = new Lazy<ControlTemplate>(() => (ControlTemplate)XamlReader.Parse(@"<ControlTemplate TargetType='Button' xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'><Border x:Name='base' CornerRadius='10' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'><Grid><Border x:Name='over' CornerRadius='8'/><ContentPresenter VerticalAlignment='Center' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}'/></Grid></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='over' Property='Background' Value='#0B3476BE'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='base' Property='Opacity' Value='0.65'/></Trigger></ControlTemplate.Triggers></ControlTemplate>"));
    static readonly Lazy<ControlTemplate> toggleTemplate = new Lazy<ControlTemplate>(() => (ControlTemplate)XamlReader.Parse(@"<ControlTemplate TargetType='CheckBox' xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'><Grid Width='46' Height='27'><Border x:Name='track' CornerRadius='14' Background='#DADCE2'/><Ellipse x:Name='thumb' Margin='2' Width='23' Height='23' Fill='White' HorizontalAlignment='Left'><Ellipse.Effect><DropShadowEffect BlurRadius='3' ShadowDepth='1' Opacity='0.18' Direction='270'/></Ellipse.Effect></Ellipse></Grid><ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='track' Property='Background' Value='#30C76B'/><Setter TargetName='thumb' Property='HorizontalAlignment' Value='Right'/></Trigger><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='track' Property='Opacity' Value='0.84'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='track' Property='Opacity' Value='0.45'/></Trigger></ControlTemplate.Triggers></ControlTemplate>"));
    static Button Btn(string title, UIElement inner, Action action)
    {
        var b = new Button
        {
            Template = buttonTemplate.Value,
            Cursor = Cursors.Hand,
            Content = inner,
            Background = Brushes.Transparent,
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        AutomationProperties.SetName(b, title);
        b.Click += delegate
        {
            action();
        };
        return b;
    }

    static CheckBox Switch(string title, bool val, Action<bool> change, bool enabled = true)
    {
        var b = new CheckBox
        {
            Template = toggleTemplate.Value,
            IsChecked = val,
            IsEnabled = enabled,
            Cursor = enabled ? Cursors.Hand : Cursors.Arrow,
            VerticalAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(b, title);
        b.Click += delegate
        {
            change(b.IsChecked == true);
        };
        return b;
    }

    static Border Rule(int left = 0)
    {
        return new Border
        {
            Height = 1,
            Background = B("#ECEEF2"),
            Margin = M(left)
        };
    }

    static Border Group(params UIElement[] items)
    {
        var box = new StackPanel();
        foreach (var item in items)
        {
            if (box.Children.Count > 0)
                box.Children.Add(Rule(66));
            box.Children.Add(item);
        }

        return Card(box, 0);
    }

    static void Help(FrameworkElement element, string text)
    {
        if (String.IsNullOrWhiteSpace(text))
            return;
        element.ToolTip = text;
        AutomationProperties.SetHelpText(element, text);
        ToolTipService.SetShowOnDisabled(element, true);
    }

    static Grid Setting(string icon, string col, string title, string hint, UIElement control)
    {
        var row = Row(46, -1, 0);
        row.Margin = M(18, 12, 18, 12);
        row.MinHeight = 34;
        var tile = Tile(icon, col);
        tile.HorizontalAlignment = HorizontalAlignment.Left;
        Add(row, tile);
        var left = T(title, 15, Ink, true);
        left.Margin = M(0, 0, 12);
        Add(row, left, 1);
        Add(row, control, 2);
        row.Background = Brushes.Transparent;
        Help(row, hint);
        Help((FrameworkElement)control, hint);
        return row;
    }
}
