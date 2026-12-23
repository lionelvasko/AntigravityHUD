using AntigravityHUD.Desktop.Controls;
using AntigravityHUD.Desktop.Services;
using AntigravityHUD.Shared.Formatting;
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

        TrendChart.UpdateData(_appState.History, state);

        CreditsDetailText.Text = state.Usage.RemainingCredits.HasValue
            ? $"Maradék egyenleg: {state.Usage.RemainingCredits.Value:0.##} kredit (túllépéshez)"
            : "Nincs lekérdezett AI kredit egyenleg.";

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
                    Text = group.Description.Replace("Models within this group:", "Érintett modellek:").Trim(),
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
                var tier = HudFormatters.GetQuotaTier(b.RemainingPercent);
                var accent = tier switch
                {
                    Shared.Models.QuotaTier.Healthy => ThemeBrushHelper.Resolve(this, "HudSuccessBrush", Color.FromArgb(255, 52, 211, 153)),
                    Shared.Models.QuotaTier.Warning => ThemeBrushHelper.Resolve(this, "HudWarnBrush", Color.FromArgb(255, 251, 191, 36)),
                    Shared.Models.QuotaTier.Critical => ThemeBrushHelper.Resolve(this, "HudDangerBrush", Color.FromArgb(255, 248, 113, 113)),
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
                    WindowLabel: b.Window == "5h" ? "5 órás" : "Heti",
                    Percent: b.RemainingPercent,
                    Fraction: Math.Clamp(b.RemainingFraction, 0, 1),
                    CountdownShort: HudFormatters.FormatCountdownShort(b),
                    CountdownLong: HudFormatters.FormatCountdownLong(b),
                    ResetLocalText: b.HasActiveReset ? $"{b.ResetTimeUtc!.Value.ToLocalTime():yyyy.MM.dd. HH:mm}" : "Teljes",
                    HasActiveReset: b.HasActiveReset,
                    Tier: tier));
                row.Children.Add(gauge);

                var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 4 };
                info.Children.Add(new TextBlock
                {
                    Text = b.Window == "5h" ? "5 órás gördülő keret" : "Heti összkeret",
                    FontSize = 13.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = primary
                });
                info.Children.Add(new TextBlock
                {
                    Text = b.HasActiveReset
                        ? $"Reset: {b.ResetTimeUtc!.Value.ToLocalTime():MM.dd. HH:mm} ({HudFormatters.FormatCountdownLong(b)})"
                        : "Nincs aktív reset időablak (100% elérhető)",
                    FontSize = 11.5,
                    Foreground = secondary
                });

                // Sleek thin progress strip
                var pTrack = new Grid { Height = 6, Margin = new Thickness(0, 4, 0, 0) };
                pTrack.Children.Add(new Border { Background = track, CornerRadius = new CornerRadius(3) });
                var pFill = new Grid();
                pFill.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(b.RemainingFraction, 0.02), GridUnitType.Star) });
                pFill.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(1.0 - b.RemainingFraction, 0.0001), GridUnitType.Star) });
                pFill.Children.Add(new Border { Background = accent, CornerRadius = new CornerRadius(3) });
                pTrack.Children.Add(pFill);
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
