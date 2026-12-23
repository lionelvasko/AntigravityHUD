using System.Globalization;
using AntigravityHUD.Desktop.Controls;
using AntigravityHUD.Desktop.Services;
using AntigravityHUD.Shared.Analytics;
using AntigravityHUD.Shared.Formatting;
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

        UpdatedMetaText.Text = _appState.IsRefreshing
            ? "Adatok frissítése folyamatban..."
            : HudFormatters.FormatRelativeUpdated(state.Usage.FetchedAtUtc, state.Usage.Groups.Count > 0, state.Usage.ErrorMessage);

        if (!string.IsNullOrWhiteSpace(state.Usage.ErrorMessage))
        {
            ErrorBar.Message = state.Usage.ErrorMessage;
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
            ReleaseBadgeText.Text = $"Új: {state.Releases.LatestModelVersion}{dateSuffix} ↗";
            ReleaseBadge.Visibility = Visibility.Visible;
        }
        else
        {
            ReleaseBadge.Visibility = Visibility.Collapsed;
        }

        // Gauges
        GaugesGrid.Children.Clear();
        GaugesGrid.ColumnDefinitions.Clear();
        var gauges = ChartDataBuilder.BuildQuotaGauges(state, settings);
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
                    Text = "Nincs elérhető kvótaadat. Ellenőrizd az `agy` CLI bejelentkezést és nyomj a Frissítés gombra.",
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
                    Text = g.HasActiveReset ? $"Reset: {g.CountdownShort}" : "Teljes keret",
                    FontSize = 11.5,
                    Foreground = muted,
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
            ? string.Format(CultureInfo.InvariantCulture, "Neon High tervezés + Helium végrehajtás (~{0:0.0}× kvóta-szorzó).", om)
            : "Neon High tervezés + Helium gyors végrehajtás.";

        // Charts
        TrendChart.UpdateData(_appState.History, state);
        CostChart.UpdateData(state, settings);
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
