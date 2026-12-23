using AntigravityHUD.Desktop.Services;
using AntigravityHUD.Shared.Models;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.UI;

namespace AntigravityHUD.Desktop.Controls;

public sealed partial class RadialGaugeControl : UserControl
{
    public double GaugeSize { get; set; } = 104;
    public double Thickness { get; set; } = 9;

    public RadialGaugeControl()
    {
        InitializeComponent();
        ApplySizing();
    }

    public void SetData(QuotaGaugeItem item)
    {
        ApplySizing();
        PercentText.Text = $"{item.Percent}%";
        WindowText.Text = item.WindowLabel;

        var brushKey = item.Tier switch
        {
            QuotaTier.Healthy => "HudSuccessBrush",
            QuotaTier.Warning => "HudWarnBrush",
            QuotaTier.Critical => "HudDangerBrush",
            _ => "HudAccentBrush"
        };

        ArcPath.Stroke = ThemeBrushHelper.Resolve(this, brushKey, Color.FromArgb(255, 96, 165, 250));

        DrawArc(item.Fraction);
    }

    public void SetSize(double size, double thickness)
    {
        GaugeSize = size;
        Thickness = thickness;
        ApplySizing();
    }

    private void ApplySizing()
    {
        RootGrid.Width = GaugeSize;
        RootGrid.Height = GaugeSize;
        TrackPath.StrokeThickness = Thickness;
        ArcPath.StrokeThickness = Thickness;
        PercentText.FontSize = Math.Round(GaugeSize * 0.24);
        WindowText.FontSize = Math.Max(10, Math.Round(GaugeSize * 0.11));

        double center = GaugeSize / 2.0;
        double radius = (GaugeSize - Thickness) / 2.0;
        TrackPath.Data = new EllipseGeometry
        {
            Center = new Point(center, center),
            RadiusX = radius,
            RadiusY = radius
        };
    }

    private void DrawArc(double fraction)
    {
        double clamped = Math.Clamp(fraction, 0.0, 1.0);
        if (clamped <= 0.005)
        {
            ArcPath.Data = null;
            return;
        }

        double center = GaugeSize / 2.0;
        double radius = (GaugeSize - Thickness) / 2.0;

        if (clamped >= 0.999)
        {
            ArcPath.Data = new EllipseGeometry
            {
                Center = new Point(center, center),
                RadiusX = radius,
                RadiusY = radius
            };
            return;
        }

        double startAngle = -Math.PI / 2.0;
        double sweep = clamped * Math.PI * 2.0;
        double endAngle = startAngle + sweep;

        var startPt = new Point(center + radius * Math.Cos(startAngle), center + radius * Math.Sin(startAngle));
        var endPt = new Point(center + radius * Math.Cos(endAngle), center + radius * Math.Sin(endAngle));

        var fig = new PathFigure { StartPoint = startPt, IsClosed = false };
        fig.Segments.Add(new ArcSegment
        {
            Point = endPt,
            Size = new Size(radius, radius),
            IsLargeArc = sweep > Math.PI,
            SweepDirection = SweepDirection.Clockwise
        });

        var geo = new PathGeometry();
        geo.Figures.Add(fig);
        ArcPath.Data = geo;
    }
}
