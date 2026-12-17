using System.Windows;
using System.Windows.Media;
using SpeedGate.Core;

namespace SpeedGate.App.Views;

public sealed class TrafficGraph : FrameworkElement
{
    public static readonly DependencyProperty SamplesProperty = DependencyProperty.Register(
        nameof(Samples), typeof(RatePoint[]), typeof(TrafficGraph),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public RatePoint[]? Samples
    {
        get => (RatePoint[]?)GetValue(SamplesProperty);
        set => SetValue(SamplesProperty, value);
    }

    public bool Upload { get; set; }

    protected override void OnRender(DrawingContext context)
    {
        double width = Math.Max(0, ActualWidth - 8);
        double height = Math.Max(0, ActualHeight - 8);
        var grid = new Pen(new SolidColorBrush(Color.FromRgb(42, 54, 71)), 1) { DashStyle = DashStyles.Dash };
        for (int i = 0; i < 4; i++)
        {
            double y = 4 + height * i / 3;
            context.DrawLine(grid, new Point(4, y), new Point(width + 4, y));
        }
        if (Samples is not { Length: > 0 } points)
        {
            return;
        }
        double Value(RatePoint p) => (double)(Upload ? p.Up : p.Down);
        double scale = Math.Max(.01, points.Max(Value) * 1.08);
        Point Plot(RatePoint p) => new(4 + width * (1 - (points[^1].Time - p.Time).TotalSeconds / 60),
            4 + height * (1 - Value(p) / scale));
        var stroke = (SolidColorBrush)FindResource(Upload ? "Purple" : "Mint");
        var color = stroke.Color;
        var fill = new LinearGradientBrush(Color.FromArgb(70, color.R, color.G, color.B),
            Color.FromArgb(2, color.R, color.G, color.B), 90);
        var graph = new StreamGeometry();
        using (var path = graph.Open())
        {
            path.BeginFigure(new Point(Plot(points[0]).X, height + 4), true, true);
            path.LineTo(Plot(points[0]), false, false);
            for (int i = 1; i < points.Length; i++)
            {
                var a = Plot(points[i - 1]);
                var b = Plot(points[i]);
                double x = (a.X + b.X) / 2;
                path.BezierTo(new Point(x, a.Y), new Point(x, b.Y), b, true, true);
            }
            path.LineTo(new Point(width + 4, height + 4), false, false);
        }
        graph.Freeze();
        context.DrawGeometry(fill, new Pen(stroke, 2), graph);
        context.DrawEllipse(stroke, null, Plot(points[^1]), 3.5, 3.5);
    }
}
