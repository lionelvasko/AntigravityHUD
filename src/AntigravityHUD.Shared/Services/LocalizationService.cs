using System.Globalization;
using AntigravityHUD.Shared.Models;

namespace AntigravityHUD.Shared.Services;

public sealed record LocalizedModelGuidance(
    string SpeedLabel,
    string RoleLabel,
    string Summary,
    string WhenToUse,
    string RecommendedEffort,
    string PlanAvailability);

public static class LocalizationService
{
    public const string LangHu = "hu";
    public const string LangEn = "en";
    public const string LangDe = "de";

    public const string SourceAuto = "Auto";
    public const string SourceGemini = "Gemini";
    public const string SourceClaude = "Claude";

    public const string WindowMin = "Min";
    public const string Window5h = "5h";
    public const string WindowWeekly = "weekly";

    private static readonly Dictionary<string, string> Hu = new(StringComparer.Ordinal)
    {
        // Common / Header
        ["updated.loading"] = "Betöltés...",
        ["updated.refreshing"] = "Frissítés...",
        ["updated.cli_error"] = "Figyelem: CLI hiba",
        ["updated.waiting"] = "Várakozás az adatokra...",
        ["updated.just_now"] = "Frissítve: épp most",
        ["updated.mins_ago"] = "Frissítve: {0} perce",
        ["updated.at_time"] = "Frissítve: {0}",
        ["btn.refresh"] = "Frissítés",
        ["btn.docs_short"] = "Docs ↗",
        ["btn.copy_cli"] = "CLI másolás",
        ["btn.copy_cli_cmd"] = "CLI parancs másolása",
        ["btn.manage"] = "Kezelés ↗",

        // Header button tooltips
        ["tooltip.refresh"] = "Frissítés most",
        ["tooltip.refresh_live"] = "Élő adatok frissítése",
        ["tooltip.theme_toggle"] = "Téma váltás (Sötét / Világos)",
        ["tooltip.open_desktop"] = "Asztali nézet megnyitása",
        ["tooltip.pin"] = "Ablak kitűzése",
        ["tooltip.unpin"] = "Kitűzés feloldása",
        ["tooltip.settings"] = "Testreszabás és beállítások",
        ["tooltip.hide"] = "Elrejtés (Esc)",

        // Release banner
        ["banner.checking"] = "Frissítések ellenőrzése...",
        ["banner.new_prefix"] = "Új: ",
        ["banner.up_to_date"] = "Naprakész katalógus",

        // Tabs / Nav
        ["tab.overview"] = "Áttekintés",
        ["tab.quotas"] = "Kvóták",
        ["tab.models"] = "Modellek",
        ["tab.effort"] = "Effort",
        ["tab.pricing"] = "Árak",

        // Quotas & compact strip
        ["quota.5h_short"] = "5 órás",
        ["quota.weekly_short"] = "Heti",
        ["quota.5h_title"] = "5 órás keret",
        ["quota.weekly_title"] = "Heti keret",
        ["quota.5h_rolling"] = "5 órás gördülő keret",
        ["quota.weekly_total"] = "Heti összkeret",
        ["quota.full_label"] = "Teljes keret",
        ["quota.full_no_active_window"] = "Nincs aktív reset időablak (100% elérhető)",
        ["quota.weekly_cap_reached"] = "Heti limit elérve",
        ["quota.blocked_by_weekly_detail"] = "Blokkolva a heti keret miatt (0%)",
        ["quota.reset_at"] = "Reset: {0} ({1})",
        ["quota.reset_prefix"] = "Reset: {0}",
        ["quota.full_no_window"] = "Teljes (nincs aktív időablak)",
        ["quota.models_prefix"] = "Modellek:",
        ["quota.affected_models_prefix"] = "Érintett modellek:",
        ["quota.cli_warning"] = "CLI figyelmeztetés",
        ["quota.no_data"] = "Nincs elérhető kvótaadat. Ellenőrizd az `agy` CLI bejelentkezést és nyomj a Frissítés gombra.",
        ["quota.credits_title"] = "Google One AI Kreditek",
        ["quota.credits_eyebrow"] = "GOOGLE ONE AI KREDITEK",
        ["quota.credits_desc"] = "Automatikus túllépési egyenleg személyes fiókon",
        ["quota.credits_remaining"] = "Maradék: {0} kredit (túllépéshez)",
        ["quota.credits_remaining_long"] = "Maradék egyenleg: {0} kredit (túllépéshez)",
        ["quota.credits_unfetched"] = "Nincs lekérdezve (személyes fiók)",
        ["quota.credits_none"] = "Nincs lekérdezett AI kredit egyenleg.",
        ["quota.manage_btn"] = "Kezelés ↗",
        ["quota.credits_manage_long"] = "Kreditek kezelése ↗",
        ["quota.strategy_title"] = "Kvótakímélő stratégia",
        ["quota.strategy_body"] = "Tervezz Neon/Carbon High-on, majd hajtsd végre a szerkesztéseket Helium-mal vagy Orchestrator módban. A Claude keret teljesen különálló.",
        ["quota.tip_orchestrator"] = "Kvótakímélő tipp: Használd az Orchestrator módot — a Neon/Carbon High csak tervez és ellenőriz, a kódolást a gyors Helium intézi.",

        // Overview page
        ["overview.recommended_eyebrow"] = "AJÁNLOTT NAPI MÓD",
        ["overview.orchestrator_meta"] = "Neon High tervezés + Helium végrehajtás (~{0}× kvóta-szorzó).",
        ["overview.orchestrator_fallback"] = "Neon High tervezés + Helium gyors végrehajtás.",
        ["quotas.page_title"] = "Kvóták & Előzmények",
        ["quotas.page_subtitle"] = "Részletes időablakok, pontos reset időpontok és 24 órás / 7 napos fogyási görbe",

        // Models tab / page
        ["models.page_subtitle"] = "Elérhető Gemini, Orchestrator és Claude modellek élő token árakkal és CLI parancsokkal",
        ["models.search_placeholder"] = "Keresés modellre (pl. Neon, Helium, Claude)...",
        ["models.search_placeholder_desktop"] = "Keresés modellre, szerepre vagy szolgáltatóra...",
        ["models.empty_filter"] = "Nincs találat a szűrőkre. Kapcsold ki a „Csak elérhető modellek” opciót a beállításokban.",
        ["models.empty_filter_short"] = "Nincs találat a szűrőkre.",
        ["models.filter_all"] = "Mind",
        ["models.filter_only_unlocked"] = "Csak elérhető",
        ["models.badge_new"] = "ÚJ",
        ["models.effort_prefix"] = "Effort: ",
        ["models.cache_label"] = "Cache",
        ["models.cli_copy_tooltip"] = "Másolás: agy --model {0}",
        ["models.copied_prefix"] = "Másolva: ",
        ["models.docs_tooltip"] = "Hivatalos leírás megnyitása",
        ["models.plan_paid_pro"] = "Pro (fizetős)",
        ["models.plan_limited"] = "Korlátozott",

        // Effort tab / page
        ["effort.page_title"] = "Effort Útmutató",
        ["effort.page_subtitle"] = "Melyik feladatot milyen modellel és Thinking Effort szinttel érdemes indítani?",
        ["effort.intro"] = "Gyors döntési útmutató: melyik feladatot milyen modellel és Thinking Efforttal indítsd el?",
        ["effort.recommended_prefix"] = "Ajánlott: ",
        ["effort.copy_cli_btn"] = "CLI másolás",
        ["effort.callout_title"] = "FONTOS: A Thinking tokenek az Output áron fogynak",
        ["effort.callout_body"] = "Low: ~0.5–1× thinking token (legolcsóbb)  ·  Medium: ~1.5–2× (napi alap)  ·  High: ~3–4× (tervezés / debug)  ·  XHigh: ~5–7× (csak extrém hibákhoz)",
        ["effort.matrix_title"] = "Vizualizált Effort Mátrix",
        ["effort.matrix_subtitle"] = "Sebesség, gondolkodási mélység és relatív kvótaigény összehasonlítása (1–5 skála)",
        ["effort.matrix_col_level"] = "SZINT / MODELL",
        ["effort.matrix_col_speed"] = "SEBESSÉG",
        ["effort.matrix_col_depth"] = "MÉLYSÉG",
        ["effort.matrix_col_cost"] = "KVÓTAIGÉNY",

        // Pricing tab / page
        ["pricing.page_title"] = "Árak & Csomagok",
        ["pricing.page_subtitle"] = "Élő OpenRouter 1M token árak összehasonlítása és Google AI előfizetési csomagok",
        ["pricing.sub_models"] = "Modell árak (1M)",
        ["pricing.sub_plans"] = "Előfizetések",
        ["pricing.live_api"] = "Élő API árak ({0})",
        ["pricing.ref_api"] = "Referencia API árak",
        ["pricing.chart_title"] = "Token költség összehasonlítás ($ / 1M)",
        ["pricing.chart_live_sub"] = "Élő OpenRouter API listaárak ({0}) · relatív kvóta-szorzóval",
        ["pricing.chart_ref_sub"] = "Referencia API árak · relatív kvóta-szorzóval",
        ["pricing.chart_empty"] = "Nincs megjeleníthető áradat a jelenlegi szűrőkkel.",
        ["pricing.chart_view_all"] = "Összes ár →",
        ["pricing.sort_blended"] = "Blended",
        ["pricing.sort_blended_31"] = "Blended 3:1",
        ["pricing.sort_out"] = "Out",
        ["pricing.sort_output_full"] = "Output",
        ["pricing.sort_in"] = "In",
        ["pricing.sort_input_full"] = "Input",
        ["pricing.col_input"] = "Input",
        ["pricing.col_out_think"] = "Out + Think",
        ["pricing.col_cache"] = "Cache",
        ["pricing.thinking_title"] = "Thinking Effort → token és költség hatás",
        ["pricing.thinking_body"] =
            "A gondolkodási tokenek az Output áron (5× drágább!) fogynak a kvótából:\n" +
            "• Low: ~0.5–1× thinking token (legolcsóbb)\n" +
            "• Medium: ~1.5–2× (kiegyensúlyozott napi alap)\n" +
            "• High: ~3–4× (tervezéshez / debug)\n" +
            "• XHigh: ~5–7× (extrém fogyasztás)",
        ["pricing.btn_aa"] = "Artificial Analysis ↗",
        ["pricing.btn_aa_benchmark"] = "Artificial Analysis benchmark ↗",
        ["pricing.btn_gemini_api"] = "Gemini API árak ↗",
        ["pricing.source_note"] = "Forrás: OpenRouter API élő listaárai. Az Antigravity előfizetésben a közös kvóta arányosan fogy (a 3×–5× drágább modell gyorsabban meríti).",
        ["pricing.plans_intro"] = "Személyes Google fiók csomagok (tájékoztató USD árak, friss részletek a hivatalos oldalon):",
        ["pricing.plans_eyebrow"] = "SZEMÉLYES GOOGLE AI CSOMAGOK",
        ["pricing.badge_popular"] = "Legnépszerűbb",
        ["pricing.badge_recommended"] = "Ajánlott",
        ["pricing.btn_official_plans"] = "Hivatalos csomagok ↗",
        ["pricing.btn_official_plans_long"] = "Hivatalos Google AI csomagok ↗",
        ["pricing.btn_ai_credits"] = "AI Kreditek ↗",
        ["pricing.per_month"] = "/ hó",

        // Trend chart
        ["chart.trend_title"] = "Kvóta alakulás",
        ["chart.trend_subtitle_default"] = "Időbeli fogyási görbe (%)",
        ["chart.trend_single_point"] = "Jelenlegi kiindulópont rögzítve — a további mérésekkel alakul a görbe",
        ["chart.trend_points"] = "{0} rögzített mérési pont · {1}",
        ["chart.trend_24h"] = "24 óra",
        ["chart.trend_7d"] = "7 nap",
        ["chart.trend_last_24h"] = "utolsó 24 óra",
        ["chart.trend_last_7d"] = "utolsó 7 nap",
        ["chart.trend_empty"] = "A grafikon a következő frissítésektől kezdve rajzolja az élő idősort.",
        ["chart.trend_now"] = "Most ({0})",
        ["chart.series_gemini_5h"] = "Gemini 5ó",
        ["chart.series_gemini_weekly"] = "Gemini Heti",
        ["chart.series_claude_5h"] = "Claude 5ó",
        ["chart.series_claude_weekly"] = "Claude Heti",

        // Settings panel / page
        ["settings.title"] = "Beállítások",
        ["settings.subtitle"] = "A beállítások élőben szinkronizálódnak a tálca-flyout és a widget között.",
        ["settings.section_visible"] = "LÁTHATÓ ELEMEK",
        ["settings.section_visible_desktop"] = "LÁTHATÓ ELEMEK ÉS SZŰRŐK",
        ["settings.chk_gemini"] = "Gemini kvóták",
        ["settings.chk_gemini_desktop"] = "Gemini kvóták megjelenítése",
        ["settings.chk_third_party"] = "Claude / 3rd-party kvóták",
        ["settings.chk_third_party_desktop"] = "Claude / 3rd-party kvóták megjelenítése",
        ["settings.chk_credits"] = "AI Kreditek egyenlege",
        ["settings.chk_credits_desktop"] = "AI Kreditek kártya",
        ["settings.chk_banner"] = "Újdonságok / verzió sáv",
        ["settings.chk_banner_desktop"] = "Új modell / CLI verzió jelvény",
        ["settings.chk_models_tab"] = "Modellek fül",
        ["settings.chk_hide_locked"] = "Csak a fiókon elérhető modellek",
        ["settings.chk_effort_tab"] = "Effort útmutató fül",
        ["settings.chk_pricing_tab"] = "Árak / csomagok fül",
        ["settings.chk_model_token_prices"] = "Token árak a modellkártyákon",
        ["settings.chk_compact"] = "Kompakt mód (kisebb ablak)",
        ["settings.chk_ram"] = "RAM fogyasztás a láblécben",
        ["settings.section_system"] = "RENDSZER ÉS MEGJELENÉS",
        ["settings.section_appearance_desktop"] = "MEGJELENÉS ÉS FRISSÍTÉS",
        ["settings.section_integration_desktop"] = "RENDSZERINTEGRÁCIÓ",
        ["settings.section_updates"] = "FRISSÍTÉS ÉS TELEPÍTÉS",
        ["settings.section_diagnostics"] = "DIAGNOSZTIKA ÉS ADATOK",
        ["settings.chk_startup"] = "Indítás a Windows-zal",
        ["settings.chk_startup_desktop"] = "Indítás a Windows-zal (tálca mód, --minimized)",
        ["settings.chk_hotkey"] = "Gyorsbillentyű (Win + Alt + A)",
        ["settings.chk_hotkey_desktop"] = "Globális gyorsbillentyű (Win + Alt + A)",
        ["settings.lbl_language"] = "Nyelv",
        ["settings.desc_language"] = "Azonnali nyelvváltás az alkalmazásban, tálcán és widgeten",
        ["settings.lbl_tray_source"] = "Tálcaikon metrika",
        ["settings.desc_tray_source"] = "Melyik szolgáltató kvótáját mutassa a tálca gyűrűikon",
        ["settings.lbl_tray_window"] = "Tálcaikon időablak",
        ["settings.desc_tray_window"] = "Minimum, 5 órás vagy heti keret megjelenítése",
        ["settings.tray_source_auto"] = "Auto (min)",
        ["settings.tray_source_gemini"] = "Gemini",
        ["settings.tray_source_claude"] = "Claude",
        ["settings.tray_window_min"] = "Minimum",
        ["settings.tray_window_5h"] = "5 órás",
        ["settings.tray_window_weekly"] = "Heti",
        ["settings.lbl_theme"] = "Téma",
        ["settings.desc_theme"] = "Automatikusan követi a Windows 11 módot vagy fixálható",
        ["settings.theme_system"] = "Rendszer",
        ["settings.theme_dark"] = "Sötét",
        ["settings.theme_light"] = "Világos",
        ["settings.lbl_refresh"] = "Automatikus frissítés",
        ["settings.desc_refresh"] = "Háttérben történő `agy` CLI kvótalekérdezés",
        ["settings.refresh_2m"] = "2 perc",
        ["settings.refresh_5m"] = "5 perc",
        ["settings.refresh_15m"] = "15 perc",
        ["settings.refresh_manual"] = "Csak kézi",
        ["settings.chk_auto_check_updates"] = "Frissítések ellenőrzése indításkor",
        ["settings.chk_auto_install_updates"] = "Automatikus frissítés telepítése",
        ["settings.chk_auto_install_updates_desktop"] = "Automatikus frissítés telepítése (újraindítással)",
        ["settings.btn_check_update"] = "Frissítés keresése",
        ["settings.btn_check_update_now"] = "Frissítések ellenőrzése most",
        ["settings.btn_modify_install"] = "Komponensek módosítása",
        ["settings.btn_back"] = "Kész — vissza",
        ["settings.diag_version"] = "Telepített verzió: v{0}",
        ["settings.diag_datadir"] = "Közös adatmappa: {0}",
        ["settings.diag_clipath"] = "agy CLI: {0}",
        ["settings.diag_cli_missing"] = "nem található",
        ["settings.diag_history"] = "Rögzített előzménypontok (7 napos history.json): {0}",
        ["settings.btn_open_datadir"] = "Adatmappa megnyitása",
        ["settings.btn_focus_tray"] = "Tálca nézet fókuszba",

        // Updates & Toasts
        ["update.available_title"] = "Új verzió elérhető: v{0}",
        ["update.available_title_short"] = "Új verzió elérhető",
        ["update.downloading"] = "Frissítés letöltése és ellenőrzése folyamatban...",
        ["update.downloading_ver"] = "Frissítés letöltése (v{0})...",
        ["update.available_msg"] = "Jelenlegi verzió: v{0}. A korábban kiválasztott komponensek megmaradnak.",
        ["update.up_to_date"] = "A legfrissebb verziót használod (v{0}).",
        ["update.chip_tooltip"] = "Új verzió elérhető (v{0}) — kattints a frissítéshez",
        ["update.download_failed"] = "Nem sikerült letölteni a frissítést.",
        ["update.download_verify_failed"] = "Nem sikerült letölteni vagy ellenőrizni a frissítést.",
        ["update.launch_failed"] = "Nem sikerült elindítani a frissítőt.",
        ["update.btn_now"] = "Frissítés most",
        ["toast.copied"] = "Másolva a vágólapra",
        ["toast.copy_failed"] = "Nem sikerült a vágólapra másolni.",
        ["toast.desktop_missing"] = "Az asztali WinUI 3 nézet nem található.",
        ["toast.startup_fail"] = "Nem sikerült módosítani az automatikus indítást",
        ["toast.startup_on"] = "Bekapcsolva: indítás a Windows-zal",
        ["toast.startup_off"] = "Kikapcsolva: indítás a Windows-zal",

        // Tray menu & tooltip
        ["tray.loading"] = "Adatok betöltése...",
        ["tray.open"] = "Megnyitás (Win+Alt+A)",
        ["tray.open_desktop"] = "Asztali nézet megnyitása",
        ["tray.refresh"] = "Frissítés most",
        ["tray.metric_menu"] = "Tálcaikon metrika",
        ["tray.language_menu"] = "Nyelv",
        ["tray.startup"] = "Indítás a Windows-zal",
        ["tray.docs"] = "Hivatalos modellek megnyitása",
        ["tray.exit"] = "Kilépés",
        ["tray.cli_error"] = "CLI hiba – kattints a részletekért",
        ["tray.win_5h"] = "5ó",
        ["tray.win_weekly"] = "Heti",
        ["tray.open_dashboard"] = "Teljes dashboard (WinUI 3)",
        ["tray.credits_short"] = "AI Kreditek",
        ["tray.credits_available"] = "{0} kredit elérhető",
        ["tray.credits_overage"] = "Személyes fiók túllépési keret",
        ["tray.dashboard_title"] = "WinUI 3 Dashboard megnyitása",
        ["tray.dashboard_sub"] = "Kvóta-előzmény görbék, ár-diagram és teljes modellkatalógus",
        ["tray.no_match_models"] = "Nincs találat a szűrőkre. A beállításokban (⚙) megjelenítheted az összes modellt.",
        ["tray.effort_dots_legend"] = "● pontok = relatív kvótaigény (1 = legolcsóbb, 5 = maximális). Részletes mátrix a WinUI 3 ablakban.",
        ["tray.installer_missing"] = "A telepítő nem található.",
        ["tray.up_to_date"] = "Naprakész (v{0})",
        ["tray.update_install_tip"] = "Új verzió telepítése",
        ["tray.docs_short"] = "Hivatalos leírás",
        ["tray.pricing_api_tab"] = "API árak (1M)",
        ["tray.pricing_plans_tab"] = "Csomagok",
        ["tray.live_openrouter"] = "Élő OpenRouter ({0})",

        // Widget strings
        ["widget.personal_account"] = "Személyes fiók",
        ["widget.cli_error"] = "CLI hiba",
        ["widget.combo_recommended"] = "★ Orchestrator ({0}×)",
        ["widget.combo_fallback"] = "★ Orchestrator (Neon + Helium)",
        ["widget.ai_credits"] = "AI Kredit: {0}",
        ["widget.pricing_title"] = "Modell árak (1M)",
        ["widget.pricing_rates_hdr"] = "In / Out",
        ["widget.pricing_mult_hdr"] = "Szorzó",
        ["widget.effort_compact"] = "Effort: Low 1× · Med 2× · High 4× · XHigh 6×",
        ["widget.act_refresh"] = "↻ Frissítés",
        ["widget.act_refresh_tip"] = "Élő kvóták és árak frissítése",
        ["widget.act_open_hud"] = "Teljes HUD ↗",
        ["widget.act_open_hud_tip"] = "Antigravity HUD megnyitása",
        ["widget.gemini_short"] = "Gemini",
        ["widget.claude_short"] = "Claude / 3P"
    };

    private static readonly Dictionary<string, string> En = new(StringComparer.Ordinal)
    {
        // Common / Header
        ["updated.loading"] = "Loading...",
        ["updated.refreshing"] = "Refreshing...",
        ["updated.cli_error"] = "Warning: CLI error",
        ["updated.waiting"] = "Waiting for data...",
        ["updated.just_now"] = "Updated: just now",
        ["updated.mins_ago"] = "Updated: {0}m ago",
        ["updated.at_time"] = "Updated: {0}",
        ["btn.refresh"] = "Refresh",
        ["btn.docs_short"] = "Docs ↗",
        ["btn.copy_cli"] = "Copy CLI",
        ["btn.copy_cli_cmd"] = "Copy CLI command",
        ["btn.manage"] = "Manage ↗",

        // Header button tooltips
        ["tooltip.refresh"] = "Refresh now",
        ["tooltip.refresh_live"] = "Refresh live data",
        ["tooltip.theme_toggle"] = "Toggle theme (Dark / Light)",
        ["tooltip.open_desktop"] = "Open desktop view",
        ["tooltip.pin"] = "Pin window",
        ["tooltip.unpin"] = "Unpin window",
        ["tooltip.settings"] = "Customize & settings",
        ["tooltip.hide"] = "Hide (Esc)",

        // Release banner
        ["banner.checking"] = "Checking for updates...",
        ["banner.new_prefix"] = "New: ",
        ["banner.up_to_date"] = "Catalog up to date",

        // Tabs / Nav
        ["tab.overview"] = "Overview",
        ["tab.quotas"] = "Quotas",
        ["tab.models"] = "Models",
        ["tab.effort"] = "Effort",
        ["tab.pricing"] = "Pricing",

        // Quotas & compact strip
        ["quota.5h_short"] = "5h",
        ["quota.weekly_short"] = "Weekly",
        ["quota.5h_title"] = "5-hour window",
        ["quota.weekly_title"] = "Weekly window",
        ["quota.5h_rolling"] = "5-hour rolling window",
        ["quota.weekly_total"] = "Weekly allowance",
        ["quota.full_label"] = "Full quota",
        ["quota.full_no_active_window"] = "No active reset window (100% available)",
        ["quota.weekly_cap_reached"] = "Weekly cap reached",
        ["quota.blocked_by_weekly_detail"] = "Blocked by weekly cap (0%)",
        ["quota.reset_at"] = "Reset: {0} ({1})",
        ["quota.reset_prefix"] = "Reset: {0}",
        ["quota.full_no_window"] = "Full (no active window)",
        ["quota.models_prefix"] = "Models:",
        ["quota.affected_models_prefix"] = "Models in group:",
        ["quota.cli_warning"] = "CLI warning",
        ["quota.no_data"] = "No quota data available. Verify your `agy` CLI login and click Refresh.",
        ["quota.credits_title"] = "Google One AI Credits",
        ["quota.credits_eyebrow"] = "GOOGLE ONE AI CREDITS",
        ["quota.credits_desc"] = "Automatic overage balance on personal account",
        ["quota.credits_remaining"] = "Remaining: {0} credits (for overage)",
        ["quota.credits_remaining_long"] = "Remaining balance: {0} credits (for overage)",
        ["quota.credits_unfetched"] = "Not fetched (personal account)",
        ["quota.credits_none"] = "No AI credit balance fetched.",
        ["quota.manage_btn"] = "Manage ↗",
        ["quota.credits_manage_long"] = "Manage credits ↗",
        ["quota.strategy_title"] = "Quota-saving strategy",
        ["quota.strategy_body"] = "Plan on Neon/Carbon High, then execute edits with Helium or Orchestrator mode. The Claude pool is completely separate.",
        ["quota.tip_orchestrator"] = "Quota-saving tip: Use Orchestrator mode — Neon/Carbon High plans and verifies, while fast Helium handles edits.",

        // Overview page
        ["overview.recommended_eyebrow"] = "RECOMMENDED DAILY MODE",
        ["overview.orchestrator_meta"] = "Neon High planning + Helium execution (~{0}× quota multiplier).",
        ["overview.orchestrator_fallback"] = "Neon High planning + fast Helium execution.",
        ["quotas.page_title"] = "Quotas & History",
        ["quotas.page_subtitle"] = "Detailed windows, exact reset times, and 24-hour / 7-day burn chart",

        // Models tab / page
        ["models.page_subtitle"] = "Available Gemini, Orchestrator, and Claude models with live token prices and CLI commands",
        ["models.search_placeholder"] = "Search models (e.g. Neon, Helium, Claude)...",
        ["models.search_placeholder_desktop"] = "Search by model, role, or provider...",
        ["models.empty_filter"] = "No models match your filters. Disable “Only unlocked models” in settings.",
        ["models.empty_filter_short"] = "No models match your filters.",
        ["models.filter_all"] = "All",
        ["models.filter_only_unlocked"] = "Unlocked only",
        ["models.badge_new"] = "NEW",
        ["models.effort_prefix"] = "Effort: ",
        ["models.cache_label"] = "Cache",
        ["models.cli_copy_tooltip"] = "Copy: agy --model {0}",
        ["models.copied_prefix"] = "Copied: ",
        ["models.docs_tooltip"] = "Open official docs",
        ["models.plan_paid_pro"] = "Pro (paid)",
        ["models.plan_limited"] = "Limited",

        // Effort tab / page
        ["effort.page_title"] = "Effort Guide",
        ["effort.page_subtitle"] = "Which model and Thinking Effort level should you pick for each task?",
        ["effort.intro"] = "Quick decision guide: which model and Thinking Effort should you pick for each task?",
        ["effort.recommended_prefix"] = "Recommended: ",
        ["effort.copy_cli_btn"] = "Copy CLI",
        ["effort.callout_title"] = "NOTE: Thinking tokens are billed at the Output rate",
        ["effort.callout_body"] = "Low: ~0.5–1× thinking tokens (cheapest)  ·  Medium: ~1.5–2× (daily default)  ·  High: ~3–4× (planning / debug)  ·  XHigh: ~5–7× (extreme bugs only)",
        ["effort.matrix_title"] = "Visual Effort Matrix",
        ["effort.matrix_subtitle"] = "Compare speed, reasoning depth, and relative quota cost (1–5 scale)",
        ["effort.matrix_col_level"] = "LEVEL / MODEL",
        ["effort.matrix_col_speed"] = "SPEED",
        ["effort.matrix_col_depth"] = "DEPTH",
        ["effort.matrix_col_cost"] = "QUOTA COST",

        // Pricing tab / page
        ["pricing.page_title"] = "Pricing & Plans",
        ["pricing.page_subtitle"] = "Live OpenRouter 1M token price comparison and Google AI subscription plans",
        ["pricing.sub_models"] = "Model prices (1M)",
        ["pricing.sub_plans"] = "Plans",
        ["pricing.live_api"] = "Live API prices ({0})",
        ["pricing.ref_api"] = "Reference API prices",
        ["pricing.chart_title"] = "Token cost comparison ($ / 1M)",
        ["pricing.chart_live_sub"] = "Live OpenRouter API list prices ({0}) · with relative quota multiplier",
        ["pricing.chart_ref_sub"] = "Reference API prices · with relative quota multiplier",
        ["pricing.chart_empty"] = "No pricing data matches your current filters.",
        ["pricing.chart_view_all"] = "View all prices →",
        ["pricing.sort_blended"] = "Blended",
        ["pricing.sort_blended_31"] = "Blended 3:1",
        ["pricing.sort_out"] = "Out",
        ["pricing.sort_output_full"] = "Output",
        ["pricing.sort_in"] = "In",
        ["pricing.sort_input_full"] = "Input",
        ["pricing.col_input"] = "Input",
        ["pricing.col_out_think"] = "Out + Think",
        ["pricing.col_cache"] = "Cache",
        ["pricing.thinking_title"] = "Thinking Effort → token & cost impact",
        ["pricing.thinking_body"] =
            "Thinking tokens are billed at the Output rate (5× pricier!):\n" +
            "• Low: ~0.5–1× thinking tokens (cheapest)\n" +
            "• Medium: ~1.5–2× (balanced daily driver)\n" +
            "• High: ~3–4× (planning / debugging)\n" +
            "• XHigh: ~5–7× (heavy burn)",
        ["pricing.btn_aa"] = "Artificial Analysis ↗",
        ["pricing.btn_aa_benchmark"] = "Artificial Analysis benchmark ↗",
        ["pricing.btn_gemini_api"] = "Gemini API prices ↗",
        ["pricing.source_note"] = "Source: Live OpenRouter API list prices. Antigravity subscriptions draw down a shared quota proportionally (3×–5× models drain faster).",
        ["pricing.plans_intro"] = "Personal Google account plans (indicative USD prices; check official page for details):",
        ["pricing.plans_eyebrow"] = "PERSONAL GOOGLE AI PLANS",
        ["pricing.badge_popular"] = "Most popular",
        ["pricing.badge_recommended"] = "Recommended",
        ["pricing.btn_official_plans"] = "Official plans ↗",
        ["pricing.btn_official_plans_long"] = "Official Google AI plans ↗",
        ["pricing.btn_ai_credits"] = "AI Credits ↗",
        ["pricing.per_month"] = "/ mo",

        // Trend chart
        ["chart.trend_title"] = "Quota Trend",
        ["chart.trend_subtitle_default"] = "Remaining quota over time (%)",
        ["chart.trend_single_point"] = "Baseline snapshot recorded — curve builds as future refreshes arrive",
        ["chart.trend_points"] = "{0} recorded points · {1}",
        ["chart.trend_24h"] = "24 hours",
        ["chart.trend_7d"] = "7 days",
        ["chart.trend_last_24h"] = "last 24 hours",
        ["chart.trend_last_7d"] = "last 7 days",
        ["chart.trend_empty"] = "The chart will plot live history after the next refresh.",
        ["chart.trend_now"] = "Now ({0})",
        ["chart.series_gemini_5h"] = "Gemini 5h",
        ["chart.series_gemini_weekly"] = "Gemini Wk",
        ["chart.series_claude_5h"] = "Claude 5h",
        ["chart.series_claude_weekly"] = "Claude Wk",

        // Settings panel / page
        ["settings.title"] = "Settings",
        ["settings.subtitle"] = "Settings sync live across the tray flyout, desktop app, and widget.",
        ["settings.section_visible"] = "VISIBLE SECTIONS",
        ["settings.section_visible_desktop"] = "VISIBLE SECTIONS & FILTERS",
        ["settings.chk_gemini"] = "Gemini quotas",
        ["settings.chk_gemini_desktop"] = "Show Gemini quotas",
        ["settings.chk_third_party"] = "Claude / 3rd-party quotas",
        ["settings.chk_third_party_desktop"] = "Show Claude / 3rd-party quotas",
        ["settings.chk_credits"] = "AI Credits balance",
        ["settings.chk_credits_desktop"] = "AI Credits card",
        ["settings.chk_banner"] = "News / release banner",
        ["settings.chk_banner_desktop"] = "New model / CLI release badge",
        ["settings.chk_models_tab"] = "Models tab",
        ["settings.chk_hide_locked"] = "Only models available on account",
        ["settings.chk_effort_tab"] = "Effort guide tab",
        ["settings.chk_pricing_tab"] = "Pricing / plans tab",
        ["settings.chk_model_token_prices"] = "Token prices on model cards",
        ["settings.chk_compact"] = "Compact mode (smaller window)",
        ["settings.chk_ram"] = "RAM usage in footer",
        ["settings.section_system"] = "SYSTEM & APPEARANCE",
        ["settings.section_appearance_desktop"] = "APPEARANCE & REFRESH",
        ["settings.section_integration_desktop"] = "SYSTEM INTEGRATION",
        ["settings.section_updates"] = "UPDATES & INSTALL",
        ["settings.section_diagnostics"] = "DIAGNOSTICS & DATA",
        ["settings.chk_startup"] = "Start with Windows",
        ["settings.chk_startup_desktop"] = "Start with Windows (tray mode, --minimized)",
        ["settings.chk_hotkey"] = "Global hotkey (Win + Alt + A)",
        ["settings.chk_hotkey_desktop"] = "Global hotkey (Win + Alt + A)",
        ["settings.lbl_language"] = "Language",
        ["settings.desc_language"] = "Instant switch across app, tray menu, and Win11 widget",
        ["settings.lbl_tray_source"] = "Tray icon metric",
        ["settings.desc_tray_source"] = "Which provider's quota drives the taskbar ring icon",
        ["settings.lbl_tray_window"] = "Tray icon window",
        ["settings.desc_tray_window"] = "Show minimum, 5-hour, or weekly window",
        ["settings.tray_source_auto"] = "Auto (min)",
        ["settings.tray_source_gemini"] = "Gemini",
        ["settings.tray_source_claude"] = "Claude",
        ["settings.tray_window_min"] = "Minimum",
        ["settings.tray_window_5h"] = "5-hour",
        ["settings.tray_window_weekly"] = "Weekly",
        ["settings.lbl_theme"] = "Theme",
        ["settings.desc_theme"] = "Follow Windows 11 automatically or pin Dark/Light",
        ["settings.theme_system"] = "System",
        ["settings.theme_dark"] = "Dark",
        ["settings.theme_light"] = "Light",
        ["settings.lbl_refresh"] = "Auto-refresh",
        ["settings.desc_refresh"] = "Background `agy` CLI quota polling interval",
        ["settings.refresh_2m"] = "2 min",
        ["settings.refresh_5m"] = "5 min",
        ["settings.refresh_15m"] = "15 min",
        ["settings.refresh_manual"] = "Manual only",
        ["settings.chk_auto_check_updates"] = "Check for updates on startup",
        ["settings.chk_auto_install_updates"] = "Install updates automatically",
        ["settings.chk_auto_install_updates_desktop"] = "Install updates automatically (restarts app)",
        ["settings.btn_check_update"] = "Check for updates",
        ["settings.btn_check_update_now"] = "Check for updates now",
        ["settings.btn_modify_install"] = "Modify components",
        ["settings.btn_back"] = "Done — back",
        ["settings.diag_version"] = "Installed version: v{0}",
        ["settings.diag_datadir"] = "Shared data directory: {0}",
        ["settings.diag_clipath"] = "agy CLI: {0}",
        ["settings.diag_cli_missing"] = "not found",
        ["settings.diag_history"] = "Recorded history points (7-day history.json): {0}",
        ["settings.btn_open_datadir"] = "Open data folder",
        ["settings.btn_focus_tray"] = "Focus tray view",

        // Updates & Toasts
        ["update.available_title"] = "New version available: v{0}",
        ["update.available_title_short"] = "New version available",
        ["update.downloading"] = "Downloading and verifying update...",
        ["update.downloading_ver"] = "Downloading update (v{0})...",
        ["update.available_msg"] = "Current version: v{0}. Previously selected components are preserved.",
        ["update.up_to_date"] = "You're on the latest version (v{0}).",
        ["update.chip_tooltip"] = "Update available (v{0}) — click to install",
        ["update.download_failed"] = "Could not download the update.",
        ["update.download_verify_failed"] = "Could not download or verify the update.",
        ["update.launch_failed"] = "Could not launch the updater.",
        ["update.btn_now"] = "Update now",
        ["toast.copied"] = "Copied to clipboard",
        ["toast.copy_failed"] = "Could not copy to clipboard.",
        ["toast.desktop_missing"] = "Desktop WinUI 3 app not found.",
        ["toast.startup_fail"] = "Could not update startup setting",
        ["toast.startup_on"] = "Enabled: start with Windows",
        ["toast.startup_off"] = "Disabled: start with Windows",

        // Tray menu & tooltip
        ["tray.loading"] = "Loading data...",
        ["tray.open"] = "Open (Win+Alt+A)",
        ["tray.open_desktop"] = "Open desktop view",
        ["tray.refresh"] = "Refresh now",
        ["tray.metric_menu"] = "Tray icon metric",
        ["tray.language_menu"] = "Language",
        ["tray.startup"] = "Start with Windows",
        ["tray.docs"] = "Open official models",
        ["tray.exit"] = "Exit",
        ["tray.cli_error"] = "CLI error – click for details",
        ["tray.win_5h"] = "5h",
        ["tray.win_weekly"] = "Wk",
        ["tray.open_dashboard"] = "Full dashboard (WinUI 3)",
        ["tray.credits_short"] = "AI Credits",
        ["tray.credits_available"] = "{0} credits available",
        ["tray.credits_overage"] = "Personal account overage balance",
        ["tray.dashboard_title"] = "Open WinUI 3 Dashboard",
        ["tray.dashboard_sub"] = "Quota history curves, cost chart & full model catalog",
        ["tray.no_match_models"] = "No models match your filters. Show all models in settings (⚙).",
        ["tray.effort_dots_legend"] = "● dots = relative quota cost (1 = cheapest, 5 = max). Full matrix in the WinUI 3 window.",
        ["tray.installer_missing"] = "Installer not found.",
        ["tray.up_to_date"] = "Up to date (v{0})",
        ["tray.update_install_tip"] = "Install new version",
        ["tray.docs_short"] = "Official docs",
        ["tray.pricing_api_tab"] = "API prices (1M)",
        ["tray.pricing_plans_tab"] = "Plans",
        ["tray.live_openrouter"] = "Live OpenRouter ({0})",

        // Widget strings
        ["widget.personal_account"] = "Personal account",
        ["widget.cli_error"] = "CLI error",
        ["widget.combo_recommended"] = "★ Orchestrator ({0}×)",
        ["widget.combo_fallback"] = "★ Orchestrator (Neon + Helium)",
        ["widget.ai_credits"] = "AI Credits: {0}",
        ["widget.pricing_title"] = "Model prices (1M)",
        ["widget.pricing_rates_hdr"] = "In / Out",
        ["widget.pricing_mult_hdr"] = "Mult.",
        ["widget.effort_compact"] = "Effort: Low 1× · Med 2× · High 4× · XHigh 6×",
        ["widget.act_refresh"] = "↻ Refresh",
        ["widget.act_refresh_tip"] = "Refresh live quotas and prices",
        ["widget.act_open_hud"] = "Open HUD ↗",
        ["widget.act_open_hud_tip"] = "Open Antigravity HUD",
        ["widget.gemini_short"] = "Gemini",
        ["widget.claude_short"] = "Claude / 3P"
    };

    private static readonly Dictionary<string, string> De = new(StringComparer.Ordinal)
    {
        // Common / Header
        ["updated.loading"] = "Wird geladen...",
        ["updated.refreshing"] = "Aktualisierung...",
        ["updated.cli_error"] = "Warnung: CLI-Fehler",
        ["updated.waiting"] = "Warte auf Daten...",
        ["updated.just_now"] = "Aktualisiert: gerade eben",
        ["updated.mins_ago"] = "Aktualisiert: vor {0} Min.",
        ["updated.at_time"] = "Aktualisiert: {0}",
        ["btn.refresh"] = "Aktualisieren",
        ["btn.docs_short"] = "Doku ↗",
        ["btn.copy_cli"] = "CLI kopieren",
        ["btn.copy_cli_cmd"] = "CLI-Befehl kopieren",
        ["btn.manage"] = "Verwalten ↗",

        // Header button tooltips
        ["tooltip.refresh"] = "Jetzt aktualisieren",
        ["tooltip.refresh_live"] = "Live-Daten aktualisieren",
        ["tooltip.theme_toggle"] = "Design wechseln (Dunkel / Hell)",
        ["tooltip.open_desktop"] = "Desktop-Ansicht öffnen",
        ["tooltip.pin"] = "Fenster anheften",
        ["tooltip.unpin"] = "Anheften lösen",
        ["tooltip.settings"] = "Anpassen & Einstellungen",
        ["tooltip.hide"] = "Ausblenden (Esc)",

        // Release banner
        ["banner.checking"] = "Prüfe auf Updates...",
        ["banner.new_prefix"] = "Neu: ",
        ["banner.up_to_date"] = "Katalog aktuell",

        // Tabs / Nav
        ["tab.overview"] = "Übersicht",
        ["tab.quotas"] = "Kontingente",
        ["tab.models"] = "Modelle",
        ["tab.effort"] = "Effort",
        ["tab.pricing"] = "Preise",

        // Quotas & compact strip
        ["quota.5h_short"] = "5 Std.",
        ["quota.weekly_short"] = "Woche",
        ["quota.5h_title"] = "5-Stunden-Fenster",
        ["quota.weekly_title"] = "Wochenkontingent",
        ["quota.5h_rolling"] = "5-Std.-Zeitfenster",
        ["quota.weekly_total"] = "Wochenkontingent",
        ["quota.full_label"] = "Volles Limit",
        ["quota.full_no_active_window"] = "Kein aktives Reset-Fenster (100% frei)",
        ["quota.weekly_cap_reached"] = "Wochenlimit erreicht",
        ["quota.blocked_by_weekly_detail"] = "Durch Wochenlimit blockiert (0%)",
        ["quota.reset_at"] = "Reset: {0} ({1})",
        ["quota.reset_prefix"] = "Reset: {0}",
        ["quota.full_no_window"] = "Voll (kein aktives Fenster)",
        ["quota.models_prefix"] = "Modelle:",
        ["quota.affected_models_prefix"] = "Modelle in Gruppe:",
        ["quota.cli_warning"] = "CLI-Warnung",
        ["quota.no_data"] = "Keine Kontingentdaten verfügbar. Prüfe den `agy`-CLI-Login und klicke auf Aktualisieren.",
        ["quota.credits_title"] = "Google One AI-Guthaben",
        ["quota.credits_eyebrow"] = "GOOGLE ONE AI-GUTHABEN",
        ["quota.credits_desc"] = "Automatisches Übernutzungsguthaben (persönliches Konto)",
        ["quota.credits_remaining"] = "Verbleibend: {0} Credits (Übernutzung)",
        ["quota.credits_remaining_long"] = "Restguthaben: {0} Credits (Übernutzung)",
        ["quota.credits_unfetched"] = "Nicht abgerufen (persönliches Konto)",
        ["quota.credits_none"] = "Kein AI-Guthaben abgerufen.",
        ["quota.manage_btn"] = "Verwalten ↗",
        ["quota.credits_manage_long"] = "Guthaben verwalten ↗",
        ["quota.strategy_title"] = "Kontingent-Strategie",
        ["quota.strategy_body"] = "Plane mit Neon/Carbon High und führe Änderungen mit Helium oder im Orchestrator-Modus aus. Das Claude-Kontingent ist vollständig getrennt.",
        ["quota.tip_orchestrator"] = "Tipp: Im Orchestrator-Modus plant und prüft Neon/Carbon High, während der schnelle Helium die Änderungen ausführt.",

        // Overview page
        ["overview.recommended_eyebrow"] = "EMPFOHLENER ALLTAGSMODUS",
        ["overview.orchestrator_meta"] = "Neon High Planung + Helium Ausführung (~{0}× Faktor).",
        ["overview.orchestrator_fallback"] = "Neon High Planung + schnelle Helium Ausführung.",
        ["quotas.page_title"] = "Kontingente & Verlauf",
        ["quotas.page_subtitle"] = "Detaillierte Zeitfenster, exakte Reset-Zeiten und 24h- / 7-Tage-Verlauf",

        // Models tab / page
        ["models.page_subtitle"] = "Verfügbare Gemini-, Orchestrator- und Claude-Modelle mit Live-Preisen und CLI-Befehlen",
        ["models.search_placeholder"] = "Modelle suchen (z. B. Neon, Helium, Claude)...",
        ["models.search_placeholder_desktop"] = "Nach Modell, Rolle oder Anbieter suchen...",
        ["models.empty_filter"] = "Keine Treffer. Deaktiviere „Nur verfügbare Modelle“ in den Einstellungen.",
        ["models.empty_filter_short"] = "Keine Treffer für die Filter.",
        ["models.filter_all"] = "Alle",
        ["models.filter_only_unlocked"] = "Nur verfügbar",
        ["models.badge_new"] = "NEU",
        ["models.effort_prefix"] = "Effort: ",
        ["models.cache_label"] = "Cache",
        ["models.cli_copy_tooltip"] = "Kopieren: agy --model {0}",
        ["models.copied_prefix"] = "Kopiert: ",
        ["models.docs_tooltip"] = "Offizielle Doku öffnen",
        ["models.plan_paid_pro"] = "Pro (bezahlt)",
        ["models.plan_limited"] = "Eingeschränkt",

        // Effort tab / page
        ["effort.page_title"] = "Effort-Leitfaden",
        ["effort.page_subtitle"] = "Welches Modell und welchen Thinking Effort solltest du für welche Aufgabe wählen?",
        ["effort.intro"] = "Kurzer Leitfaden: Welches Modell und welchen Thinking Effort solltest du wählen?",
        ["effort.recommended_prefix"] = "Empfohlen: ",
        ["effort.copy_cli_btn"] = "CLI kopieren",
        ["effort.callout_title"] = "HINWEIS: Thinking-Tokens zählen zum Output-Preis",
        ["effort.callout_body"] = "Low: ~0.5–1× Thinking-Tokens (am günstigsten)  ·  Medium: ~1.5–2× (Alltag)  ·  High: ~3–4× (Planung / Debug)  ·  XHigh: ~5–7× (nur Extremfälle)",
        ["effort.matrix_title"] = "Visuelle Effort-Matrix",
        ["effort.matrix_subtitle"] = "Tempo, Denktiefe und relativer Kontingentverbrauch im Vergleich (Skala 1–5)",
        ["effort.matrix_col_level"] = "STUFE / MODELL",
        ["effort.matrix_col_speed"] = "TEMPO",
        ["effort.matrix_col_depth"] = "TIEFE",
        ["effort.matrix_col_cost"] = "VERBRAUCH",

        // Pricing tab / page
        ["pricing.page_title"] = "Preise & Tarife",
        ["pricing.page_subtitle"] = "Live-OpenRouter-1M-Token-Preise und Google-AI-Abos im Vergleich",
        ["pricing.sub_models"] = "Modellpreise (1M)",
        ["pricing.sub_plans"] = "Abos",
        ["pricing.live_api"] = "Live-API-Preise ({0})",
        ["pricing.ref_api"] = "Referenz-API-Preise",
        ["pricing.chart_title"] = "Token-Kostenvergleich ($ / 1M)",
        ["pricing.chart_live_sub"] = "Live-OpenRouter-API-Listenpreise ({0}) · mit Kontingent-Faktor",
        ["pricing.chart_ref_sub"] = "Referenz-API-Preise · mit Kontingent-Faktor",
        ["pricing.chart_empty"] = "Keine Preisdaten für die aktuellen Filter.",
        ["pricing.chart_view_all"] = "Alle Preise →",
        ["pricing.sort_blended"] = "Blended",
        ["pricing.sort_blended_31"] = "Blended 3:1",
        ["pricing.sort_out"] = "Out",
        ["pricing.sort_output_full"] = "Output",
        ["pricing.sort_in"] = "In",
        ["pricing.sort_input_full"] = "Input",
        ["pricing.col_input"] = "Input",
        ["pricing.col_out_think"] = "Out + Think",
        ["pricing.col_cache"] = "Cache",
        ["pricing.thinking_title"] = "Thinking Effort → Token- & Kostenwirkung",
        ["pricing.thinking_body"] =
            "Thinking-Tokens werden zum Output-Preis (5× teurer!) abgerechnet:\n" +
            "• Low: ~0.5–1× Thinking-Tokens (am günstigsten)\n" +
            "• Medium: ~1.5–2× (ausgewogener Alltag)\n" +
            "• High: ~3–4× (Planung / Debugging)\n" +
            "• XHigh: ~5–7× (sehr hoher Verbrauch)",
        ["pricing.btn_aa"] = "Artificial Analysis ↗",
        ["pricing.btn_aa_benchmark"] = "Artificial Analysis Benchmark ↗",
        ["pricing.btn_gemini_api"] = "Gemini-API-Preise ↗",
        ["pricing.source_note"] = "Quelle: Live-Listenpreise der OpenRouter API. Im Antigravity-Abo wird das gemeinsame Kontingent anteilig verbraucht (3×–5× Modelle verbrauchen schneller).",
        ["pricing.plans_intro"] = "Persönliche Google-Konto-Tarife (Richtpreise in USD, Details auf der offiziellen Seite):",
        ["pricing.plans_eyebrow"] = "PERSÖNLICHE GOOGLE-AI-TARIFE",
        ["pricing.badge_popular"] = "Beliebt",
        ["pricing.badge_recommended"] = "Empfohlen",
        ["pricing.btn_official_plans"] = "Offizielle Tarife ↗",
        ["pricing.btn_official_plans_long"] = "Offizielle Google-AI-Tarife ↗",
        ["pricing.btn_ai_credits"] = "AI-Guthaben ↗",
        ["pricing.per_month"] = "/ Mon.",

        // Trend chart
        ["chart.trend_title"] = "Kontingent-Verlauf",
        ["chart.trend_subtitle_default"] = "Verbrauch über die Zeit (%)",
        ["chart.trend_single_point"] = "Startwert erfasst — weitere Messungen bilden die Kurve",
        ["chart.trend_points"] = "{0} Messpunkte · {1}",
        ["chart.trend_24h"] = "24 Std.",
        ["chart.trend_7d"] = "7 Tage",
        ["chart.trend_last_24h"] = "letzte 24 Std.",
        ["chart.trend_last_7d"] = "letzte 7 Tage",
        ["chart.trend_empty"] = "Das Diagramm zeichnet ab dem nächsten Update den Live-Verlauf.",
        ["chart.trend_now"] = "Jetzt ({0})",
        ["chart.series_gemini_5h"] = "Gemini 5h",
        ["chart.series_gemini_weekly"] = "Gemini Wo.",
        ["chart.series_claude_5h"] = "Claude 5h",
        ["chart.series_claude_weekly"] = "Claude Wo.",

        // Settings panel / page
        ["settings.title"] = "Einstellungen",
        ["settings.subtitle"] = "Einstellungen werden live zwischen Tray-Flyout, Desktop-App und Widget synchronisiert.",
        ["settings.section_visible"] = "SICHTBARE BEREICHE",
        ["settings.section_visible_desktop"] = "SICHTBARE BEREICHE & FILTER",
        ["settings.chk_gemini"] = "Gemini-Kontingente",
        ["settings.chk_gemini_desktop"] = "Gemini-Kontingente anzeigen",
        ["settings.chk_third_party"] = "Claude / 3rd-Party-Kontingente",
        ["settings.chk_third_party_desktop"] = "Claude / 3rd-Party-Kontingente anzeigen",
        ["settings.chk_credits"] = "AI-Guthaben-Saldo",
        ["settings.chk_credits_desktop"] = "AI-Guthaben-Karte",
        ["settings.chk_banner"] = "Neuigkeiten- / Versionsleiste",
        ["settings.chk_banner_desktop"] = "Neues Modell / CLI-Versions-Badge",
        ["settings.chk_models_tab"] = "Modelle-Tab",
        ["settings.chk_hide_locked"] = "Nur auf dem Konto verfügbare Modelle",
        ["settings.chk_effort_tab"] = "Effort-Leitfaden-Tab",
        ["settings.chk_pricing_tab"] = "Preise- / Abo-Tab",
        ["settings.chk_model_token_prices"] = "Token-Preise auf Modellkarten",
        ["settings.chk_compact"] = "Kompaktmodus (kleineres Fenster)",
        ["settings.chk_ram"] = "RAM-Verbrauch in der Fußzeile",
        ["settings.section_system"] = "SYSTEM & DARSTELLUNG",
        ["settings.section_appearance_desktop"] = "DARSTELLUNG & AKTUALISIERUNG",
        ["settings.section_integration_desktop"] = "SYSTEMINTEGRATION",
        ["settings.section_updates"] = "UPDATES & INSTALLATION",
        ["settings.section_diagnostics"] = "DIAGNOSE & DATEN",
        ["settings.chk_startup"] = "Mit Windows starten",
        ["settings.chk_startup_desktop"] = "Mit Windows starten (Tray-Modus, --minimized)",
        ["settings.chk_hotkey"] = "Tastenkombination (Win + Alt + A)",
        ["settings.chk_hotkey_desktop"] = "Globale Tastenkombination (Win + Alt + A)",
        ["settings.lbl_language"] = "Sprache",
        ["settings.desc_language"] = "Sofortiger Sprachwechsel in App, Tray und Widget",
        ["settings.lbl_tray_source"] = "Tray-Icon-Metrik",
        ["settings.desc_tray_source"] = "Welcher Anbieter im Taskleisten-Ring angezeigt wird",
        ["settings.lbl_tray_window"] = "Tray-Icon-Fenster",
        ["settings.desc_tray_window"] = "Minimum, 5-Stunden- oder Wochenkontingent",
        ["settings.tray_source_auto"] = "Auto (Min.)",
        ["settings.tray_source_gemini"] = "Gemini",
        ["settings.tray_source_claude"] = "Claude",
        ["settings.tray_window_min"] = "Minimum",
        ["settings.tray_window_5h"] = "5 Std.",
        ["settings.tray_window_weekly"] = "Woche",
        ["settings.lbl_theme"] = "Design",
        ["settings.desc_theme"] = "Folgt automatisch Windows 11 oder fest Dunkel/Hell",
        ["settings.theme_system"] = "System",
        ["settings.theme_dark"] = "Dunkel",
        ["settings.theme_light"] = "Hell",
        ["settings.lbl_refresh"] = "Auto-Aktualisierung",
        ["settings.desc_refresh"] = "Hintergrund-Abfrageintervall für `agy` CLI",
        ["settings.refresh_2m"] = "2 Min.",
        ["settings.refresh_5m"] = "5 Min.",
        ["settings.refresh_15m"] = "15 Min.",
        ["settings.refresh_manual"] = "Nur manuell",
        ["settings.chk_auto_check_updates"] = "Beim Start auf Updates prüfen",
        ["settings.chk_auto_install_updates"] = "Updates automatisch installieren",
        ["settings.chk_auto_install_updates_desktop"] = "Updates automatisch installieren (mit Neustart)",
        ["settings.btn_check_update"] = "Nach Updates suchen",
        ["settings.btn_check_update_now"] = "Jetzt auf Updates prüfen",
        ["settings.btn_modify_install"] = "Komponenten ändern",
        ["settings.btn_back"] = "Fertig — zurück",
        ["settings.diag_version"] = "Installierte Version: v{0}",
        ["settings.diag_datadir"] = "Gemeinsamer Datenordner: {0}",
        ["settings.diag_clipath"] = "agy CLI: {0}",
        ["settings.diag_cli_missing"] = "nicht gefunden",
        ["settings.diag_history"] = "Gespeicherte Verlaufspunkte (7-Tage history.json): {0}",
        ["settings.btn_open_datadir"] = "Datenordner öffnen",
        ["settings.btn_focus_tray"] = "Tray-Ansicht fokussieren",

        // Updates & Toasts
        ["update.available_title"] = "Neue Version verfügbar: v{0}",
        ["update.available_title_short"] = "Neue Version verfügbar",
        ["update.downloading"] = "Update wird heruntergeladen und geprüft...",
        ["update.downloading_ver"] = "Update wird geladen (v{0})...",
        ["update.available_msg"] = "Aktuelle Version: v{0}. Gewählte Komponenten bleiben erhalten.",
        ["update.up_to_date"] = "Du nutzt bereits die neueste Version (v{0}).",
        ["update.chip_tooltip"] = "Update verfügbar (v{0}) — zum Installieren klicken",
        ["update.download_failed"] = "Update konnte nicht heruntergeladen werden.",
        ["update.download_verify_failed"] = "Update konnte nicht geladen oder geprüft werden.",
        ["update.launch_failed"] = "Updater konnte nicht gestartet werden.",
        ["update.btn_now"] = "Jetzt aktualisieren",
        ["toast.copied"] = "In die Zwischenablage kopiert",
        ["toast.copy_failed"] = "Kopieren in die Zwischenablage fehlgeschlagen.",
        ["toast.desktop_missing"] = "Desktop WinUI 3 App nicht gefunden.",
        ["toast.startup_fail"] = "Autostart konnte nicht geändert werden",
        ["toast.startup_on"] = "Aktiviert: Start mit Windows",
        ["toast.startup_off"] = "Deaktiviert: Start mit Windows",

        // Tray menu & tooltip
        ["tray.loading"] = "Daten werden geladen...",
        ["tray.open"] = "Öffnen (Win+Alt+A)",
        ["tray.open_desktop"] = "Desktop-Ansicht öffnen",
        ["tray.refresh"] = "Jetzt aktualisieren",
        ["tray.metric_menu"] = "Tray-Icon-Metrik",
        ["tray.language_menu"] = "Sprache",
        ["tray.startup"] = "Mit Windows starten",
        ["tray.docs"] = "Offizielle Modelle öffnen",
        ["tray.exit"] = "Beenden",
        ["tray.cli_error"] = "CLI-Fehler – für Details klicken",
        ["tray.win_5h"] = "5h",
        ["tray.win_weekly"] = "Wo.",
        ["tray.open_dashboard"] = "Vollständiges Dashboard (WinUI 3)",
        ["tray.credits_short"] = "AI-Credits",
        ["tray.credits_available"] = "{0} Credits verfügbar",
        ["tray.credits_overage"] = "Übernutzungsguthaben (persönliches Konto)",
        ["tray.dashboard_title"] = "WinUI 3 Dashboard öffnen",
        ["tray.dashboard_sub"] = "Verlaufskurven, Preisdiagramm & voller Modellkatalog",
        ["tray.no_match_models"] = "Keine Treffer. Alle Modelle in den Einstellungen (⚙) einblenden.",
        ["tray.effort_dots_legend"] = "● Punkte = relativer Verbrauch (1 = günstig, 5 = max). Volle Matrix im WinUI 3 Fenster.",
        ["tray.installer_missing"] = "Installer nicht gefunden.",
        ["tray.up_to_date"] = "Aktuell (v{0})",
        ["tray.update_install_tip"] = "Neue Version installieren",
        ["tray.docs_short"] = "Offizielle Doku",
        ["tray.pricing_api_tab"] = "API-Preise (1M)",
        ["tray.pricing_plans_tab"] = "Abos",
        ["tray.live_openrouter"] = "Live OpenRouter ({0})",

        // Widget strings
        ["widget.personal_account"] = "Persönliches Konto",
        ["widget.cli_error"] = "CLI-Fehler",
        ["widget.combo_recommended"] = "★ Orchestrator ({0}×)",
        ["widget.combo_fallback"] = "★ Orchestrator (Neon + Helium)",
        ["widget.ai_credits"] = "AI-Credits: {0}",
        ["widget.pricing_title"] = "Modellpreise (1M)",
        ["widget.pricing_rates_hdr"] = "In / Out",
        ["widget.pricing_mult_hdr"] = "Faktor",
        ["widget.effort_compact"] = "Effort: Low 1× · Med 2× · High 4× · XHigh 6×",
        ["widget.act_refresh"] = "↻ Aktualisieren",
        ["widget.act_refresh_tip"] = "Live-Kontingente und Preise aktualisieren",
        ["widget.act_open_hud"] = "HUD öffnen ↗",
        ["widget.act_open_hud_tip"] = "Antigravity HUD öffnen",
        ["widget.gemini_short"] = "Gemini",
        ["widget.claude_short"] = "Claude / 3P"
    };

    public static string NormalizeLanguage(string? lang)
    {
        if (string.IsNullOrWhiteSpace(lang)) return LangEn;
        var v = lang.Trim().ToLowerInvariant();
        if (v.StartsWith("hu", StringComparison.Ordinal)) return LangHu;
        if (v.StartsWith("de", StringComparison.Ordinal)) return LangDe;
        return LangEn;
    }

    public static string NormalizeTraySource(string? source)
    {
        if (string.IsNullOrWhiteSpace(source)) return SourceAuto;
        var v = source.Trim();
        if (v.Equals(SourceGemini, StringComparison.OrdinalIgnoreCase)) return SourceGemini;
        if (v.Equals(SourceClaude, StringComparison.OrdinalIgnoreCase)) return SourceClaude;
        return SourceAuto;
    }

    public static string NormalizeTrayWindow(string? window)
    {
        if (string.IsNullOrWhiteSpace(window)) return WindowMin;
        var v = window.Trim();
        if (v.Equals(Window5h, StringComparison.OrdinalIgnoreCase)) return Window5h;
        if (v.Equals(WindowWeekly, StringComparison.OrdinalIgnoreCase)) return WindowWeekly;
        return WindowMin;
    }

    public static IReadOnlyCollection<string> GetAllKeys() => Hu.Keys;

    public static bool HasKey(string lang, string key) => GetDict(lang).ContainsKey(key);

    public static string T(string lang, string key)
    {
        var dict = GetDict(lang);
        if (dict.TryGetValue(key, out var val)) return val;
        if (En.TryGetValue(key, out var fallback)) return fallback;
        return key;
    }

    public static string Tf(string lang, string key, params object[] args)
    {
        var pattern = T(lang, key);
        try
        {
            return string.Format(CultureInfo.InvariantCulture, pattern, args);
        }
        catch
        {
            return pattern;
        }
    }

    private static Dictionary<string, string> GetDict(string? lang) => NormalizeLanguage(lang) switch
    {
        LangEn => En,
        LangDe => De,
        _ => Hu
    };

    public static string FormatCountdownShort(QuotaBucket? b, string lang, DateTimeOffset? nowUtc = null)
    {
        if (b is null) return "–";
        var l = NormalizeLanguage(lang);
        if (!b.HasActiveReset)
            return l switch { LangEn => "full", LangDe => "voll", _ => "teljes" };

        var rem = b.ResetTimeUtc!.Value - (nowUtc ?? DateTimeOffset.UtcNow);
        if (rem.TotalSeconds <= 0)
            return l switch { LangEn => "soon", LangDe => "bald", _ => "hamarosan" };

        if (rem.TotalDays >= 1)
        {
            int d = (int)rem.TotalDays;
            int h = rem.Hours;
            return l switch
            {
                LangEn => $"{d}d {h}h",
                LangDe => $"{d}T {h}h",
                _ => $"{d}n {h}ó"
            };
        }

        if (rem.TotalHours >= 1)
        {
            int h = (int)rem.TotalHours;
            int m = rem.Minutes;
            return l switch
            {
                LangEn => $"{h}h {m}m",
                LangDe => $"{h}h {m}m",
                _ => $"{h}ó {m}p"
            };
        }

        int mins = Math.Max(1, (int)rem.TotalMinutes);
        return l switch
        {
            LangEn => $"{mins}m",
            LangDe => $"{mins}m",
            _ => $"{mins}p"
        };
    }

    public static string FormatCountdownLong(QuotaBucket? b, string lang, DateTimeOffset? nowUtc = null)
    {
        if (b is null) return "–";
        var l = NormalizeLanguage(lang);
        if (!b.HasActiveReset)
            return l switch { LangEn => "Full", LangDe => "Voll", _ => "Teljes" };

        var rem = b.ResetTimeUtc!.Value - (nowUtc ?? DateTimeOffset.UtcNow);
        if (rem.TotalSeconds <= 0)
            return l switch { LangEn => "Resetting soon", LangDe => "Reset bald", _ => "Reset hamarosan" };

        if (rem.TotalDays >= 1)
        {
            int d = (int)rem.TotalDays;
            int h = rem.Hours;
            return l switch
            {
                LangEn => $"in {d}d {h}h",
                LangDe => $"in {d}T {h}h",
                _ => $"{d}n {h}ó múlva"
            };
        }

        if (rem.TotalHours >= 1)
        {
            int h = (int)rem.TotalHours;
            int m = rem.Minutes;
            return l switch
            {
                LangEn => $"in {h}h {m}m",
                LangDe => $"in {h}h {m}m",
                _ => $"{h}ó {m}p múlva"
            };
        }

        int mins = Math.Max(1, (int)rem.TotalMinutes);
        return l switch
        {
            LangEn => $"in {mins}m",
            LangDe => $"in {mins}m",
            _ => $"{mins}p múlva"
        };
    }

    public static string FormatTypicalTaskEstimate(ModelCatalogItem item, string lang)
    {
        if (!item.InputPricePer1M.HasValue || !item.OutputPricePer1M.HasValue)
            return "";

        double inp = item.InputPricePer1M.Value;
        double outp = item.OutputPricePer1M.Value;
        double cache = item.CacheReadPricePer1M ?? (inp * 0.05);
        double taskCost = (60_000.0 * cache + 10_000.0 * inp + 6_000.0 * outp) / 1_000_000.0;

        return NormalizeLanguage(lang) switch
        {
            LangEn => string.Format(CultureInfo.InvariantCulture, "Typical turn: ~76K tok ≈ ${0:0.00}", taskCost),
            LangDe => string.Format(CultureInfo.InvariantCulture, "Typ. Aufgabe: ~76K Tok ≈ ${0:0.00}", taskCost),
            _ => string.Format(CultureInfo.InvariantCulture, "Tipikus feladat: ~76K tok ≈ ${0:0.00}", taskCost)
        };
    }

    public static string LocalizeCliError(string? errorMessage, string lang)
    {
        if (string.IsNullOrWhiteSpace(errorMessage)) return "";
        var l = NormalizeLanguage(lang);

        if ((errorMessage.Contains("not found", StringComparison.OrdinalIgnoreCase) ||
             errorMessage.Contains("nem található", StringComparison.OrdinalIgnoreCase)) &&
            errorMessage.Contains("agy", StringComparison.OrdinalIgnoreCase))
        {
            return l switch
            {
                LangHu => "Az `agy` CLI nem található. Telepítsd PowerShell-ben: irm https://antigravity.google/cli/install.ps1 | iex",
                LangDe => "`agy` CLI nicht gefunden. In PowerShell installieren: irm https://antigravity.google/cli/install.ps1 | iex",
                _ => "`agy` CLI not found. Install in PowerShell: irm https://antigravity.google/cli/install.ps1 | iex"
            };
        }

        if (errorMessage.Contains("Failed to fetch account quotas", StringComparison.OrdinalIgnoreCase) ||
            errorMessage.Contains("Nem sikerült lekérdezni az egyéni kvótákat", StringComparison.OrdinalIgnoreCase))
        {
            return l switch
            {
                LangHu => "Nem sikerült lekérdezni az egyéni kvótákat.",
                LangDe => "Kontingente konnten nicht abgerufen werden.",
                _ => "Failed to fetch account quotas."
            };
        }

        if (errorMessage.Contains("Timed out", StringComparison.OrdinalIgnoreCase) ||
            errorMessage.Contains("Időtúllépés", StringComparison.OrdinalIgnoreCase))
        {
            return l switch
            {
                LangHu => "Időtúllépés.",
                LangDe => "Zeitüberschreitung.",
                _ => "Timed out."
            };
        }

        if (errorMessage.Contains("Failed to start process", StringComparison.OrdinalIgnoreCase) ||
            errorMessage.Contains("Folyamat indítása sikertelen", StringComparison.OrdinalIgnoreCase))
        {
            return l switch
            {
                LangHu => "Folyamat indítása sikertelen.",
                LangDe => "Prozess konnte nicht gestartet werden.",
                _ => "Failed to start process."
            };
        }

        return errorMessage;
    }

    public static string LocalizePlanAvailability(string raw, string lang)
    {
        var l = NormalizeLanguage(lang);
        if (string.IsNullOrWhiteSpace(raw))
            return T(l, "models.plan_limited");
        if (l == LangHu) return raw;

        return raw
            .Replace("Pro (fizetős)", T(l, "models.plan_paid_pro"), StringComparison.OrdinalIgnoreCase)
            .Replace("Korlátozott", T(l, "models.plan_limited"), StringComparison.OrdinalIgnoreCase);
    }

    public static LocalizedModelGuidance GetModelGuidance(ModelCatalogItem item, string lang)
    {
        var l = NormalizeLanguage(lang);
        var n = item.Name.ToLowerInvariant();
        string plan = LocalizePlanAvailability(item.PlanAvailability, l);

        if (l == LangHu)
        {
            return new LocalizedModelGuidance(
                item.SpeedLabel,
                item.RoleLabel,
                item.SummaryHu,
                item.WhenToUseHu,
                item.RecommendedEffortHu,
                plan);
        }

        if (n.Contains("neon"))
        {
            return l == LangDe
                ? new("Mittel", "Planner / Hauptmodell",
                    "Beste Balance aus Tempo und tiefem Denken; das Hauptmodell für den Alltag.",
                    "Komplexe Programmierung, mehrstufige Planung, schwieriges Debugging, Code-Review.",
                    "Medium als Standard, High für Planung, XHigh nur für hartnäckige Bugs.",
                    string.IsNullOrWhiteSpace(plan) ? "Pro (bezahlt) · Ultra" : plan)
                : new("Balanced", "Planner / Daily driver",
                    "Best balance of speed and deep reasoning; primary everyday model.",
                    "Complex coding, multi-step planning, tricky debugging, code reviews.",
                    "Medium default, High for planning, XHigh only for stubborn bugs.",
                    string.IsNullOrWhiteSpace(plan) ? "Pro (paid) · Ultra" : plan);
        }

        if (n.Contains("carbon"))
        {
            return l == LangDe
                ? new("Gründlich", "Nur Planner / Tiefe Analyse",
                    "Das tiefste Frontier-Modell für große Architekturplanung und lange Denkprozesse.",
                    "Architekturdesign, großes Refactoring, Sicherheits- und Wissenschaftsanalysen.",
                    "High für Planung und Audits (nicht für Kleinigkeiten verschwenden).",
                    string.IsNullOrWhiteSpace(plan) ? "Pro (bezahlt) · Ultra" : plan)
                : new("Thorough", "Planner only / Deep analysis",
                    "Deepest frontier model for large-scale planning and long reasoning chains.",
                    "Architecture design, large refactors, security and scientific analysis.",
                    "High for planning and audits (avoid spending it on trivial edits).",
                    string.IsNullOrWhiteSpace(plan) ? "Pro (paid) · Ultra" : plan);
        }

        if (n.Contains("helium"))
        {
            return l == LangDe
                ? new("Sehr schnell", "Executor / Standard Free",
                    "Schnelles, sparsames Modell für fokussierte Ausführung und parallele Subagents.",
                    "Dateibearbeitung, Tests, Boilerplate, schnelle Iteration, /swarm-Aufgaben.",
                    "Low/Medium für Kleinigkeiten, High als Standard-Executor.",
                    string.IsNullOrWhiteSpace(plan) ? "Free/Plus · Pro · Ultra" : plan)
                : new("Very fast", "Executor / Default Free",
                    "Fast, economical model for focused execution and parallel subagents.",
                    "File edits, running tests, boilerplate, rapid iteration, /swarm work.",
                    "Low/Medium for small tweaks, High for default execution.",
                    string.IsNullOrWhiteSpace(plan) ? "Free/Plus · Pro · Ultra" : plan);
        }

        if (n.Contains("hydrogen"))
        {
            return l == LangDe
                ? new("Schnell", "Executor (Fallback)",
                    "In jedem Tarif verfügbares, schnelles Alltagsmodell.",
                    "Paket-Updates, Dokumentation, einfache UI-Anpassungen, Routine-Skripte.",
                    "Low oder Medium für schnellste und günstigste Ergebnisse.",
                    string.IsNullOrWhiteSpace(plan) ? "Free/Plus · Pro · Ultra" : plan)
                : new("Fast", "Executor (fallback)",
                    "Fast everyday coding model available on every plan.",
                    "Dependency updates, docs, simple UI changes, routine scripts.",
                    "Low or Medium for the fastest, cheapest turnaround.",
                    string.IsNullOrWhiteSpace(plan) ? "Free/Plus · Pro · Ultra" : plan);
        }

        if (n.Contains("orchestrator"))
        {
            return l == LangDe
                ? new("Schnell + Klug", "Empfohlener Standard",
                    "Kombiniert in einem Chat den Top-Planner mit dem schnellen Executor.",
                    "Beste Wahl im Alltag: plant mit Neon/Carbon, programmiert mit Helium.",
                    "Planner: Neon/Carbon High • Executor: Helium Medium.",
                    string.IsNullOrWhiteSpace(plan) ? "Pro (bezahlt) · Ultra" : plan)
                : new("Fast + Smart", "Recommended default",
                    "Combines a frontier planner with a fast executor inside one conversation.",
                    "Best for daily dev: plans with Neon/Carbon, implements with Helium.",
                    "Planner: Neon/Carbon High • Executor: Helium Medium.",
                    string.IsNullOrWhiteSpace(plan) ? "Pro (paid) · Ultra" : plan);
        }

        if (n.Contains("claude opus"))
        {
            return l == LangDe
                ? new("Gründlich", "Partner-Planner",
                    "Anthropic-Spitzenmodell im separaten 3rd-Party-Kontingent (schont Gemini).",
                    "Zweite Meinung, Architektur-Check, anspruchsvolle Programmierung.",
                    "Medium im Alltag, High für komplexe Planung.",
                    string.IsNullOrWhiteSpace(plan) ? "Pro (bezahlt) · Ultra" : plan)
                : new("Thorough", "Partner Planner",
                    "Anthropic flagship in a separate 3rd-party quota pool (preserves Gemini).",
                    "Second opinion, architecture reviews, demanding coding tasks.",
                    "Medium for daily work, High for hard planning.",
                    string.IsNullOrWhiteSpace(plan) ? "Pro (paid) · Ultra" : plan);
        }

        if (n.Contains("claude sonnet"))
        {
            return l == LangDe
                ? new("Schnell–Mittel", "Partner-Executor",
                    "Schnelles Partner-Modell mit hoher Codequalität aus dem 3rd-Party-Kontingent.",
                    "Frontend-Feinschliff, PR-Reviews, alternativer Codestil.",
                    "Medium für das beste Verhältnis aus Tempo und Qualität.",
                    string.IsNullOrWhiteSpace(plan) ? "Pro (bezahlt) · Ultra" : plan)
                : new("Fast–Med", "Partner Executor",
                    "Fast, high-quality partner model drawing from the 3rd-party quota pool.",
                    "Frontend polish, PR reviews, alternative coding style.",
                    "Medium for the best speed-to-quality ratio.",
                    string.IsNullOrWhiteSpace(plan) ? "Pro (paid) · Ultra" : plan);
        }

        bool enterpriseOnly = item.PlanAvailability.Contains("Enterprise", StringComparison.OrdinalIgnoreCase) &&
                              !item.PlanAvailability.Contains("Pro", StringComparison.OrdinalIgnoreCase);

        return l == LangDe
            ? new(item.SpeedLabel,
                enterpriseOnly ? "Nur Enterprise" : "Zusatzmodell",
                "Offizielles Antigravity-Modell aus dem Live-Katalog.",
                "Weitere Details findest du in der offiziellen Dokumentation.",
                "",
                plan)
            : new(item.SpeedLabel,
                enterpriseOnly ? "Enterprise only" : "Additional model",
                "Official Antigravity model from the live catalog.",
                "Open the official docs for full details.",
                "",
                plan);
    }

    public static List<EffortGuideItem> BuildEffortGuide(string lang)
    {
        var l = NormalizeLanguage(lang);
        if (l == LangEn)
        {
            return
            [
                new()
                {
                    TaskTitleHu = "Quick fixes & small tweaks",
                    ExamplesHu = "Typos, renames, boilerplate, simple questions, short scripts",
                    RecommendedModel = "Gemini Helium / Hydrogen",
                    EffortLevel = "Low",
                    QuotaImpactHu = "Minimal quota usage",
                    QuotaTier = "low",
                    CliCommand = "agy --model gemini-helium-low",
                    TipHu = "Avoid spending Neon/Carbon High on trivial steps."
                },
                new()
                {
                    TaskTitleHu = "Daily development (Recommended)",
                    ExamplesHu = "Feature work, multi-file edits, bug fixes, writing tests",
                    RecommendedModel = "Orchestrator (Neon)",
                    EffortLevel = "Neon High + Helium Med",
                    QuotaImpactHu = "Best value per token",
                    QuotaTier = "med",
                    CliCommand = "agy --model gemini-pro-orchestrator-neon",
                    TipHu = "The flagship model plans and reviews while fast Helium applies edits."
                },
                new()
                {
                    TaskTitleHu = "Complex coding in one model",
                    ExamplesHu = "UI/UX iteration, medium refactor, API integration, code review",
                    RecommendedModel = "Gemini Neon",
                    EffortLevel = "Medium",
                    QuotaImpactHu = "Moderate quota usage",
                    QuotaTier = "med",
                    CliCommand = "agy --model gemini-4-neon-medium",
                    TipHu = "Great single-model default when you don't need planner/executor handoff."
                },
                new()
                {
                    TaskTitleHu = "Deep planning & hard debugging",
                    ExamplesHu = "Architecture, multi-file refactor, security audit, elusive bugs",
                    RecommendedModel = "Gemini Neon / Carbon",
                    EffortLevel = "High",
                    QuotaImpactHu = "Higher quota usage",
                    QuotaTier = "high",
                    CliCommand = "agy --model gemini-4-neon-high",
                    TipHu = "Start on High; once the plan is ready, drop back to Medium or Helium."
                },
                new()
                {
                    TaskTitleHu = "Extreme, stubborn problems",
                    ExamplesHu = "Race conditions, large migrations, hard math/systems failures",
                    RecommendedModel = "Gemini Neon",
                    EffortLevel = "Extra (XHigh)",
                    QuotaImpactHu = "Very high quota burn",
                    QuotaTier = "max",
                    CliCommand = "agy --model gemini-4-neon-xhigh",
                    TipHu = "Use sparingly: slower and drains both 5-hour and weekly quotas quickly."
                }
            ];
        }

        if (l == LangDe)
        {
            return
            [
                new()
                {
                    TaskTitleHu = "Schnelle Fixes & Kleinigkeiten",
                    ExamplesHu = "Tippfehler, Umbenennungen, Boilerplate, kurze Fragen, Skripte",
                    RecommendedModel = "Gemini Helium / Hydrogen",
                    EffortLevel = "Low",
                    QuotaImpactHu = "Minimaler Kontingentverbrauch",
                    QuotaTier = "low",
                    CliCommand = "agy --model gemini-helium-low",
                    TipHu = "Keine Neon/Carbon-High-Tokens für triviale Schritte verschwenden."
                },
                new()
                {
                    TaskTitleHu = "Alltags-Entwicklung (Empfohlen)",
                    ExamplesHu = "Features, Multi-Datei-Änderungen, Bugfixes, Tests schreiben",
                    RecommendedModel = "Orchestrator (Neon)",
                    EffortLevel = "Neon High + Helium Med",
                    QuotaImpactHu = "Bestes Preis-Leistungs-Verhältnis",
                    QuotaTier = "med",
                    CliCommand = "agy --model gemini-pro-orchestrator-neon",
                    TipHu = "Das Top-Modell plant und prüft, der schnelle Helium führt die Edits aus."
                },
                new()
                {
                    TaskTitleHu = "Komplexes Coding in einem Modell",
                    ExamplesHu = "UI/UX-Iteration, mittleres Refactoring, API-Integration, Review",
                    RecommendedModel = "Gemini Neon",
                    EffortLevel = "Medium",
                    QuotaImpactHu = "Mittlerer Kontingentverbrauch",
                    QuotaTier = "med",
                    CliCommand = "agy --model gemini-4-neon-medium",
                    TipHu = "Idealer Standard ohne separaten Planner/Executor-Wechsel."
                },
                new()
                {
                    TaskTitleHu = "Tiefe Planung & schweres Debugging",
                    ExamplesHu = "Architektur, großes Refactoring, Sicherheitsaudit, subtile Bugs",
                    RecommendedModel = "Gemini Neon / Carbon",
                    EffortLevel = "High",
                    QuotaImpactHu = "Höherer Kontingentverbrauch",
                    QuotaTier = "high",
                    CliCommand = "agy --model gemini-4-neon-high",
                    TipHu = "Starte mit High; sobald der Plan steht, wechsle auf Medium oder Helium."
                },
                new()
                {
                    TaskTitleHu = "Extreme, hartnäckige Probleme",
                    ExamplesHu = "Race Conditions, große Migrationen, komplexe Systemfehler",
                    RecommendedModel = "Gemini Neon",
                    EffortLevel = "Extra (XHigh)",
                    QuotaImpactHu = "Sehr hoher Verbrauch",
                    QuotaTier = "max",
                    CliCommand = "agy --model gemini-4-neon-xhigh",
                    TipHu = "Nur gezielt einsetzen: langsamer und verbraucht 5h- & Wochenlimit schnell."
                }
            ];
        }

        return DocsSyncService.BuildEffortGuide();
    }

    public static List<PlanInfo> BuildLocalizedPlans(List<PlanInfo> cachedPlans, string lang)
    {
        var l = NormalizeLanguage(lang);
        if (l == LangHu) return cachedPlans;

        bool hasByok = cachedPlans.Any(p => p.HighlightsHu.Any(h => h.Contains("BYOK", StringComparison.OrdinalIgnoreCase)));
        bool hasOverage = cachedPlans.Any(p => p.HighlightsHu.Any(h => h.Contains("túllépés", StringComparison.OrdinalIgnoreCase)));
        string mo = T(l, "pricing.per_month");

        if (l == LangEn)
        {
            var proHighlights = new List<string>
            {
                "Gemini Neon, Carbon, Helium, Hydrogen + Orchestrator",
                "Claude Opus 5.5 and Sonnet 5.5 (paid, non-trial)",
                hasOverage ? "Optional Google One AI Credit overage" : "AI Credit support"
            };
            if (hasByok) proHighlights.Add("Bring your own Gemini API key (BYOK)");

            return
            [
                new()
                {
                    Name = "Free",
                    PriceUsd = $"$0 {mo}",
                    QuotaCycleHu = "Weekly reset",
                    HighlightsHu =
                    [
                        "Base quota for Gemini Helium and Hydrogen",
                        "Unlimited Tab completion, App / CLI / IDE extensions"
                    ]
                },
                new()
                {
                    Name = "Google AI Plus",
                    PriceUsd = $"$4.99 {mo}",
                    QuotaCycleHu = "Weekly reset",
                    HighlightsHu =
                    [
                        "Larger weekly allowance at entry tier",
                        "Gemini Helium & Hydrogen + Google One storage"
                    ]
                },
                new()
                {
                    Name = "Google AI Pro",
                    PriceUsd = $"$19.99 {mo}",
                    QuotaCycleHu = "5-hour + weekly cap",
                    HighlightsHu = proHighlights,
                    IsHighlighted = true
                },
                new()
                {
                    Name = "Google AI Ultra (5×)",
                    PriceUsd = $"$99.99 {mo}",
                    QuotaCycleHu = "5-hour + high weekly cap",
                    HighlightsHu =
                    [
                        "~5× quota allowance compared to Pro",
                        "Full access to all Gemini and partner models"
                    ]
                },
                new()
                {
                    Name = "Google AI Ultra (20×)",
                    PriceUsd = $"$199.99 {mo}",
                    QuotaCycleHu = "5-hour + max weekly cap",
                    HighlightsHu =
                    [
                        "~20× quota allowance for intensive all-day agent work",
                        "Priority capacity and AI Credit overage"
                    ]
                }
            ];
        }

        // German
        var proHighlightsDe = new List<string>
        {
            "Gemini Neon, Carbon, Helium, Hydrogen + Orchestrator",
            "Claude Opus 5.5 und Sonnet 5.5 (bezahlt, kein Trial)",
            hasOverage ? "Optionale Google One AI-Credit-Übernutzung" : "AI-Credit-Unterstützung"
        };
        if (hasByok) proHighlightsDe.Add("Eigener Gemini-API-Key (BYOK)");

        return
        [
            new()
            {
                Name = "Free",
                PriceUsd = $"$0 {mo}",
                QuotaCycleHu = "Wöchentlicher Reset",
                HighlightsHu =
                [
                    "Basiskontingent für Gemini Helium und Hydrogen",
                    "Unbegrenzte Tab-Vervollständigung, App / CLI / IDE"
                ]
            },
            new()
            {
                Name = "Google AI Plus",
                PriceUsd = $"$4.99 {mo}",
                QuotaCycleHu = "Wöchentlicher Reset",
                HighlightsHu =
                [
                    "Größeres Wochenkontingent zum Einstieg",
                    "Gemini Helium & Hydrogen + Google One Speicher"
                ]
            },
            new()
            {
                Name = "Google AI Pro",
                PriceUsd = $"$19.99 {mo}",
                QuotaCycleHu = "5-Std.- + Wochenlimit",
                HighlightsHu = proHighlightsDe,
                IsHighlighted = true
            },
            new()
            {
                Name = "Google AI Ultra (5×)",
                PriceUsd = $"$99.99 {mo}",
                QuotaCycleHu = "5-Std.- + hohes Wochenlimit",
                HighlightsHu =
                [
                    "~5× Kontingent im Vergleich zu Pro",
                    "Voller Zugriff auf alle Gemini- und Partnermodelle"
                ]
            },
            new()
            {
                Name = "Google AI Ultra (20×)",
                PriceUsd = $"$199.99 {mo}",
                QuotaCycleHu = "5-Std.- + maximales Wochenlimit",
                HighlightsHu =
                [
                    "~20× Kontingent für ganztägige Agent-Workflows",
                    "Bevorzugte Kapazität und AI-Credit-Übernutzung"
                ]
            }
        ];
    }
}
