using AntigravityHUD.Desktop.Services;
using AntigravityHUD.Shared.Analytics;
using AntigravityHUD.Shared.Services;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace AntigravityHUD.Desktop.Pages;

public sealed partial class EffortPage : Page
{
    private DesktopAppState? _appState;

    public EffortPage()
    {
        InitializeComponent();
    }

    public void Bind(DesktopAppState appState)
    {
        _appState = appState;
        RefreshUI();
    }

    public void RefreshUI()
    {
        var l = _appState?.Lang ?? LocalizationService.LangHu;
        PageTitleText.Text = LocalizationService.T(l, "effort.page_title");
        PageSubtitleText.Text = LocalizationService.T(l, "effort.page_subtitle");
        CalloutTitleText.Text = LocalizationService.T(l, "effort.callout_title");
        CalloutBodyText.Text = LocalizationService.T(l, "effort.callout_body");

        var items = ChartDataBuilder.BuildEffortVisualItems(l);
        MatrixControl.SetItems(items, l);

        GuideCardsPanel.Children.Clear();
        var cardBg = ThemeBrushHelper.Resolve(this, "HudCardBgBrush", Color.FromArgb(18, 255, 255, 255));
        var cardBorder = ThemeBrushHelper.Resolve(this, "HudCardBorderBrush", Color.FromArgb(20, 255, 255, 255));
        var primary = ThemeBrushHelper.Resolve(this, "HudFgPrimaryBrush", Colors.White);
        var secondary = ThemeBrushHelper.Resolve(this, "HudFgSecondaryBrush", Colors.LightGray);
        var muted = ThemeBrushHelper.Resolve(this, "HudFgMutedBrush", Colors.Gray);
        var track = ThemeBrushHelper.Resolve(this, "HudTrackBrush", Color.FromArgb(30, 255, 255, 255));

        foreach (var item in items)
        {
            var g = item.Guide;
            var tierBrush = g.QuotaTier switch
            {
                "low" => ThemeBrushHelper.Resolve(this, "HudSuccessBrush", Color.FromArgb(255, 52, 211, 153)),
                "med" => ThemeBrushHelper.Resolve(this, "HudAccentBrush", Color.FromArgb(255, 96, 165, 250)),
                "high" => ThemeBrushHelper.Resolve(this, "HudWarnBrush", Color.FromArgb(255, 251, 191, 36)),
                _ => ThemeBrushHelper.Resolve(this, "HudDangerBrush", Color.FromArgb(255, 248, 113, 113))
            };

            var row = new Grid { ColumnSpacing = 16 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { Spacing = 4 };
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            titleRow.Children.Add(new TextBlock
            {
                Text = g.TaskTitleHu,
                FontSize = 14.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = primary
            });
            titleRow.Children.Add(new Border
            {
                Background = track,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 2, 8, 2),
                Child = new TextBlock { Text = g.EffortLevel, FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = tierBrush }
            });
            left.Children.Add(titleRow);

            left.Children.Add(new TextBlock
            {
                Text = g.ExamplesHu,
                FontSize = 12,
                Foreground = muted,
                TextWrapping = TextWrapping.Wrap
            });
            left.Children.Add(new TextBlock
            {
                Text = $"{LocalizationService.T(l, "effort.recommended_prefix")}{g.RecommendedModel}  ·  {g.QuotaImpactHu}  —  {g.TipHu}",
                FontSize = 12,
                Foreground = secondary,
                TextWrapping = TextWrapping.Wrap
            });
            row.Children.Add(left);

            var copyBtn = new Button
            {
                Content = LocalizationService.T(l, "effort.copy_cli_btn"),
                CornerRadius = new CornerRadius(8),
                VerticalAlignment = VerticalAlignment.Center
            };
            var cmd = g.CliCommand;
            copyBtn.Click += (_, _) => _appState?.CopyText(cmd);
            Grid.SetColumn(copyBtn, 1);
            row.Children.Add(copyBtn);

            GuideCardsPanel.Children.Add(new Border
            {
                Background = cardBg,
                BorderBrush = cardBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16),
                Child = row
            });
        }
    }
}
