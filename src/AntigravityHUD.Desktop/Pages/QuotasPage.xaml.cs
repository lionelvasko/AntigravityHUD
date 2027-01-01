using AntigravityHUD.Desktop.Controls;
using AntigravityHUD.Desktop.Services;
using AntigravityHUD.Shared.Formatting;
using AntigravityHUD.Shared.Services;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace AntigravityHUD.Desktop.Pages;

public sealed partial class QuotasPage : Page
{
    private DesktopAppState? _appState;

    public QuotasPage()
    {
        InitializeComponent();
        TrendChart.SetChartHeight(240);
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

        PageTitleText.Text = LocalizationService.T(l, "quotas.page_title");
        PageSubtitleText.Text = LocalizationService.T(l, "quotas.page_subtitle");
        CreditsTitleText.Text = LocalizationService.T(l, "quota.credits_title");
        CreditsManageBtn.Content = LocalizationService.T(l, "quota.manage_btn");
        StrategyTitleText.Text = LocalizationService.T(l, "quota.strategy_title");
        StrategyBodyText.Text = LocalizationService.T(l, "quota.strategy_body");

        TrendChart.UpdateData(_appState.History, state, l);

        CreditsDetailText.Text = state.Usage.RemainingCredits.HasValue
            ? LocalizationService.Tf(l, "quota.credits_remaining_long", state.Usage.RemainingCredits.Value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))
            : LocalizationService.T(l, "quota.credits_none");

        GroupsPanel.Children.Clear();
        var visible = HudFormatters.GetVisibleQuotaGroups(state, settings);
        var cardBg = ThemeBrushHelper.Resolve(this, "HudCardBgBrush", Color.FromArgb(18, 255, 255, 255));
        var cardBorder = ThemeBrushHelper.Resolve(this, "HudCardBorderBrush", Color.FromArgb(20, 255, 255, 255));
        var primary = ThemeBrushHelper.Resolve(this, "HudFgPrimaryBrush", Colors.White);
        var secondary = ThemeBrushHelper.Resolve(this, "HudFgSecondaryBrush", Colors.LightGray);
        var muted = ThemeBrushHelper.Resolve(this, "HudFgMutedBrush", Colors.Gray);
        var track = ThemeBrushHelper.Resolve(this, "HudTrackBrush", Color.FromArgb(30, 255, 255, 255));

        foreach (var group in visible)
        {
            var body = new StackPanel { Spacing = 14 };

            var header = new StackPanel { Spacing = 2 };
            header.Children.Add(new TextBlock
            {
                Text = group.Name,
                FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI"),
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Foreground = primary
            });
            if (!string.IsNullOrWhiteSpace(group.Description))
            {
                header.Children.Add(new TextBlock
                {
                    Text = group.Description.Replace("Models within this group:", LocalizationService.T(l, "quota.affected_models_prefix")).Trim(),
                    FontSize = 12,
                    Foreground = muted,
                    TextWrapping = TextWrapping.Wrap
                });
            }
            body.Children.Add(header);

            var bucketsGrid = new Grid { ColumnSpacing = 18 };
            var ordered = group.Buckets.OrderBy(b => b.Window == "5h" ? 0 : 1).ToList();
            for (int i = 0; i < ordered.Count; i++)
            {
                bucketsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var b = ordered[i];
                bool blockedByWeekly = HudFormatters.IsBucketBlockedByWeeklyCap(group, b);
                int effectivePct = HudFormatters.GetEffectiveRemainingPercent(group, b);
                double effectiveFrac = HudFormatters.GetEffectiveRemainingFraction(group, b);
                var tier = blockedByWeekly ? Shared.Models.QuotaTier.Critical : HudFormatters.GetQuotaTier(effectivePct);
                var dangerBrush = ThemeBrushHelper.Resolve(this, "HudDangerBrush", Color.FromArgb(255, 248, 113, 113));
                var accent = tier switch
                {
                    Shared.Models.QuotaTier.Healthy => ThemeBrushHelper.Resolve(this, "HudSuccessBrush", Color.FromArgb(255, 52, 211, 153)),
                    Shared.Models.QuotaTier.Warning => ThemeBrushHelper.Resolve(this, "HudWarnBrush", Color.FromArgb(255, 251, 191, 36)),
                    Shared.Models.QuotaTier.Critical => dangerBrush,
                    _ => ThemeBrushHelper.Resolve(this, "HudAccentBrush", Color.FromArgb(255, 96, 165, 250))
                };

                var row = new Grid { ColumnSpacing = 16 };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var gauge = new RadialGaugeControl();
                gauge.SetSize(74, 7);
                gauge.SetData(new Shared.Models.QuotaGaugeItem(
                    GroupKey: HudFormatters.IsGeminiGroup(group) ? "gemini" : "claude",
                    GroupTitle: group.Name,
                    Window: b.Window,
                    WindowLabel: LocalizationService.T(l, b.Window == "5h" ? "quota.5h_short" : "quota.weekly_short"),
                    Percent: effectivePct,
                    Fraction: effectiveFrac,
                    CountdownShort: blockedByWeekly
                        ? LocalizationService.T(l, "quota.weekly_cap_reached")
                        : HudFormatters.FormatCountdownShort(b, lang: l),
                    CountdownLong: blockedByWeekly
                        ? LocalizationService.T(l, "quota.blocked_by_weekly_detail")
                        : HudFormatters.FormatCountdownLong(b, lang: l),
                    ResetLocalText: blockedByWeekly
                        ? LocalizationService.T(l, "quota.weekly_cap_reached")
                        : b.HasActiveReset
                            ? $"{b.ResetTimeUtc!.Value.ToLocalTime():yyyy.MM.dd. HH:mm}"
                            : LocalizationService.T(l, "quota.full_label"),
                    HasActiveReset: !blockedByWeekly && b.HasActiveReset,
                    Tier: tier,
                    IsBlockedByWeeklyCap: blockedByWeekly));
                row.Children.Add(gauge);

                var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 4 };
                info.Children.Add(new TextBlock
                {
                    Text = LocalizationService.T(l, b.Window == "5h" ? "quota.5h_rolling" : "quota.weekly_total"),
                    FontSize = 13.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = primary
                });
                info.Children.Add(new TextBlock
                {
                    Text = blockedByWeekly
                        ? LocalizationService.T(l, "quota.blocked_by_weekly_detail")
                        : b.HasActiveReset
                            ? LocalizationService.Tf(l, "quota.reset_at", b.ResetTimeUtc!.Value.ToLocalTime().ToString("MM.dd. HH:mm"), HudFormatters.FormatCountdownLong(b, lang: l))
                            : LocalizationService.T(l, "quota.full_no_active_window"),
                    FontSize = 11.5,
                    Foreground = blockedByWeekly ? dangerBrush : secondary
                });

                // Sleek thin progress strip (avoid drawing a fake sliver when quota is 0%)
                var pTrack = new Grid { Height = 6, Margin = new Thickness(0, 4, 0, 0) };
                pTrack.Children.Add(new Border { Background = track, CornerRadius = new CornerRadius(3) });
                if (effectiveFrac > 0.001)
                {
                    var pFill = new Grid();
                    pFill.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(effectiveFrac, 0.02), GridUnitType.Star) });
                    pFill.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(1.0 - effectiveFrac, 0.0001), GridUnitType.Star) });
                    pFill.Children.Add(new Border { Background = accent, CornerRadius = new CornerRadius(3) });
                    pTrack.Children.Add(pFill);
                }
                info.Children.Add(pTrack);

                Grid.SetColumn(info, 1);
                row.Children.Add(info);
                Grid.SetColumn(row, i);
                bucketsGrid.Children.Add(row);
            }

            body.Children.Add(bucketsGrid);
            GroupsPanel.Children.Add(new Border
            {
                Background = cardBg,
                BorderBrush = cardBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18),
                Child = body
            });
        }
    }

    private void CreditsBtn_Click(object sender, RoutedEventArgs e)
    {
        var url = _appState?.Cache.Usage.CreditsUpgradeUri;
        DesktopAppState.OpenUrl(string.IsNullOrWhiteSpace(url) ? "https://one.google.com/ai/credits" : url);
    }
}
