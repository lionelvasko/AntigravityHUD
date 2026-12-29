using System.Globalization;
using AntigravityHUD.Desktop.Services;
using AntigravityHUD.Shared.Formatting;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Services;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI;

namespace AntigravityHUD.Desktop.Pages;

public sealed partial class ModelsPage : Page
{
    private DesktopAppState? _appState;
    private string _providerFilter = "All";

    public ModelsPage()
    {
        InitializeComponent();
    }

    public void Bind(DesktopAppState appState)
    {
        _appState = appState;
        OnlyUnlockedToggle.IsChecked = appState.Settings.HideUnavailableModels;
        UpdateFilterVisuals();
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (_appState is null) return;
        var l = _appState.Lang;
        PageTitleText.Text = LocalizationService.T(l, "tab.models");
        PageSubtitleText.Text = LocalizationService.T(l, "models.page_subtitle");
        SearchBox.PlaceholderText = LocalizationService.T(l, "models.search_placeholder_desktop");
        FilterAllBtn.Content = LocalizationService.T(l, "models.filter_all");
        OnlyUnlockedToggle.Content = LocalizationService.T(l, "models.filter_only_unlocked");

        var query = SearchBox.Text?.Trim() ?? "";
        var list = _appState.Cache.Catalog
            .Select(m => (Model: m, Guidance: LocalizationService.GetModelGuidance(m, l)));

        if (OnlyUnlockedToggle.IsChecked == true)
            list = list.Where(x => x.Model.IsUnlockedOnAccount);

        if (_providerFilter == "Google")
            list = list.Where(x => x.Model.Provider.Contains("Google", StringComparison.OrdinalIgnoreCase));
        else if (_providerFilter == "Anthropic")
            list = list.Where(x => x.Model.Provider.Contains("Anthropic", StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(query))
        {
            list = list.Where(x =>
                x.Model.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                x.Guidance.Summary.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                x.Guidance.WhenToUse.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                x.Model.SummaryHu.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                x.Model.WhenToUseHu.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                x.Model.Provider.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        var items = list.ToList();
        CardsGrid.Children.Clear();
        CardsGrid.RowDefinitions.Clear();
        CardsGrid.ColumnDefinitions.Clear();
        CardsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        CardsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var muted = ThemeBrushHelper.Resolve(this, "HudFgMutedBrush", Colors.Gray);
        if (items.Count == 0)
        {
            CardsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var empty = new TextBlock
            {
                Text = LocalizationService.T(l, "models.empty_filter_short"),
                Foreground = muted,
                FontSize = 13
            };
            Grid.SetColumnSpan(empty, 2);
            CardsGrid.Children.Add(empty);
            return;
        }

        int rows = (items.Count + 1) / 2;
        for (int r = 0; r < rows; r++)
            CardsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        for (int i = 0; i < items.Count; i++)
        {
            var card = BuildModelCard(items[i].Model, items[i].Guidance, l);
            Grid.SetRow(card, i / 2);
            Grid.SetColumn(card, i % 2);
            CardsGrid.Children.Add(card);
        }
    }

    private Border BuildModelCard(ModelCatalogItem m, LocalizedModelGuidance g, string lang)
    {
        var cardBg = ThemeBrushHelper.Resolve(this, "HudCardBgBrush", Color.FromArgb(18, 255, 255, 255));
        var cardBorder = ThemeBrushHelper.Resolve(this, "HudCardBorderBrush", Color.FromArgb(20, 255, 255, 255));
        var primary = ThemeBrushHelper.Resolve(this, "HudFgPrimaryBrush", Colors.White);
        var secondary = ThemeBrushHelper.Resolve(this, "HudFgSecondaryBrush", Colors.LightGray);
        var muted = ThemeBrushHelper.Resolve(this, "HudFgMutedBrush", Colors.Gray);
        var track = ThemeBrushHelper.Resolve(this, "HudTrackBrush", Color.FromArgb(30, 255, 255, 255));
        var accent = ThemeBrushHelper.Resolve(this, "HudAccentBrush", Color.FromArgb(255, 96, 165, 250));
        var accentSoft = ThemeBrushHelper.Resolve(this, "HudAccentSoftBrush", Color.FromArgb(40, 96, 165, 250));
        var success = ThemeBrushHelper.Resolve(this, "HudSuccessBrush", Color.FromArgb(255, 52, 211, 153));

        var sp = new StackPanel { Spacing = 8 };

        // Header row
        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var titleStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        titleStack.Children.Add(new Ellipse
        {
            Width = 8,
            Height = 8,
            Fill = m.IsUnlockedOnAccount ? success : muted,
            VerticalAlignment = VerticalAlignment.Center
        });
        titleStack.Children.Add(new TextBlock
        {
            Text = m.Name,
            FontSize = 14.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = primary
        });
        if (m.IsNewLaunch)
        {
            titleStack.Children.Add(new Border
            {
                Background = accentSoft,
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(6, 1.5, 6, 1.5),
                Child = new TextBlock { Text = LocalizationService.T(lang, "models.badge_new"), FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = accent }
            });
        }
        head.Children.Add(titleStack);

        var speedBadge = new Border
        {
            Background = track,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8, 2, 8, 2),
            Child = new TextBlock
            {
                Text = !string.IsNullOrWhiteSpace(g.SpeedLabel) ? g.SpeedLabel : m.Provider,
                FontSize = 10.5,
                Foreground = secondary
            }
        };
        Grid.SetColumn(speedBadge, 1);
        head.Children.Add(speedBadge);
        sp.Children.Add(head);

        // Meta
        var meta = new List<string>();
        if (!string.IsNullOrWhiteSpace(g.RoleLabel)) meta.Add(g.RoleLabel);
        if (!string.IsNullOrWhiteSpace(m.ContextWindow)) meta.Add(m.ContextWindow);
        if (!string.IsNullOrWhiteSpace(g.PlanAvailability)) meta.Add(g.PlanAvailability);
        if (meta.Count > 0)
        {
            sp.Children.Add(new TextBlock
            {
                Text = string.Join("  ·  ", meta),
                FontSize = 11,
                Foreground = muted,
                TextWrapping = TextWrapping.Wrap
            });
        }

        // Description
        sp.Children.Add(new TextBlock
        {
            Text = g.WhenToUse,
            FontSize = 12,
            Foreground = secondary,
            TextWrapping = TextWrapping.Wrap
        });

        // Token price strip
        if (m.InputPricePer1M.HasValue && m.OutputPricePer1M.HasValue)
        {
            var pGrid = new Grid();
            pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            pGrid.Children.Add(new TextBlock
            {
                Text = $"In {HudFormatters.FormatUsd(m.InputPricePer1M.Value)}  ·  Out {HudFormatters.FormatUsd(m.OutputPricePer1M.Value)} / 1M",
                FontSize = 11,
                Foreground = muted,
                VerticalAlignment = VerticalAlignment.Center
            });

            if (m.RelativeQuotaMultiplier.HasValue)
            {
                var tierBrush = HudFormatters.GetBurnTier(m.RelativeQuotaMultiplier.Value) switch
                {
                    BurnTier.Low => success,
                    BurnTier.Moderate => ThemeBrushHelper.Resolve(this, "HudWarnBrush", Color.FromArgb(255, 251, 191, 36)),
                    _ => ThemeBrushHelper.Resolve(this, "HudDangerBrush", Color.FromArgb(255, 248, 113, 113))
                };
                var badge = new Border
                {
                    Background = track,
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(7, 2, 7, 2),
                    Child = new TextBlock
                    {
                        Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}×", m.RelativeQuotaMultiplier.Value),
                        FontSize = 10.5,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = tierBrush
                    }
                };
                Grid.SetColumn(badge, 1);
                pGrid.Children.Add(badge);
            }

            sp.Children.Add(new Border
            {
                Background = ThemeBrushHelper.Resolve(this, "HudSubtleSurfaceBrush", Color.FromArgb(14, 255, 255, 255)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 6, 10, 6),
                Child = pGrid
            });
        }

        // Bottom effort chips + actions
        var bottom = new Grid();
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var chips = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, VerticalAlignment = VerticalAlignment.Center };
        foreach (var eff in m.AvailableEfforts.Take(4))
        {
            chips.Children.Add(new Border
            {
                Background = track,
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(6, 2, 6, 2),
                Child = new TextBlock { Text = eff, FontSize = 10, Foreground = secondary }
            });
        }
        bottom.Children.Add(chips);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        if (!string.IsNullOrWhiteSpace(m.CliSampleId) && m.IsUnlockedOnAccount)
        {
            var copyBtn = new Button
            {
                Content = LocalizationService.T(lang, "btn.copy_cli"),
                FontSize = 11,
                Padding = new Thickness(10, 4, 10, 4),
                CornerRadius = new CornerRadius(7)
            };
            var cmd = $"agy --model {m.CliSampleId}";
            copyBtn.Click += (_, _) => _appState?.CopyText(cmd);
            actions.Children.Add(copyBtn);
        }

        var docsBtn = new Button
        {
            Content = "↗",
            FontSize = 11,
            Padding = new Thickness(8, 4, 8, 4),
            CornerRadius = new CornerRadius(7)
        };
        var url = m.DocsUrl;
        docsBtn.Click += (_, _) => DesktopAppState.OpenUrl(url);
        actions.Children.Add(docsBtn);

        Grid.SetColumn(actions, 1);
        bottom.Children.Add(actions);
        sp.Children.Add(bottom);

        return new Border
        {
            Background = cardBg,
            BorderBrush = cardBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16),
            Child = sp
        };
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => RefreshUI();

    private void FilterBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tag)
        {
            _providerFilter = tag;
            UpdateFilterVisuals();
            RefreshUI();
        }
    }

    private void OnlyUnlockedToggle_Click(object sender, RoutedEventArgs e)
    {
        if (_appState is null) return;
        _appState.Settings.HideUnavailableModels = OnlyUnlockedToggle.IsChecked == true;
        _appState.SaveSettings();
        RefreshUI();
    }

    private void UpdateFilterVisuals()
    {
        var activeBg = ThemeBrushHelper.Resolve(this, "HudAccentSoftBrush", Color.FromArgb(40, 96, 165, 250));
        var activeFg = ThemeBrushHelper.Resolve(this, "HudAccentBrush", Color.FromArgb(255, 96, 165, 250));
        var idleBg = ThemeBrushHelper.Resolve(this, "HudCardBgBrush", Color.FromArgb(18, 255, 255, 255));
        var idleFg = ThemeBrushHelper.Resolve(this, "HudFgSecondaryBrush", Colors.LightGray);

        foreach (var (btn, key) in new[] { (FilterAllBtn, "All"), (FilterGoogleBtn, "Google"), (FilterAnthropicBtn, "Anthropic") })
        {
            bool active = _providerFilter == key;
            btn.Background = active ? activeBg : idleBg;
            btn.Foreground = active ? activeFg : idleFg;
        }
    }
}
