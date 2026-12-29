using AntigravityHUD.Desktop.Services;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Services;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace AntigravityHUD.Desktop.Controls;

public sealed partial class EffortMatrixControl : UserControl
{
    public EffortMatrixControl()
    {
        InitializeComponent();
    }

    public void SetItems(IReadOnlyList<EffortVisualItem> items, string lang = "hu")
    {
        var l = LocalizationService.NormalizeLanguage(lang);
        TitleText.Text = LocalizationService.T(l, "effort.matrix_title");
        SubtitleText.Text = LocalizationService.T(l, "effort.matrix_subtitle");
        ColLevelText.Text = LocalizationService.T(l, "effort.matrix_col_level");
        ColSpeedText.Text = LocalizationService.T(l, "effort.matrix_col_speed");
        ColDepthText.Text = LocalizationService.T(l, "effort.matrix_col_depth");
        ColCostText.Text = LocalizationService.T(l, "effort.matrix_col_cost");

        RowsPanel.Children.Clear();
        var primary = ThemeBrushHelper.Resolve(this, "HudFgPrimaryBrush", Colors.White);
        var muted = ThemeBrushHelper.Resolve(this, "HudFgMutedBrush", Colors.Gray);
        var speedBrush = ThemeBrushHelper.Resolve(this, "HudSuccessBrush", Color.FromArgb(255, 52, 211, 153));
        var depthBrush = ThemeBrushHelper.Resolve(this, "HudAccentBrush", Color.FromArgb(255, 96, 165, 250));
        var track = ThemeBrushHelper.Resolve(this, "HudTrackBrush", Color.FromArgb(30, 255, 255, 255));

        foreach (var item in items)
        {
            var costBrush = item.QuotaCostScore switch
            {
                <= 2 => ThemeBrushHelper.Resolve(this, "HudSuccessBrush", Color.FromArgb(255, 52, 211, 153)),
                3 => ThemeBrushHelper.Resolve(this, "HudAccentBrush", Color.FromArgb(255, 96, 165, 250)),
                4 => ThemeBrushHelper.Resolve(this, "HudWarnBrush", Color.FromArgb(255, 251, 191, 36)),
                _ => ThemeBrushHelper.Resolve(this, "HudDangerBrush", Color.FromArgb(255, 248, 113, 113))
            };

            var row = new Grid { ColumnSpacing = 18 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(210) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var labelStack = new StackPanel { Spacing = 1 };
            labelStack.Children.Add(new TextBlock
            {
                Text = item.Guide.EffortLevel,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = primary,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            labelStack.Children.Add(new TextBlock
            {
                Text = item.Guide.RecommendedModel,
                FontSize = 10.5,
                Foreground = muted,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            row.Children.Add(labelStack);

            var speedBar = BuildSegments(item.SpeedScore, speedBrush, track);
            Grid.SetColumn(speedBar, 1);
            row.Children.Add(speedBar);

            var depthBar = BuildSegments(item.DepthScore, depthBrush, track);
            Grid.SetColumn(depthBar, 2);
            row.Children.Add(depthBar);

            var costBar = BuildSegments(item.QuotaCostScore, costBrush, track);
            Grid.SetColumn(costBar, 3);
            row.Children.Add(costBar);

            RowsPanel.Children.Add(row);
        }
    }

    private static Grid BuildSegments(int filled, Brush activeBrush, Brush trackBrush)
    {
        var g = new Grid { ColumnSpacing = 4, VerticalAlignment = VerticalAlignment.Center };
        for (int i = 0; i < 5; i++)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var seg = new Border
            {
                Height = 9,
                CornerRadius = new CornerRadius(4.5),
                Background = i < filled ? activeBrush : trackBrush
            };
            Grid.SetColumn(seg, i);
            g.Children.Add(seg);
        }
        return g;
    }
}
