using System.Globalization;
using AntigravityHUD.Desktop.Services;
using AntigravityHUD.Shared.Analytics;
using AntigravityHUD.Shared.Formatting;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Services;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace AntigravityHUD.Desktop.Controls;

public sealed partial class ModelCostBarChartControl : UserControl
{
    private CachedState _state = new();
    private UserSettings _settings = new();
    private string _sortBy = "Blended";
    private string _lang = "hu";
    private int _maxItems = 20;
    private bool _showDetails = true;

    public event Action<string>? SortChanged;
    public event Action? ViewAllClicked;

    public ModelCostBarChartControl()
    {
        InitializeComponent();
        UpdateSortButtons();
    }

    public void ConfigureCompact(int maxItems, bool showDetails, bool showViewAllLink)
    {
        _maxItems = maxItems;
        _showDetails = showDetails;
        ViewAllLink.Visibility = showViewAllLink ? Visibility.Visible : Visibility.Collapsed;
    }

    public void UpdateData(CachedState state, UserSettings settings, string lang = "hu")
    {
        _state = state;
        _settings = settings;
        _lang = LocalizationService.NormalizeLanguage(lang);
        _sortBy = string.IsNullOrWhiteSpace(settings.PricingSortBy) ? "Blended" : settings.PricingSortBy;
        TitleText.Text = LocalizationService.T(_lang, "pricing.chart_title");
        SortBlendedBtn.Content = LocalizationService.T(_lang, "pricing.sort_blended_31");
        SortOutputBtn.Content = LocalizationService.T(_lang, "pricing.sort_output_full");
        SortInputBtn.Content = LocalizationService.T(_lang, "pricing.sort_input_full");
        ViewAllLink.Content = LocalizationService.T(_lang, "pricing.chart_view_all");
        UpdateSortButtons();
        RenderBars();
    }

    private void SortBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tag)
        {
            _sortBy = tag;
            _settings.PricingSortBy = tag;
            UpdateSortButtons();
            RenderBars();
            SortChanged?.Invoke(tag);
        }
    }

    private void ViewAllLink_Click(object sender, RoutedEventArgs e) => ViewAllClicked?.Invoke();

    private void UpdateSortButtons()
    {
        var activeBg = ThemeBrushHelper.Resolve(this, "HudAccentSoftBrush", Color.FromArgb(40, 96, 165, 250));
        var activeFg = ThemeBrushHelper.Resolve(this, "HudAccentBrush", Color.FromArgb(255, 96, 165, 250));
        var idleFg = ThemeBrushHelper.Resolve(this, "HudFgSecondaryBrush", Colors.LightGray);
        var clear = new SolidColorBrush(Colors.Transparent);

        foreach (var (btn, key) in new[] { (SortBlendedBtn, "Blended"), (SortOutputBtn, "Output"), (SortInputBtn, "Input") })
        {
            bool active = string.Equals(_sortBy, key, StringComparison.OrdinalIgnoreCase);
            btn.Background = active ? activeBg : clear;
            btn.Foreground = active ? activeFg : idleFg;
        }
    }

    private void RenderBars()
    {
        BarsPanel.Children.Clear();
        SubtitleText.Text = _state.PricingFetchedAtUtc.HasValue
            ? LocalizationService.Tf(_lang, "pricing.chart_live_sub", _state.PricingFetchedAtUtc.Value.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture))
            : LocalizationService.T(_lang, "pricing.chart_ref_sub");

        var bars = ChartDataBuilder.BuildModelCostBars(_state, _settings, _sortBy, _lang).Take(_maxItems).ToList();
        if (bars.Count == 0)
        {
            BarsPanel.Children.Add(new TextBlock
            {
                Text = LocalizationService.T(_lang, "pricing.chart_empty"),
                FontSize = 12,
                Foreground = ThemeBrushHelper.Resolve(this, "HudFgMutedBrush", Colors.Gray)
            });
            return;
        }

        var primaryFg = ThemeBrushHelper.Resolve(this, "HudFgPrimaryBrush", Colors.White);
        var mutedFg = ThemeBrushHelper.Resolve(this, "HudFgMutedBrush", Colors.Gray);
        var trackBrush = ThemeBrushHelper.Resolve(this, "HudTrackBrush", Color.FromArgb(30, 255, 255, 255));

        foreach (var b in bars)
        {
            var barColor = b.BurnTier switch
            {
                BurnTier.Low => ThemeBrushHelper.Resolve(this, "HudSuccessBrush", Color.FromArgb(255, 52, 211, 153)),
                BurnTier.Moderate => ThemeBrushHelper.Resolve(this, "HudAccentBrush", Color.FromArgb(255, 96, 165, 250)),
                _ => ThemeBrushHelper.Resolve(this, "HudDangerBrush", Color.FromArgb(255, 248, 113, 113))
            };

            var row = new Grid { ColumnSpacing = 14 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(136) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(76) });

            // Name
            var nameBlock = new TextBlock
            {
                Text = b.ShortName,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = primaryFg,
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center
            };
            row.Children.Add(nameBlock);

            // Proportional bar
            var barGrid = new Grid { Height = 10, VerticalAlignment = VerticalAlignment.Center };
            barGrid.Children.Add(new Border { Background = trackBrush, CornerRadius = new CornerRadius(5) });

            var fillGrid = new Grid();
            fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Clamp(b.NormalizedRatio, 0.04, 1.0), GridUnitType.Star) });
            fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(1.0 - b.NormalizedRatio, 0.0001), GridUnitType.Star) });
            fillGrid.Children.Add(new Border { Background = barColor, CornerRadius = new CornerRadius(5) });
            barGrid.Children.Add(fillGrid);
            Grid.SetColumn(barGrid, 1);
            row.Children.Add(barGrid);

            // Multiplier pill
            var pill = new Border
            {
                Background = trackBrush,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(7, 2, 7, 2),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}×", b.Multiplier),
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = barColor
                }
            };
            Grid.SetColumn(pill, 2);
            row.Children.Add(pill);

            // Price
            var priceTxt = new TextBlock
            {
                Text = HudFormatters.FormatUsd(b.SelectedMetricPer1M),
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = primaryFg,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(priceTxt, 3);
            row.Children.Add(priceTxt);

            if (_showDetails)
            {
                var wrapper = new StackPanel { Spacing = 3 };
                wrapper.Children.Add(row);
                var sub = $"In {HudFormatters.FormatUsd(b.InputPer1M)}  ·  Out+Think {HudFormatters.FormatUsd(b.OutputPer1M)}" +
                          (b.CachePer1M.HasValue ? $"  ·  Cache {HudFormatters.FormatUsd(b.CachePer1M.Value)}" : "") +
                          (!string.IsNullOrWhiteSpace(b.ThroughputLabel) ? $"  ·  ⚡ {b.ThroughputLabel}" : "");
                wrapper.Children.Add(new TextBlock
                {
                    Text = sub,
                    FontSize = 10.5,
                    Foreground = mutedFg,
                    Margin = new Thickness(150, 0, 0, 0)
                });
                BarsPanel.Children.Add(wrapper);
            }
            else
            {
                BarsPanel.Children.Add(row);
            }
        }
    }
}
