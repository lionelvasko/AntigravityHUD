using System.Globalization;
using AntigravityHUD.Desktop.Controls;
using AntigravityHUD.Desktop.Services;
using AntigravityHUD.Shared.Analytics;
using AntigravityHUD.Shared.Formatting;
using AntigravityHUD.Shared.Services;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace AntigravityHUD.Desktop.Pages;

public sealed partial class OverviewPage : Page
{
    private DesktopAppState? _appState;

    public OverviewPage()
    {
        InitializeComponent();
        CostChart.ConfigureCompact(maxItems: 5, showDetails: false, showViewAllLink: true);
        CostChart.ViewAllClicked += () => _appState?.RequestNavigate("Pricing");
        CostChart.SortChanged += _ => _appState?.SaveSettings();
    }

    public void Bind(DesktopAppState appState)
    {
        _appState = appState;
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (_appState is null) return;
        var state = _appState.Cache;
        var settings = _appState.Settings;
        var l = _appState.Lang;

        PageTitleText.Text = LocalizationService.T(l, "tab.overview");
        ErrorBar.Title = LocalizationService.T(l, "quota.cli_warning");
        CreditsEyebrow.Text = LocalizationService.T(l, "quota.credits_eyebrow");
        CreditsDescText.Text = LocalizationService.T(l, "quota.credits_desc");
        CreditsBtn.Content = LocalizationService.T(l, "quota.credits_manage_long");
        RecommendedEyebrow.Text = LocalizationService.T(l, "overview.recommended_eyebrow");
        CopyOrchestratorBtn.Content = LocalizationService.T(l, "btn.copy_cli_cmd");

        UpdatedMetaText.Text = _appState.IsRefreshing
            ? LocalizationService.T(l, "updated.refreshing")
            : HudFormatters.FormatRelativeUpdated(state.Usage.FetchedAtUtc, state.Usage.Groups.Count > 0, state.Usage.ErrorMessage, lang: l);

        if (!string.IsNullOrWhiteSpace(state.Usage.ErrorMessage))
        {
            ErrorBar.Message = LocalizationService.LocalizeCliError(state.Usage.ErrorMessage, l);
            ErrorBar.IsOpen = true;
        }
        else
        {
            ErrorBar.IsOpen = false;
        }

        // Release badge
        if (settings.ShowReleaseBanner && !string.IsNullOrWhiteSpace(state.Releases.LatestModelVersion))
        {
            var dateSuffix = string.IsNullOrWhiteSpace(state.Releases.LatestModelDate) ? "" : $" ({state.Releases.LatestModelDate})";
            ReleaseBadgeText.Text = $"{LocalizationService.T(l, "banner.new_prefix")}{state.Releases.LatestModelVersion}{dateSuffix} ↗";
            ReleaseBadge.Visibility = Visibility.Visible;
        }
        else
        {
            ReleaseBadge.Visibility = Visibility.Collapsed;
        }

        // Gauges
        GaugesGrid.Children.Clear();
        GaugesGrid.ColumnDefinitions.Clear();
        var gauges = ChartDataBuilder.BuildQuotaGauges(state, settings, lang: l);
        var cardBg = ThemeBrushHelper.Resolve(this, "HudCardBgBrush", Color.FromArgb(18, 255, 255, 255));
        var cardBorder = ThemeBrushHelper.Resolve(this, "HudCardBorderBrush", Color.FromArgb(20, 255, 255, 255));
        var primary = ThemeBrushHelper.Resolve(this, "HudFgPrimaryBrush", Colors.White);
        var muted = ThemeBrushHelper.Resolve(this, "HudFgMutedBrush", Colors.Gray);

        if (gauges.Count == 0)
        {
            GaugesGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            GaugesGrid.Children.Add(new Border
            {
                Background = cardBg,
                BorderBrush = cardBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(20),
                Child = new TextBlock
                {
                    Text = LocalizationService.T(l, "quota.no_data"),
                    Foreground = muted,
                    FontSize = 13
                }
            });
        }
        else
        {
            for (int i = 0; i < gauges.Count; i++)
            {
                GaugesGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var g = gauges[i];

                var gaugeCtrl = new RadialGaugeControl();
                gaugeCtrl.SetSize(96, 8.5);
                gaugeCtrl.SetData(g);

                var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Spacing = 4 };
                stack.Children.Add(gaugeCtrl);
                stack.Children.Add(new TextBlock
                {
                    Text = g.GroupTitle,
                    FontSize = 13.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = primary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 6, 0, 0)
                });
                stack.Children.Add(new TextBlock
                {
                    Text = g.IsBlockedByWeeklyCap
                        ? LocalizationService.T(l, "quota.weekly_cap_reached")
                        : g.HasActiveReset
                            ? LocalizationService.Tf(l, "quota.reset_prefix", g.CountdownShort)
                            : LocalizationService.T(l, "quota.full_label"),
                    FontSize = 11.5,
                    Foreground = g.IsBlockedByWeeklyCap
                        ? ThemeBrushHelper.Resolve(this, "HudDangerBrush", Color.FromArgb(255, 248, 113, 113))
                        : muted,
                    HorizontalAlignment = HorizontalAlignment.Center
                });

                var card = new Border
                {
                    Background = cardBg,
                    BorderBrush = cardBorder,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(16, 18, 16, 16),
                    Child = stack
                };
                Grid.SetColumn(card, i);
                GaugesGrid.Children.Add(card);
            }
        }

        // Credits
        CreditsValueText.Text = state.Usage.RemainingCredits.HasValue
            ? $"{state.Usage.RemainingCredits.Value:0.##}"
            : "–";

        // Orchestrator summary
        var orch = state.Catalog.FirstOrDefault(m => m.Name.Contains("Orchestrator", StringComparison.OrdinalIgnoreCase));
        OrchestratorMetaText.Text = orch?.RelativeQuotaMultiplier is double om
            ? LocalizationService.Tf(l, "overview.orchestrator_meta", om.ToString("0.0", CultureInfo.InvariantCulture))
            : LocalizationService.T(l, "overview.orchestrator_fallback");

        // Charts
        TrendChart.UpdateData(_appState.History, state, l);
        CostChart.UpdateData(state, settings, l);
    }

    private void CreditsBtn_Click(object sender, RoutedEventArgs e)
    {
        var url = _appState?.Cache.Usage.CreditsUpgradeUri;
        DesktopAppState.OpenUrl(string.IsNullOrWhiteSpace(url) ? "https://one.google.com/ai/credits" : url);
    }

    private void CopyOrchestratorBtn_Click(object sender, RoutedEventArgs e) =>
        _appState?.CopyText("agy --model gemini-pro-orchestrator-neon");

    private void ReleaseBadge_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var url = _appState?.Cache.Releases.LatestModelUrl;
        DesktopAppState.OpenUrl(string.IsNullOrWhiteSpace(url) ? "https://antigravity.google/docs/changelog" : url);
    }
}
