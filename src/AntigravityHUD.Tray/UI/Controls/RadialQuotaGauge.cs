using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace AntigravityHUD.Tray.UI.Controls;

public sealed class RadialQuotaGauge : Grid
{
    private readonly Path _trackPath;
    private readonly Path _arcPath;
    private readonly TextBlock _percentText;
    private readonly TextBlock _subText;

    public RadialQuotaGauge(
        double size,
        double thickness,
        double fraction,
        string percentLabel,
        string subLabel,
        Brush accentBrush,
        Brush trackBrush,
        Brush primaryFgBrush,
        Brush mutedFgBrush)
    {
        Width = size;
        Height = size;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;

        double radius = (size - thickness) / 2.0;
        double center = size / 2.0;

        _trackPath = new Path
        {
            Stroke = trackBrush,
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Data = BuildCircleGeometry(center, radius)
        };

        _arcPath = new Path
        {
            Stroke = accentBrush,
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Data = BuildArcGeometry(center, radius, Math.Clamp(fraction, 0.0, 1.0))
        };

        var centerStack = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        _percentText = new TextBlock
        {
            Text = percentLabel,
            FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI Variable Text, Segoe UI"),
            FontSize = size * 0.24,
            FontWeight = FontWeights.SemiBold,
            Foreground = primaryFgBrush,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center
        };

        _subText = new TextBlock
        {
            Text = subLabel,
            FontSize = Math.Max(9, size * 0.12),
            Foreground = mutedFgBrush,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, -1, 0, 0)
        };

        centerStack.Children.Add(_percentText);
        if (!string.IsNullOrWhiteSpace(subLabel))
            centerStack.Children.Add(_subText);

        Children.Add(_trackPath);
        Children.Add(_arcPath);
        Children.Add(centerStack);
    }

    private static Geometry BuildCircleGeometry(double center, double radius) =>
        new EllipseGeometry(new Point(center, center), radius, radius);

    private static Geometry? BuildArcGeometry(double center, double radius, double fraction)
    {
        if (fraction <= 0.005) return null;
        if (fraction >= 0.999)
            return BuildCircleGeometry(center, radius);

        double startAngle = -Math.PI / 2.0;
        double sweepAngle = fraction * Math.PI * 2.0;
        double endAngle = startAngle + sweepAngle;

        var startPt = new Point(
            center + radius * Math.Cos(startAngle),
            center + radius * Math.Sin(startAngle));
        var endPt = new Point(
            center + radius * Math.Cos(endAngle),
            center + radius * Math.Sin(endAngle));

        bool isLargeArc = sweepAngle > Math.PI;
        var fig = new PathFigure { StartPoint = startPt, IsClosed = false };
        fig.Segments.Add(new ArcSegment(
            endPt,
            new Size(radius, radius),
            0,
            isLargeArc,
            SweepDirection.Clockwise,
            true));

        return new PathGeometry([fig]);
    }
}
