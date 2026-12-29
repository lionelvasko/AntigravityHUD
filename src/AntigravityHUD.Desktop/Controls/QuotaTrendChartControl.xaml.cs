using AntigravityHUD.Desktop.Services;
using AntigravityHUD.Shared.Analytics;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;

namespace AntigravityHUD.Desktop.Controls;

public sealed partial class QuotaTrendChartControl : UserControl
{
    private QuotaHistoryStore _history = new();
    private CachedState _state = new();
    private TimeSpan _window = TimeSpan.FromHours(24);
    private string _lang = "en";
    private IReadOnlyList<TrendSeries> _currentSeries = [];
    private Line? _hoverLine;
    private DateTimeOffset _minTime;
    private DateTimeOffset _maxTime;
    private double _plotLeft = 36;
    private double _plotTop = 10;
    private double _plotWidth = 100;
    private double _plotHeight = 140;

    public QuotaTrendChartControl()
    {
        InitializeComponent();
        UpdateToggleVisuals();
    }

    public void SetChartHeight(double minHeight) => ChartCanvas.MinHeight = minHeight;

    public void UpdateData(QuotaHistoryStore history, CachedState state, string lang = "en")
    {
        _history = history;
        _state = state;
        _lang = LocalizationService.NormalizeLanguage(lang);
        TitleText.Text = LocalizationService.T(_lang, "chart.trend_title");
        Btn24h.Content = LocalizationService.T(_lang, "chart.trend_24h");
        Btn7d.Content = LocalizationService.T(_lang, "chart.trend_7d");
        EmptyText.Text = LocalizationService.T(_lang, "chart.trend_empty");
        Rebuild();
    }

    private void Btn24h_Click(object sender, RoutedEventArgs e)
    {
        _window = TimeSpan.FromHours(24);
        UpdateToggleVisuals();
        Rebuild();
    }

    private void Btn7d_Click(object sender, RoutedEventArgs e)
    {
        _window = TimeSpan.FromDays(7);
        UpdateToggleVisuals();
        Rebuild();
    }

    private void UpdateToggleVisuals()
    {
        bool is24h = _window.TotalHours <= 24;
        var activeBg = ThemeBrushHelper.Resolve(this, "HudAccentSoftBrush", Color.FromArgb(40, 96, 165, 250));
        var activeFg = ThemeBrushHelper.Resolve(this, "HudAccentBrush", Color.FromArgb(255, 96, 165, 250));
        var idleFg = ThemeBrushHelper.Resolve(this, "HudFgSecondaryBrush", Color.FromArgb(255, 176, 184, 196));
        var transparent = new SolidColorBrush(Colors.Transparent);

        Btn24h.Background = is24h ? activeBg : transparent;
        Btn24h.Foreground = is24h ? activeFg : idleFg;
        Btn7d.Background = !is24h ? activeBg : transparent;
        Btn7d.Foreground = !is24h ? activeFg : idleFg;
    }

    private void ChartCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => DrawCanvas();

    private void Rebuild()
    {
        _currentSeries = ChartDataBuilder.BuildTrendSeries(_history, _state, _window, lang: _lang);
        int maxPts = _currentSeries.Count > 0 ? _currentSeries.Max(s => s.Points.Count) : 0;
        SubtitleText.Text = maxPts <= 1
            ? LocalizationService.T(_lang, "chart.trend_single_point")
            : LocalizationService.Tf(_lang, "chart.trend_points", maxPts, LocalizationService.T(_lang, _window.TotalHours <= 24 ? "chart.trend_last_24h" : "chart.trend_last_7d"));

        RenderLegend();
        DrawCanvas();
    }

    private void RenderLegend()
    {
        LegendPanel.Children.Clear();
        foreach (var s in _currentSeries)
        {
            var color = GetSeriesColor(s.Key);
            var item = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
            item.Children.Add(new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = new SolidColorBrush(color),
                VerticalAlignment = VerticalAlignment.Center
            });
            item.Children.Add(new TextBlock
            {
                Text = s.Label,
                FontSize = 11.5,
                Foreground = ThemeBrushHelper.Resolve(this, "HudFgSecondaryBrush", Colors.LightGray),
                VerticalAlignment = VerticalAlignment.Center
            });
            LegendPanel.Children.Add(item);
        }
    }

    private void DrawCanvas()
    {
        ChartCanvas.Children.Clear();
        _hoverLine = null;

        double w = ChartCanvas.ActualWidth;
        double h = ChartCanvas.ActualHeight;
        if (w < 80 || h < 60) return;

        if (_currentSeries.Count == 0)
        {
            EmptyText.Visibility = Visibility.Visible;
            return;
        }
        EmptyText.Visibility = Visibility.Collapsed;

        _plotLeft = 36;
        double plotRight = 14;
        _plotTop = 10;
        double plotBottom = 26;
        _plotWidth = Math.Max(10, w - _plotLeft - plotRight);
        _plotHeight = Math.Max(10, h - _plotTop - plotBottom);

        var gridBrush = ThemeBrushHelper.Resolve(this, "HudGridLineBrush", Color.FromArgb(24, 255, 255, 255));
        var labelBrush = ThemeBrushHelper.Resolve(this, "HudFgMutedBrush", Color.FromArgb(255, 130, 140, 155));

        // Faint horizontal gridlines: 0%, 50%, 100%
        foreach (int pct in new[] { 0, 50, 100 })
        {
            double y = _plotTop + _plotHeight * (1.0 - pct / 100.0);
            var line = new Line
            {
                X1 = _plotLeft,
                Y1 = y,
                X2 = _plotLeft + _plotWidth,
                Y2 = y,
                Stroke = gridBrush,
                StrokeThickness = 1,
                StrokeDashArray = pct == 0 ? null : new DoubleCollection { 4, 4 }
            };
            ChartCanvas.Children.Add(line);

            var lbl = new TextBlock
            {
                Text = $"{pct}%",
                FontSize = 10,
                Foreground = labelBrush
            };
            Canvas.SetLeft(lbl, 0);
            Canvas.SetTop(lbl, y - 7);
            ChartCanvas.Children.Add(lbl);
        }

        // Time range
        var allTimes = _currentSeries.SelectMany(s => s.Points.Select(p => p.TimestampUtc)).ToList();
        _minTime = allTimes.Min();
        _maxTime = allTimes.Max();
        bool singlePointMode = (_maxTime - _minTime).TotalSeconds < 60;

        if (singlePointMode)
        {
            var centerLabel = new TextBlock
            {
                Text = LocalizationService.Tf(_lang, "chart.trend_now", _maxTime.ToLocalTime().ToString("HH:mm")),
                FontSize = 10,
                Foreground = labelBrush
            };
            Canvas.SetLeft(centerLabel, _plotLeft + _plotWidth - 65);
            Canvas.SetTop(centerLabel, _plotTop + _plotHeight + 7);
            ChartCanvas.Children.Add(centerLabel);
        }
        else
        {
            string fmt = _window.TotalHours <= 24 ? "HH:mm" : "MM.dd.";
            var startLbl = new TextBlock { Text = _minTime.ToLocalTime().ToString(fmt), FontSize = 10, Foreground = labelBrush };
            var endLbl = new TextBlock { Text = _maxTime.ToLocalTime().ToString(fmt), FontSize = 10, Foreground = labelBrush };
            Canvas.SetLeft(startLbl, _plotLeft);
            Canvas.SetTop(startLbl, _plotTop + _plotHeight + 7);
            Canvas.SetLeft(endLbl, Math.Max(_plotLeft + 40, _plotLeft + _plotWidth - 36));
            Canvas.SetTop(endLbl, _plotTop + _plotHeight + 7);
            ChartCanvas.Children.Add(startLbl);
            ChartCanvas.Children.Add(endLbl);
        }

        // Draw series (weekly dashed/subtle, 5h solid + soft area fill)
        foreach (var s in _currentSeries)
        {
            var color = GetSeriesColor(s.Key);
            bool is5h = s.Key.EndsWith("5h", StringComparison.OrdinalIgnoreCase);

            var coords = new List<Point>(s.Points.Count);
            foreach (var p in s.Points)
            {
                double nx = singlePointMode
                    ? 1.0
                    : (p.TimestampUtc - _minTime).TotalSeconds / Math.Max(1.0, (_maxTime - _minTime).TotalSeconds);
                double x = _plotLeft + Math.Clamp(nx, 0.0, 1.0) * _plotWidth;
                double y = _plotTop + _plotHeight * (1.0 - p.Percent / 100.0);
                coords.Add(new Point(x, y));
            }

            if (singlePointMode)
            {
                // Draw flat baseline from left to right ending in glowing live dot
                var pt = coords[^1];
                coords.Insert(0, new Point(_plotLeft, pt.Y));
            }

            if (coords.Count >= 2)
            {
                // Soft area fill under 5h primary curves
                if (is5h)
                {
                    var areaGeo = new PathGeometry();
                    var areaFig = new PathFigure { StartPoint = new Point(coords[0].X, _plotTop + _plotHeight), IsClosed = true };
                    foreach (var c in coords)
                        areaFig.Segments.Add(new LineSegment { Point = c });
                    areaFig.Segments.Add(new LineSegment { Point = new Point(coords[^1].X, _plotTop + _plotHeight) });
                    areaGeo.Figures.Add(areaFig);

                    var grad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
                    grad.GradientStops.Add(new GradientStop { Color = Color.FromArgb(s.IsPrimary ? (byte)56 : (byte)34, color.R, color.G, color.B), Offset = 0.0 });
                    grad.GradientStops.Add(new GradientStop { Color = Color.FromArgb(0, color.R, color.G, color.B), Offset = 1.0 });

                    ChartCanvas.Children.Add(new Microsoft.UI.Xaml.Shapes.Path { Data = areaGeo, Fill = grad });
                }

                var poly = new Polyline
                {
                    Stroke = new SolidColorBrush(color),
                    StrokeThickness = is5h ? 2.4 : 1.7,
                    StrokeLineJoin = PenLineJoin.Round,
                    Opacity = is5h ? 1.0 : 0.72
                };
                if (!is5h)
                    poly.StrokeDashArray = new DoubleCollection { 5, 4 };

                foreach (var c in coords)
                    poly.Points.Add(c);
                ChartCanvas.Children.Add(poly);
            }

            // Endpoint dot
            var last = coords[^1];
            var dot = new Ellipse
            {
                Width = is5h ? 8 : 6,
                Height = is5h ? 8 : 6,
                Fill = new SolidColorBrush(color),
                Stroke = ThemeBrushHelper.Resolve(this, "HudCardBgBrush", Colors.Black),
                StrokeThickness = 1.5
            };
            Canvas.SetLeft(dot, last.X - dot.Width / 2);
            Canvas.SetTop(dot, last.Y - dot.Height / 2);
            ChartCanvas.Children.Add(dot);
        }

        // Crosshair hover line
        _hoverLine = new Line
        {
            X1 = 0,
            Y1 = _plotTop,
            X2 = 0,
            Y2 = _plotTop + _plotHeight,
            Stroke = ThemeBrushHelper.Resolve(this, "HudFgMutedBrush", Colors.Gray),
            StrokeThickness = 1,
            StrokeDashArray = new DoubleCollection { 3, 3 },
            Visibility = Visibility.Collapsed
        };
        ChartCanvas.Children.Add(_hoverLine);
    }

    private void ChartCanvas_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_hoverLine is null || _currentSeries.Count == 0) return;

        var pos = e.GetCurrentPoint(ChartCanvas).Position;
        if (pos.X < _plotLeft || pos.X > _plotLeft + _plotWidth)
        {
            _hoverLine.Visibility = Visibility.Collapsed;
            HoverReadoutText.Text = "";
            return;
        }

        double ratio = Math.Clamp((pos.X - _plotLeft) / Math.Max(1.0, _plotWidth), 0.0, 1.0);
        var span = (_maxTime - _minTime).TotalSeconds;
        var targetTime = span < 1 ? _maxTime : _minTime.AddSeconds(span * ratio);

        _hoverLine.X1 = pos.X;
        _hoverLine.X2 = pos.X;
        _hoverLine.Visibility = Visibility.Visible;

        var parts = new List<string>();
        foreach (var s in _currentSeries)
        {
            var nearest = s.Points.OrderBy(p => Math.Abs((p.TimestampUtc - targetTime).TotalSeconds)).First();
            parts.Add($"{s.Label.Replace("Gemini ", "G.").Replace("Claude ", "C.")} {nearest.Percent}%");
        }

        HoverReadoutText.Text = $"{targetTime.ToLocalTime():HH:mm}  ·  {string.Join("  ", parts)}";
    }

    private void ChartCanvas_PointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (_hoverLine is not null)
            _hoverLine.Visibility = Visibility.Collapsed;
        HoverReadoutText.Text = "";
    }

    private static Color GetSeriesColor(string key) => key switch
    {
        "gemini5h" => Color.FromArgb(255, 52, 211, 153),      // Emerald
        "geminiWeekly" => Color.FromArgb(255, 96, 165, 250),  // Sky Blue
        "claude5h" => Color.FromArgb(255, 167, 139, 250),     // Violet
        _ => Color.FromArgb(255, 251, 191, 36)                // Amber
    };
}
