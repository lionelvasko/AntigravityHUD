using AntigravityHUD.Desktop.Services;
using AntigravityHUD.Shared.Services;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace AntigravityHUD.Desktop.Pages;

public sealed partial class PricingPage : Page
{
    private DesktopAppState? _appState;

    public PricingPage()
    {
        InitializeComponent();
        CostChart.ConfigureCompact(maxItems: 20, showDetails: true, showViewAllLink: false);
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
        var l = _appState.Lang;
        PageTitleText.Text = LocalizationService.T(l, "pricing.page_title");
        PageSubtitleText.Text = LocalizationService.T(l, "pricing.page_subtitle");
        PlansEyebrow.Text = LocalizationService.T(l, "pricing.plans_eyebrow");
        AaBtn.Content = LocalizationService.T(l, "pricing.btn_aa_benchmark");
        PlansBtn.Content = LocalizationService.T(l, "pricing.btn_official_plans_long");
        CreditsBtn.Content = LocalizationService.T(l, "pricing.btn_ai_credits");

        CostChart.UpdateData(_appState.Cache, _appState.Settings, l);

        PlansGrid.Children.Clear();
        PlansGrid.RowDefinitions.Clear();
        PlansGrid.ColumnDefinitions.Clear();
        PlansGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        PlansGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        PlansGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var plans = LocalizationService.BuildLocalizedPlans(_appState.Cache.Plans, l);
        int rows = (plans.Count + 2) / 3;
        for (int r = 0; r < rows; r++)
            PlansGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var cardBg = ThemeBrushHelper.Resolve(this, "HudCardBgBrush", Color.FromArgb(18, 255, 255, 255));
        var cardBorder = ThemeBrushHelper.Resolve(this, "HudCardBorderBrush", Color.FromArgb(20, 255, 255, 255));
        var accent = ThemeBrushHelper.Resolve(this, "HudAccentBrush", Color.FromArgb(255, 96, 165, 250));
        var accentSoft = ThemeBrushHelper.Resolve(this, "HudAccentSoftBrush", Color.FromArgb(40, 96, 165, 250));
        var primary = ThemeBrushHelper.Resolve(this, "HudFgPrimaryBrush", Colors.White);
        var secondary = ThemeBrushHelper.Resolve(this, "HudFgSecondaryBrush", Colors.LightGray);

        for (int i = 0; i < plans.Count; i++)
        {
            var p = plans[i];
            var sp = new StackPanel { Spacing = 6 };

            var head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            head.Children.Add(new TextBlock
            {
                Text = p.Name,
                FontSize = 14.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = primary
            });
            if (p.IsHighlighted)
            {
                head.Children.Add(new Border
                {
                    Background = ThemeBrushHelper.Resolve(this, "HudTrackBrush", Color.FromArgb(30, 255, 255, 255)),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(7, 1.5, 7, 1.5),
                    Child = new TextBlock { Text = LocalizationService.T(l, "pricing.badge_recommended"), FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = accent }
                });
            }
            sp.Children.Add(head);

            sp.Children.Add(new TextBlock
            {
                Text = p.PriceUsd,
                FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI"),
                FontSize = 22,
                FontWeight = FontWeights.SemiBold,
                Foreground = primary
            });

            sp.Children.Add(new TextBlock
            {
                Text = p.QuotaCycleHu,
                FontSize = 11.5,
                Foreground = accent
            });

            foreach (var h in p.HighlightsHu)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = "• " + h,
                    FontSize = 11.5,
                    Foreground = secondary,
                    TextWrapping = TextWrapping.Wrap
                });
            }

            var card = new Border
            {
                Background = p.IsHighlighted ? accentSoft : cardBg,
                BorderBrush = p.IsHighlighted ? accent : cardBorder,
                BorderThickness = new Thickness(p.IsHighlighted ? 1.5 : 1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16),
                Child = sp
            };

            Grid.SetRow(card, i / 3);
            Grid.SetColumn(card, i % 3);
            PlansGrid.Children.Add(card);
        }
    }

    private void AaBtn_Click(object sender, RoutedEventArgs e) => DesktopAppState.OpenUrl("https://artificialanalysis.ai/models");
    private void PlansBtn_Click(object sender, RoutedEventArgs e) => DesktopAppState.OpenUrl("https://one.google.com/about/google-ai-plans/");
    private void CreditsBtn_Click(object sender, RoutedEventArgs e) => DesktopAppState.OpenUrl("https://one.google.com/ai/credits");
}
