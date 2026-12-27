using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Controls.Primitives;
using System.Linq;

partial class Studio
{
    static Style ThumbStyle()
    {
        return (Style)XamlReader.Parse(@"<Style TargetType='ScrollBar' xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
 <Setter Property='Width' Value='10'/>
 <Setter Property='Template'><Setter.Value>
 <ControlTemplate TargetType='ScrollBar'>
   <Grid Margin='0,4,2,6' Background='Transparent'>
    <Track x:Name='PART_Track' Orientation='Vertical' IsDirectionReversed='True' Focusable='False'>
     <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/></Track.DecreaseRepeatButton>
     <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'>
      <Border x:Name='bar' Background='#C9CFD9' Margin='1,0' CornerRadius='4'/>
      <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bar' Property='Background' Value='#9BA7B9'/></Trigger></ControlTemplate.Triggers>
     </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
     <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/></Track.IncreaseRepeatButton>
    </Track>
   </Grid>
 </ControlTemplate>
 </Setter.Value></Setter>
</Style>");
    }

    UniformGrid bars;
    int barN;
    void CoreChart()
    {
        var g = Stack(T("核心负载", 15, Ink, true));
        var note = Bind("coreload", 13);
        note.Margin = M(0, 6);
        g.Children.Add(note);
        bars = new UniformGrid
        {
            Columns = 4,
            Margin = M(-6, 4, -6, 0)
        };
        g.Children.Add(bars);
        barN = 0;
        Append(Card(g), 12);
        UpdateChart();
    }

    void UpdateChart()
    {
        if (current != 2 || bars == null)
            return;
        var vals = data.Loads;
        int count = vals == null ? 0 : vals.Length;
        bars.Columns = ActualWidth > 1060 ? 5 : ActualWidth > 820 ? 4 : 3;
        if (count != barN)
        {
            bars.Children.Clear();
            barN = count;
            for (int i = 0; i < count; i++)
            {
                var r = Row(-1, 0);
                Add(r, T("核心 " + (i + 1), 12, Gray));
                Add(r, Bind("L" + i, 12, Ink, true), 1);
                var bar = Card(null, 0, Blue, 3, false);
                bar.RenderTransformOrigin = new Point(0, .5);
                meters["L" + i] = bar;
                var track = Card(bar, 0, "#E8EEF6", 3, false);
                track.Height = 6;
                track.Margin = M(0, 6);
                var x = Stack(r, track);
                x.Margin = new Thickness(7, 8, 7, 5);
                bars.Children.Add(x);
            }
        }

        for (int i = 0; i < count; i++)
        {
            var k = "L" + i;
            Put(k, Pct(vals[i]));
            Level(k, vals[i] / 100);
            meters[k].Background = B(vals[i] > 85 ? Orange : Blue);
        }

        Put("coreload", count == 0 ? (!running ? "已暂停" : !CoreMap.Ready || data.NoCounters ? "计数器不可用" : "采样中") : "平均 " + Pct(vals.Average()) + "    峰值 " + Pct(vals.Max()));
    }
}
