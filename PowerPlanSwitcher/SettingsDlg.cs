namespace PowerPlanSwitcher;

using System.Data;
using System.Drawing.Drawing2D;
using Autofac;
using Newtonsoft.Json;
using PowerManagement;
using Properties;
using RuleManagement;
using RuleManagement.Dto;
using RuleManagement.Rules;
using Serilog;

public partial class SettingsDlg : Form
{
    private sealed class RuleWrapper(IRuleDto dto, int triggerCount = 0)
    {
        public IRuleDto Dto { get; set; } = dto;
        public int TriggerCount { get; set; } = triggerCount;
        public IRule? LiveRule { get; init; }

        public RuleWrapper(IRule rule) : this(rule.Dto, rule.TriggerCount) => LiveRule = rule;
    }

    private readonly List<IRule> triggerSubscribedRules = [];

    private readonly List<(Guid guid, string name)> powerSchemes =
        [.. PowerSchemeOrder.Apply(
            PowerManager.Api.GetPowerSchemes()
                .Where(scheme => !string.IsNullOrWhiteSpace(scheme.name))
                .Select(scheme => (guid: scheme.guid, name: scheme.name!)),
            scheme => scheme.guid,
            guid => PowerSchemeSettings.GetSetting(guid)?.Order)];

    private readonly DpiImageScaler dpiImageScaler;

    private Font? selectorMenuFont;
    private Color? selectorMenuTextColor;
    private bool rebuildingSelectorPreview;
    private PowerSchemeSelectorDlg? selectorPreview;

    public IEnumerable<IRuleDto> RuleDto => [.. Rules.Select(r => r.Dto)];
    public bool RestartRequired { get; private set; }
    private IEnumerable<RuleWrapper> Rules { get; init; }

    private RuleManager RuleManager { get; init; }
    private Func<HotkeySelectionDlg> HotkeySelectionDlgFactory { get; init; }

    public SettingsDlg(RuleManager ruleManager, Func<HotkeySelectionDlg> hotkeySelectionDlgFactory)
    {
        RuleManager = ruleManager;
        HotkeySelectionDlgFactory = hotkeySelectionDlgFactory;

        Rules = ruleManager.GetRules().Select(r => new RuleWrapper(r));

        InitializeComponent();
        ApplyLocalization();
        dpiImageScaler = new DpiImageScaler(this);
        dpiImageScaler.OverrideSource(BtnAddPowerRule, Resources.add);
        dpiImageScaler.OverrideSource(BtnEditPowerRule, Resources.pencil);
        dpiImageScaler.OverrideSource(BtnOpenPowerPlanSettings, Resources.control_panel);
        dpiImageScaler.OverrideSource(BtnAscentPowerRule, Resources.arrow_up);
        dpiImageScaler.OverrideSource(BtnDescentPowerRule, Resources.arrow_down);
        dpiImageScaler.OverrideSource(BtnAscentPowerScheme, Resources.arrow_up);
        dpiImageScaler.OverrideSource(BtnDescentPowerScheme, Resources.arrow_down);
        dpiImageScaler.OverrideSource(BtnDeletePowerRule, Resources.delete);
        dpiImageScaler.OverrideSource(BtnSetIcon, Resources.picture);
        dpiImageScaler.OverrideSource(BtnRemoveIcon, Resources.delete);
        dpiImageScaler.OverrideSource(BtnSetHotkey, Resources.keyboard);
        dpiImageScaler.OverrideSource(BtnRemoveHotkey, Resources.keyboard_delete);
        dpiImageScaler.OverrideSource(BtnSetCycleHotkey, Resources.keyboard);
        dpiImageScaler.OverrideSource(BtnRemoveCycleHotkey, Resources.keyboard_delete);
        TacSettingsCategories.SelectedIndexChanged +=
            TacSettingsCategories_SelectedIndexChanged;
        Size = Settings.Default.SettingsDlgSize;
        InitializeSelectorMenu();
        RestoreSelectedTab();

        TipHints.SetToolTip(PibLoggingInfo, Strings.SettingsDlg_LoggingHint);

        TipHints.SetToolTip(
            PibRulesOrderInfo,
            Strings.SettingsDlg_RulesOrderHint);
    }

    private void ApplyLocalization()
    {
        // Form title
        Text = Strings.SettingsDlg_Title;

        // Tab pages
        TapPowerSchemes.Text = Strings.SettingsDlg_TabPowerSchemes;
        TapRules.Text = Strings.SettingsDlg_TabRules;
        TapOtherSettings.Text = Strings.SettingsDlg_TabOtherSettings;

        // OK / Cancel
        BtnOk.Text = Strings.Common_OK;
        BtnCancel.Text = Strings.Common_Cancel;

        // Power schemes DataGridView columns
        DgcVisible.HeaderText = Strings.SettingsDlg_DgcVisible;
        DgcIcon.HeaderText = Strings.SettingsDlg_DgcIcon;
        DgcName.HeaderText = Strings.SettingsDlg_DgcName;
        DgcHotkey.HeaderText = Strings.SettingsDlg_DgcHotkey;

        // Rules DataGridView columns
        DgcRulePriority.HeaderText = Strings.SettingsDlg_DgcRulePriority;
        DgcRuleDescription.HeaderText = Strings.SettingsDlg_DgcRuleDescription;
        DgcRuleSchemeIcon.HeaderText = Strings.SettingsDlg_DgcIcon;
        DgcRuleSchemeName.HeaderText = Strings.SettingsDlg_DgcRuleSchemeName;
        DgcTriggerCount.HeaderText = Strings.SettingsDlg_DgcTriggerCount;
        DgcApplied.HeaderText = Strings.SettingsDlg_DgcApplied;

        // Rules tab buttons
        BtnAddPowerRule.Text = Strings.SettingsDlg_BtnAddPowerRule;
        BtnEditPowerRule.Text = Strings.SettingsDlg_BtnEditPowerRule;
        BtnDeletePowerRule.Text = Strings.SettingsDlg_BtnDeletePowerRule;
        BtnAscentPowerRule.Text = Strings.SettingsDlg_BtnAscentPowerRule;
        BtnDescentPowerRule.Text = Strings.SettingsDlg_BtnDescentPowerRule;

        // Rules order hint
        LblRulesOrderHint.Text = Strings.SettingsDlg_LblRulesOrderHint;

        // Power schemes tab buttons
        BtnOpenPowerPlanSettings.Text = Strings.SettingsDlg_BtnOpenPowerPlanSettings;
        BtnSetIcon.Text = Strings.SettingsDlg_BtnSetIcon;
        BtnRemoveIcon.Text = Strings.SettingsDlg_BtnRemoveIcon;
        BtnSetHotkey.Text = Strings.SettingsDlg_BtnSetHotkey;
        BtnRemoveHotkey.Text = Strings.SettingsDlg_BtnRemoveHotkey;
        BtnAscentPowerScheme.Text = Strings.SettingsDlg_BtnAscentPowerScheme;
        BtnDescentPowerScheme.Text = Strings.SettingsDlg_BtnDescentPowerScheme;

        // Other settings tab - group boxes
        groupBox4.Text = Strings.SettingsDlg_GroupHotkeyCycle;
        groupBox5.Text = Strings.SettingsDlg_GroupPlanMenuAppearance;
        groupBox1.Text = Strings.SettingsDlg_GroupColorTheme;
        groupBox3.Text = Strings.SettingsDlg_GroupNotificationLocation;
        groupBox2.Text = Strings.SettingsDlg_GroupLogging;

        // Cycle hotkey group
        RdbCycleAll.Text = Strings.SettingsDlg_RdbCycleAll;
        RdbCycleVisible.Text = Strings.SettingsDlg_RdbCycleVisible;
        BtnSetCycleHotkey.Text = Strings.SettingsDlg_BtnSetCycleHotkey;
        BtnRemoveCycleHotkey.Text = Strings.SettingsDlg_BtnRemoveCycleHotkey;

        BtnSelectorFont.Text = Strings.SettingsDlg_BtnSelectorFont;
        LblSelectorWidth.Text = Strings.SettingsDlg_LblSelectorWidth;
        LblSelectorItemHeight.Text = Strings.SettingsDlg_LblSelectorItemHeight;
        BtnSelectorReset.Text = Strings.SettingsDlg_BtnSelectorReset;
        NudSelectorWidth.AccessibleName = Strings.SettingsDlg_LblSelectorWidth;
        NudSelectorItemHeight.AccessibleName = Strings.SettingsDlg_LblSelectorItemHeight;

        // Logging group
        ChbExtendedLogging.Text = Strings.SettingsDlg_ChbExtendedLogging;
        BtnOpenLogFolder.Text = Strings.SettingsDlg_BtnOpenLogFolder;
        BtnExportLog.Text = Strings.SettingsDlg_BtnExportLog;
        BtnExportSettings.Text = Strings.SettingsDlg_BtnExportSettings;
        BtnImportSettings.Text = Strings.SettingsDlg_BtnImportSettings;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        UnsubscribeFromRuleTriggerChanges();

        if (!RestartRequired)
        {
            Settings.Default.SettingsDlgSize = Size;
            Settings.Default.SettingsDlgSelectedTabIndex =
                TacSettingsCategories.SelectedIndex;
            Settings.Default.Save();
        }

        base.OnFormClosing(e);
    }

    private void RestoreSelectedTab()
    {
        var index = Settings.Default.SettingsDlgSelectedTabIndex;
        if (index < 0 || index >= TacSettingsCategories.TabCount)
        {
            index = 0;
        }

        TacSettingsCategories.SelectedIndex = index;
    }

    protected override void OnLoad(EventArgs e)
    {
        ColorThemeHelper.ApplyToDataGridView(DgvPowerSchemes);
        ColorThemeHelper.ApplyToDataGridView(DgvRules);

        DgvPowerSchemes.Rows.AddRange([.. powerSchemes.Select(SchemeToRow)]);

        UpdatePowerRules();
        SubscribeToRuleTriggerChanges();
        RefreshRuleStatus();

        var cycleHotkey = JsonConvert.DeserializeObject<Hotkey>(
            Settings.Default.CyclePowerSchemeHotkey);
        LblCycleHotkey.Text = cycleHotkey?.ToString() ?? "[ ---------- ]";
        LblCycleHotkey.Tag = cycleHotkey;

        RdbCycleAll.Checked = !Settings.Default.CycleOnlyVisible;
        RdbCycleVisible.Checked = Settings.Default.CycleOnlyVisible;

        // Color theme combo: populate with localized display names,
        // select by enum index so save/load is language independent.
        var themes = ColorThemeHelper.GetColorThemes();
        CmbColorTheme.Items.Clear();
        CmbColorTheme.Items.AddRange(
            [.. themes.Select(ColorThemeHelper.GetDisplayName).Cast<object>()]);
        var selectedTheme = ColorThemeHelper.GetSelectedColorTheme();
        var themeIndex = themes.IndexOf(selectedTheme);
        CmbColorTheme.SelectedIndex = themeIndex >= 0 ? themeIndex : 0;

        // Pop-up window location combo: same approach.
        var locations = PopUpWindowLocationHelper.GetPopUpWindowLocations();
        CmbPopUpWindowGlobal.Items.Clear();
        CmbPopUpWindowGlobal.Items.AddRange(
            [.. locations.Select(PopUpWindowLocationHelper.GetDisplayName).Cast<object>()]);
        var selectedLocation =
            PopUpWindowLocationHelper.GetSelectedPopUpWindowLocation(
                Settings.Default.PopUpWindowLocationGlobal);
        var locationIndex = locations.IndexOf(selectedLocation);
        CmbPopUpWindowGlobal.SelectedIndex = locationIndex >= 0 ? locationIndex : 0;

        ChbExtendedLogging.Checked = Settings.Default.ExtendedLogging;

        DgvRules.SelectionChanged += (_, _) => UpdateRuleSelectionButtons();
        UpdateRuleSelectionButtons();

        DgvPowerSchemes.SelectionChanged += (_, _) => UpdatePowerSchemeSelectionButtons();
        UpdatePowerSchemeSelectionButtons();

        base.OnLoad(e);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        UpdatePlanMenuPreviewVisibility();
    }

    private DataGridViewRow SchemeToRow((Guid guid, string name) scheme)
    {
        var setting = PowerSchemeSettings.GetSetting(scheme.guid);
        static string getHotkeyText(PowerSchemeSettings.Setting? setting)
        {
            if (setting?.Hotkey is null)
            {
                return "[ ---------- ]";
            }
            return setting!.Hotkey.ToString();
        }

        var row = new DataGridViewRow { Tag = scheme.guid, };

        row.Cells.AddRange(
            new DataGridViewCheckBoxCell
            {
                Value = setting is null || setting.Visible,
            },
            new DataGridViewImageCell
            {
                Value = setting?.Icon,
                ImageLayout = DataGridViewImageCellLayout.Zoom,
            },
            new DataGridViewTextBoxCell { Value = scheme.name, },

            new DataGridViewTextBoxCell
            {
                Value = getHotkeyText(setting),
                Tag = setting?.Hotkey
            });

        return row;
    }

    private void TacSettingsCategories_SelectedIndexChanged(
        object? sender,
        EventArgs e)
    {
        UpdatePlanMenuPreviewVisibility();
    }

    private void HandleDlgPowerSchemesVisibleCellClick(
        object sender,
        DataGridViewCellMouseEventArgs e)
    {
        var cell = DgvPowerSchemes.Rows[e.RowIndex].Cells[e.ColumnIndex];
        cell.Value = !(bool)cell.Value;
    }

    private void HandleDgvPowerSchemesCellMouseDown(
        object sender,
        DataGridViewCellMouseEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= DgvPowerSchemes.RowCount)
        {
            return;
        }

        // Handle visible checkbox cell click
        if (e.ColumnIndex == 0)
        {
            HandleDlgPowerSchemesVisibleCellClick(sender, e);
        }
    }

    private void HandleBtnOkClick(object sender, EventArgs e)
    {
        SaveDialogSettings();
        DialogResult = DialogResult.OK;
    }

    private void SaveDialogSettings()
    {
        // Update logging settings immediately to make sure we get all
        // log events from settings changes if it's activated.
        Program.UpdateLogLevelSwitch(ChbExtendedLogging.Checked);

        foreach (DataGridViewRow row in DgvPowerSchemes.Rows)
        {
            var schemeGuid = (Guid)row.Tag!;
            PowerSchemeSettings.SetSetting(schemeGuid,
                new PowerSchemeSettings.Setting
                {
                    Visible = (bool)row.Cells["DgcVisible"].Value,
                    Icon = row.Cells["DgcIcon"].Value is not Image image
                        ? null
                        : IconUtilities.NormalizeForPowerSchemeIcon(image),
                    Hotkey = row.Cells["DgcHotkey"].Tag as Hotkey,
                    Order = row.Index,
                });
        }
        PowerSchemeSettings.SaveSettings();

        RuleManager.SetRules(DgvRules.Rows
            .Cast<DataGridViewRow>()
            .Select(r => (r.Tag as RuleWrapper)!.Dto));

        Settings.Default.CyclePowerSchemeHotkey =
            JsonConvert.SerializeObject(LblCycleHotkey.Tag);
        Settings.Default.CycleOnlyVisible = RdbCycleVisible.Checked;

        // Save color theme by enum name, language independent.
        var themes = ColorThemeHelper.GetColorThemes();
        var themeIndex = CmbColorTheme.SelectedIndex;
        if (themeIndex >= 0 && themeIndex < themes.Count)
        {
            ColorThemeHelper.SetSelectedColorTheme(themes[themeIndex]);
        }

        // Save pop-up window location by enum name, language independent.
        var locations = PopUpWindowLocationHelper.GetPopUpWindowLocations();
        var locationIndex = CmbPopUpWindowGlobal.SelectedIndex;
        if (locationIndex >= 0 && locationIndex < locations.Count)
        {
            PopUpWindowLocationHelper.SetSelectedPopUpWindowLocation(
                locations[locationIndex],
                batteryManagement: false);
        }

        Settings.Default.ExtendedLogging = ChbExtendedLogging.Checked;

        if (selectorMenuFont is not null)
        {
            Settings.Default.SelectorMenuFont =
                SelectorMenuAppearance.ToSetting(selectorMenuFont);
            Settings.Default.SelectorMenuFontColor = selectorMenuTextColor is Color color
                ? SelectorMenuAppearance.ToColorSetting(color)
                : "";
            Settings.Default.SelectorMenuWidth = (int)NudSelectorWidth.Value;
            Settings.Default.SelectorMenuItemHeight =
                (int)NudSelectorItemHeight.Value;
        }

        Settings.Default.Save();
        ColorThemeHelper.ApplyToApplication();
    }

    internal bool HasUnsavedChanges()
    {
        if (PowerSchemesHaveUnsavedChanges()
            || !RuleListsEqual(
                [.. DgvRules.Rows
                    .Cast<DataGridViewRow>()
                    .Select(r => (r.Tag as RuleWrapper)!.Dto)],
                [.. RuleManager.GetRules().Select(r => r.Dto)]))
        {
            return true;
        }

        var savedCycleHotkey = JsonConvert.DeserializeObject<Hotkey>(
            Settings.Default.CyclePowerSchemeHotkey);
        if (!Equals(LblCycleHotkey.Tag as Hotkey, savedCycleHotkey)
            || RdbCycleVisible.Checked != Settings.Default.CycleOnlyVisible
            || ChbExtendedLogging.Checked != Settings.Default.ExtendedLogging)
        {
            return true;
        }

        var themes = ColorThemeHelper.GetColorThemes();
        var savedThemeIndex = themes.IndexOf(
            ColorThemeHelper.GetSelectedColorTheme());
        if (CmbColorTheme.SelectedIndex != (savedThemeIndex >= 0 ? savedThemeIndex : 0))
        {
            return true;
        }

        var locations = PopUpWindowLocationHelper.GetPopUpWindowLocations();
        var savedLocationIndex = locations.IndexOf(
            PopUpWindowLocationHelper.GetSelectedPopUpWindowLocation(
                Settings.Default.PopUpWindowLocationGlobal));
        if (CmbPopUpWindowGlobal.SelectedIndex
            != (savedLocationIndex >= 0 ? savedLocationIndex : 0))
        {
            return true;
        }

        if (selectorMenuFont is null)
        {
            return false;
        }

        using var savedFont = SelectorMenuAppearance.CreateFont(
            Settings.Default.SelectorMenuFont,
            Font);
        var savedColor = SelectorMenuAppearance.ParseTextColor(
            Settings.Default.SelectorMenuFontColor);
        return SelectorMenuAppearance.ToSetting(selectorMenuFont)
                != SelectorMenuAppearance.ToSetting(savedFont)
            || selectorMenuTextColor?.ToArgb() != savedColor?.ToArgb()
            || (int)NudSelectorWidth.Value
                != SelectorMenuAppearance.ClampWidth(
                    Settings.Default.SelectorMenuWidth)
            || (int)NudSelectorItemHeight.Value
                != SelectorMenuAppearance.ClampItemHeight(
                    Settings.Default.SelectorMenuItemHeight);
    }

    private bool PowerSchemesHaveUnsavedChanges()
    {
        var currentGuids = DgvPowerSchemes.Rows
            .Cast<DataGridViewRow>()
            .Select(row => (Guid)row.Tag!);
        var savedGuids = PowerSchemeOrder.Apply(
            powerSchemes,
            scheme => scheme.guid,
            guid => PowerSchemeSettings.GetSetting(guid)?.Order)
            .Select(scheme => scheme.guid);
        if (!currentGuids.SequenceEqual(savedGuids))
        {
            return true;
        }

        foreach (DataGridViewRow row in DgvPowerSchemes.Rows)
        {
            var schemeGuid = (Guid)row.Tag!;
            var setting = PowerSchemeSettings.GetSetting(schemeGuid);
            var savedVisible = setting is null || setting.Visible;
            if ((bool)row.Cells["DgcVisible"].Value != savedVisible
                || !SchemeIconsEqual(
                    row.Cells["DgcIcon"].Value as Image,
                    setting?.Icon)
                || !Equals(
                    row.Cells["DgcHotkey"].Tag as Hotkey,
                    setting?.Hotkey))
            {
                return true;
            }
        }

        return false;
    }

    internal static bool RuleListsEqual(
        IReadOnlyList<IRuleDto> left,
        IReadOnlyList<IRuleDto> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var index = 0; index < left.Count; index++)
        {
            if (left[index].GetType() != right[index].GetType()
                || SerializeRuleDtoForCompare(left[index])
                    != SerializeRuleDtoForCompare(right[index]))
            {
                return false;
            }
        }

        return true;
    }

    private static string SerializeRuleDtoForCompare(IRuleDto dto)
    {
        var clone = (IRuleDto)JsonConvert.DeserializeObject(
            JsonConvert.SerializeObject(dto), dto.GetType())!;

        if (clone is ProcessRuleDto process)
        {
            process.Pattern = (process.Pattern ?? "").ToLowerInvariant();
        }

        clone.ActivationCommandPath =
            (clone.ActivationCommandPath ?? "").ToLowerInvariant();
        clone.DeactivationCommandPath =
            (clone.DeactivationCommandPath ?? "").ToLowerInvariant();
        return JsonConvert.SerializeObject(clone);
    }

    internal static bool SchemeIconsEqual(Image? left, Image? right)
    {
        if (left is null || right is null)
        {
            return left is null && right is null;
        }

        using var leftNormalized = IconUtilities.NormalizeForPowerSchemeIcon(left);
        using var rightNormalized = IconUtilities.NormalizeForPowerSchemeIcon(right);
        using var leftStream = new MemoryStream();
        using var rightStream = new MemoryStream();
        leftNormalized.Save(leftStream, System.Drawing.Imaging.ImageFormat.Png);
        rightNormalized.Save(rightStream, System.Drawing.Imaging.ImageFormat.Png);
        return leftStream.ToArray().AsSpan().SequenceEqual(rightStream.ToArray());
    }

    private static DataGridViewRow RuleDtoToRow(IRuleDto dto) =>
        RuleWrapperToRow(new RuleWrapper(dto));

    private static DataGridViewRow RuleWrapperToRow(RuleWrapper rule)
    {
        var dto = rule.Dto;
        var row = new DataGridViewRow { Tag = rule, };
        var setting = PowerSchemeSettings.GetSetting(dto.SchemeGuid);
        row.Cells.AddRange(
            new DataGridViewTextBoxCell
            {
                Value = 0,
            },
            new DataGridViewTextBoxCell
            {
                Value = dto.GetDescription(),
            },
            new DataGridViewImageCell
            {
                Value = setting?.Icon,
                ImageLayout = DataGridViewImageCellLayout.Zoom,
            },
            new DataGridViewTextBoxCell
            {
                Value =
                    PowerManager.Api.GetPowerSchemeName(
                        dto.SchemeGuid)
                    ?? dto.SchemeGuid.ToString(),
            },
            new DataGridViewTextBoxCell
            {
                Value = rule.TriggerCount,
            },
            new DataGridViewTextBoxCell());

        return row;
    }

    private void SubscribeToRuleTriggerChanges()
    {
        RuleManager.RuleApplicationChanged += RuleStateChanged;
        foreach (var rule in RuleManager.GetRules())
        {
            rule.TriggerChanged += RuleStateChanged;
            triggerSubscribedRules.Add(rule);
        }
    }

    private void UnsubscribeFromRuleTriggerChanges()
    {
        RuleManager.RuleApplicationChanged -= RuleStateChanged;
        foreach (var rule in triggerSubscribedRules)
        {
            rule.TriggerChanged -= RuleStateChanged;
        }

        triggerSubscribedRules.Clear();
    }

    private void RuleStateChanged(object? sender, EventArgs e)
    {
        if (!IsHandleCreated || Disposing || IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            try
            {
                _ = BeginInvoke(RefreshRuleStatus);
            }
            catch (InvalidOperationException) when (!IsHandleCreated || Disposing || IsDisposed)
            {
                // The dialog closed between the handle check and BeginInvoke.
            }
            return;
        }

        RefreshRuleStatus();
    }

    private void RefreshRuleStatus()
    {
        if (Disposing || IsDisposed || triggerSubscribedRules.Count == 0)
        {
            return;
        }

        // Unsaved row order can differ from the order used by the rule manager.
        var applied = RuleManager.AppliedRule;
        foreach (DataGridViewRow row in DgvRules.Rows)
        {
            if (row.Tag is not RuleWrapper { LiveRule: { } rule } wrapper)
            {
                continue;
            }

            var count = rule.TriggerCount;
            if (wrapper.TriggerCount != count)
            {
                wrapper.TriggerCount = count;
                row.Cells[DgcTriggerCount.Index].Value = count;
            }

            var cell = row.Cells[DgcApplied.Index];
            var isApplied = ReferenceEquals(rule, applied);
            if (isApplied != (cell.Value is not null))
            {
                cell.Value = isApplied ? DgcApplied.HeaderText : null;
            }
        }
    }

    private void DgvRules_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.ColumnIndex != DgcApplied.Index || e.RowIndex < 0
            || (e.PaintParts & DataGridViewPaintParts.ContentForeground) == 0
            || e.Graphics is null || e.CellStyle is null)
        {
            return;
        }

        // Draft rows have no live rule, so applied/not-applied would be a lie.
        if (DgvRules.Rows[e.RowIndex].Tag is RuleWrapper { LiveRule: null })
        {
            e.Paint(e.ClipBounds, e.PaintParts & ~DataGridViewPaintParts.ContentForeground);
            PaintUnavailableAppliedCell(e);
            e.Handled = true;
            return;
        }

        if (e.Value is null)
        {
            return;
        }

        // Keep the localized cell value for accessibility and paint only the dot.
        e.Paint(e.ClipBounds, e.PaintParts & ~DataGridViewPaintParts.ContentForeground);
        var selected = (e.State & DataGridViewElementStates.Selected) != 0;
        var color = Application.IsDarkModeEnabled ? Color.LightGreen : Color.Green;
        if (selected || SystemInformation.HighContrast)
        {
            color = selected ? e.CellStyle.SelectionForeColor : e.CellStyle.ForeColor;
        }
        var bounds = e.CellBounds;
        var size = Math.Min(bounds.Width, bounds.Height) / 2;
        using var brush = new SolidBrush(color);
        var smoothing = e.Graphics.SmoothingMode;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.FillEllipse(brush, bounds.X + ((bounds.Width - size) / 2),
            bounds.Y + ((bounds.Height - size) / 2), size, size);
        e.Graphics.SmoothingMode = smoothing;
        e.Handled = true;
    }

    private static void PaintUnavailableAppliedCell(DataGridViewCellPaintingEventArgs e)
    {
        var selected = (e.State & DataGridViewElementStates.Selected) != 0;
        var back = selected ? e.CellStyle!.SelectionBackColor : e.CellStyle!.BackColor;
        Color hatch;
        if (SystemInformation.HighContrast || selected)
        {
            hatch = selected ? e.CellStyle.SelectionForeColor : e.CellStyle.ForeColor;
        }
        else
        {
            hatch = Application.IsDarkModeEnabled
                ? Color.FromArgb(160, 160, 160)
                : Color.FromArgb(140, 140, 140);
        }

        using var brush = new HatchBrush(HatchStyle.ForwardDiagonal, hatch, back);
        e.Graphics!.FillRectangle(brush, Rectangle.Inflate(e.CellBounds, -1, -1));
    }

    private void UpdatePowerRules()
    {
        DgvRules.Rows.AddRange([.. Rules.Select(RuleWrapperToRow)]);
        UpdateRulePriorities();
    }

    private void UpdateRulePriorities()
    {
        for (var index = 0; index < DgvRules.Rows.Count; index++)
        {
            DgvRules.Rows[index].Cells["DgcRulePriority"].Value = index + 1;
        }
    }

    private void HandleBtnAddPowerRuleClick(object sender, EventArgs e)
    {
        using var dlg = new RuleDlg();
        if (dlg.ShowDialog() != DialogResult.OK || dlg.RuleDto is null)
        {
            return;
        }

        _ = DgvRules.Rows.Add(RuleDtoToRow(dlg.RuleDto));
        UpdateRulePriorities();
    }

    private void UpdateRuleSelectionButtons()
    {
        var hasSelection = DgvRules.SelectedRows.Count > 0;
        BtnEditPowerRule.Enabled = hasSelection;
        BtnDeletePowerRule.Enabled = hasSelection;
    }

    private void UpdatePowerSchemeSelectionButtons()
    {
        BtnOpenPowerPlanSettings.Enabled = DgvPowerSchemes.SelectedRows.Count > 0;
    }

    private void HandleBtnOpenPowerPlanSettingsClick(object sender, EventArgs e)
    {
        if (DgvPowerSchemes.SelectedRows.Count == 0)
        {
            _ = MessageBox.Show(
                Strings.SettingsDlg_MsgSelectPowerPlanFirst,
                Strings.SettingsDlg_TitleOpenPowerPlanSettings,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        var schemeGuid = (Guid)DgvPowerSchemes.SelectedRows[0].Tag!;

        if (!PowerSchemeSettingsOpener.IsKnownPowerScheme(schemeGuid))
        {
            _ = MessageBox.Show(
                Strings.SettingsDlg_MsgNotValidPowerPlan,
                Strings.SettingsDlg_TitleOpenPowerPlanSettings,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        if (!PowerSchemeSettingsOpener.TryOpenPowerOptions())
        {
            _ = MessageBox.Show(
                Strings.SettingsDlg_MsgCouldNotOpenSettings,
                Strings.SettingsDlg_TitleOpenPowerPlanSettings,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void HandleBtnEditPowerRuleClick(object sender, EventArgs e)
    {
        if (DgvRules.SelectedRows.Count == 0)
        {
            return;
        }

        var index = DgvRules.SelectedRows[0].Index;
        var rule = DgvRules.SelectedRows[0].Tag as RuleWrapper
            ?? throw new InvalidOperationException(
                "Selected row does not have a valid Rule tag.");

        using var dlg = new RuleDlg
        {
            // Rule editors modify their input in place. Keep draft edits off the live rule.
            RuleDto = (IRuleDto?)JsonConvert.DeserializeObject(
                JsonConvert.SerializeObject(rule.Dto), rule.Dto.GetType()),
        };
        if (dlg.ShowDialog() != DialogResult.OK || dlg.RuleDto is null
            || RuleListsEqual([rule.Dto], [dlg.RuleDto]))
        {
            return;
        }

        DgvRules.Rows.RemoveAt(index);
        DgvRules.Rows.Insert(index, RuleDtoToRow(dlg.RuleDto));
        DgvRules.Rows[index].Selected = true;
        UpdateRulePriorities();
    }

    private void HandleBtnDeletePowerRuleClick(object sender, EventArgs e)
    {
        if (DgvRules.SelectedRows.Count == 0)
        {
            return;
        }

        var index = DgvRules.SelectedRows[0].Index;
        DgvRules.Rows.RemoveAt(index);
        UpdateRulePriorities();
    }

    private void HandleBtnAscentPowerRuleClick(object sender, EventArgs e)
    {
        if (DgvRules.SelectedRows.Count == 0)
        {
            return;
        }

        var row = DgvRules.SelectedRows[0];
        var index = Math.Max(row.Index - 1, 0);
        DgvRules.Rows.Remove(row);
        DgvRules.Rows.Insert(index, row);
        row.Selected = true;
        UpdateRulePriorities();
    }

    private void HandleBtnDescentPowerRuleClick(object sender, EventArgs e)
    {
        if (DgvRules.SelectedRows.Count == 0)
        {
            return;
        }

        var row = DgvRules.SelectedRows[0];
        var index = Math.Min(row.Index + 1, DgvRules.RowCount - 1);
        DgvRules.Rows.Remove(row);
        DgvRules.Rows.Insert(index, row);
        row.Selected = true;
        UpdateRulePriorities();
    }

    private void HandleBtnAscentPowerSchemeClick(object sender, EventArgs e)
    {
        if (DgvPowerSchemes.SelectedRows.Count == 0)
        {
            return;
        }

        var row = DgvPowerSchemes.SelectedRows[0];
        var index = Math.Max(row.Index - 1, 0);
        DgvPowerSchemes.Rows.Remove(row);
        DgvPowerSchemes.Rows.Insert(index, row);
        row.Selected = true;
    }

    private void HandleBtnDescentPowerSchemeClick(object sender, EventArgs e)
    {
        if (DgvPowerSchemes.SelectedRows.Count == 0)
        {
            return;
        }

        var row = DgvPowerSchemes.SelectedRows[0];
        var index = Math.Min(row.Index + 1, DgvPowerSchemes.RowCount - 1);
        DgvPowerSchemes.Rows.Remove(row);
        DgvPowerSchemes.Rows.Insert(index, row);
        row.Selected = true;
    }

    private void BtnRemoveIcon_Click(object sender, EventArgs e)
    {
        if (DgvPowerSchemes.SelectedRows.Count == 0)
        {
            return;
        }

        var row = DgvPowerSchemes.SelectedRows[0];
        row.Cells["DgcIcon"].Value = null;
        var guid = (Guid)row.Tag!;

        foreach (var r in DgvRules.Rows
            .Cast<DataGridViewRow>()
            .Where(r => (r.Tag as RuleWrapper)!.Dto.SchemeGuid == guid))
        {
            r.Cells["DgcRuleSchemeIcon"].Value = null;
        }
    }

    private void BtnSetIcon_Click(object sender, EventArgs e)
    {
        if (DgvPowerSchemes.SelectedRows.Count == 0)
        {
            return;
        }

        using var dlg = new IconSelectionDlg();
        if (dlg.ShowDialog() != DialogResult.OK
            || dlg.SelectedIcon is null)
        {
            return;
        }

        var image = IconUtilities.NormalizeForPowerSchemeIcon(dlg.SelectedIcon);

        var row = DgvPowerSchemes.SelectedRows[0];
        row.Cells["DgcIcon"].Value = image;
        var guid = (Guid)row.Tag!;

        foreach (var r in DgvRules.Rows
            .Cast<DataGridViewRow>()
            .Where(r => (r.Tag as RuleWrapper)!.Dto.SchemeGuid == guid))
        {
            r.Cells["DgcRuleSchemeIcon"].Value = image;
        }
    }

    private void BtnSetHotkey_Click(object sender, EventArgs e)
    {
        if (DgvPowerSchemes.SelectedRows.Count == 0)
        {
            return;
        }
        var row = DgvPowerSchemes.SelectedRows[0];
        var cell = row.Cells["DgcHotkey"];
        var name = row.Cells["DgcName"].Value;

        using var dlg = HotkeySelectionDlgFactory();
        if (dlg.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        if (dlg.Hotkey is null)
        {
            cell.Value = "[ ---------- ]";
            cell.Tag = null;
            return;
        }

        var duplicate = DgvPowerSchemes.Rows
            .Cast<DataGridViewRow>()
            .FirstOrDefault(r =>
                r != row
                && dlg.Hotkey.Equals(r.Cells["DgcHotkey"].Tag));
        if (duplicate is not null)
        {
            var duplicateName = duplicate.Cells["DgcName"].Value;
            if (MessageBox.Show(
                string.Format(
                    Strings.SettingsDlg_MsgHotkeyAlreadyAssignedToPlan,
                    duplicateName,
                    name),
                Strings.SettingsDlg_TitleHotkeyAlreadyInUse,
                MessageBoxButtons.YesNo) == DialogResult.No)
            {
                return;
            }
            var duplicateCell = duplicate.Cells["DgcHotkey"];
            duplicateCell.Value = "[ ---------- ]";
            duplicateCell.Tag = null;
        }
        else if (dlg.Hotkey.Equals(LblCycleHotkey.Tag))
        {
            if (MessageBox.Show(
                string.Format(
                    Strings.SettingsDlg_MsgHotkeyAlreadyAssignedToCycle,
                    name),
                Strings.SettingsDlg_TitleHotkeyAlreadyInUse,
                MessageBoxButtons.YesNo) == DialogResult.No)
            {
                return;
            }
            LblCycleHotkey.Text = "[ ---------- ]";
            LblCycleHotkey.Tag = null;
        }

        cell.Value = dlg.Hotkey.ToString();
        cell.Tag = dlg.Hotkey;
    }

    private void BtnRemoveHotkey_Click(object sender, EventArgs e)
    {
        if (DgvPowerSchemes.SelectedRows.Count == 0)
        {
            return;
        }

        var cell = DgvPowerSchemes.SelectedRows[0].Cells["DgcHotkey"];

        cell.Tag = null;
        cell.Value = "[ ---------- ]";
    }

    private void BtnSetCycleHotkey_Click(object sender, EventArgs e)
    {
        using var dlg = HotkeySelectionDlgFactory();
        if (dlg.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        if (dlg.Hotkey is null)
        {
            LblCycleHotkey.Text = "[ ---------- ]";
            LblCycleHotkey.Tag = null;
            return;
        }

        var duplicate = DgvPowerSchemes.Rows
            .Cast<DataGridViewRow>()
            .FirstOrDefault(r => dlg.Hotkey.Equals(r.Cells["DgcHotkey"].Tag));
        if (duplicate is not null)
        {
            var duplicateName = duplicate.Cells["DgcName"].Value;
            if (MessageBox.Show(
                string.Format(
                    Strings.SettingsDlg_MsgHotkeyRebindToCycle,
                    duplicateName),
                Strings.SettingsDlg_TitleHotkeyAlreadyInUse,
                MessageBoxButtons.YesNo) == DialogResult.No)
            {
                return;
            }
            var duplicateCell = duplicate.Cells["DgcHotkey"];
            duplicateCell.Value = "[ ---------- ]";
            duplicateCell.Tag = null;
        }

        LblCycleHotkey.Tag = dlg.Hotkey;
        LblCycleHotkey.Text = dlg.Hotkey?.ToString() ?? "[ ---------- ]";
    }

    private void BtnRemoveCycleHotkey_Click(object sender, EventArgs e)
    {
        LblCycleHotkey.Text = "[ ---------- ]";
        LblCycleHotkey.Tag = null;
    }

    private void DgvPowerRules_CellContentDoubleClick(
        object sender,
        DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= DgvRules.RowCount)
        {
            return;
        }

        HandleBtnEditPowerRuleClick(sender, e);
    }

    private void PibLoggingInfo_Click(object sender, EventArgs e) =>
        TipHints.Show(
            TipHints.GetToolTip(PibLoggingInfo),
            PibLoggingInfo,
            0,
            PibLoggingInfo.Height,
            3000);

    private void PibRulesOrderInfo_Click(object sender, EventArgs e) =>
        TipHints.Show(
            TipHints.GetToolTip(PibRulesOrderInfo),
            PibRulesOrderInfo,
            0,
            PibRulesOrderInfo.Height,
            3000);

    private void BtnOpenLogFolder_Click(object sender, EventArgs e) =>
        Program.OpenLogPath();

    private void BtnExportLog_Click(object sender, EventArgs e) =>
        Program.ExportLog();

    private void BtnExportSettings_Click(object sender, EventArgs e)
    {
        if (HasUnsavedChanges())
        {
            var saveFirst = MessageBox.Show(
                Strings.SettingsDlg_MsgExportUnsavedChanges,
                Strings.SettingsDlg_TitleExportSettings,
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);
            if (saveFirst == DialogResult.Cancel)
            {
                return;
            }

            if (saveFirst == DialogResult.Yes)
            {
                SaveDialogSettings();
            }
        }

        using var saveAsDlg = new SaveFileDialog
        {
            Title = Strings.SettingsDlg_TitleExportSettings,
            Filter = Strings.SettingsDlg_ExportSettingsFilter,
            FileName = "PowerPlanSwitcher-settings.config",
            DefaultExt = "config",
            AddExtension = true,
            FilterIndex = 1,
        };
        if (saveAsDlg.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            SettingsTransfer.ExportCurrent(saveAsDlg.FileName);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to export settings.");
            _ = MessageBox.Show(
                Strings.SettingsDlg_MsgExportFailed,
                Strings.SettingsDlg_TitleExportSettings,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void BtnImportSettings_Click(object sender, EventArgs e)
    {
        if (MessageBox.Show(
            Strings.SettingsDlg_MsgImportConfirm,
            Strings.SettingsDlg_TitleImportSettings,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            return;
        }

        using var openDlg = new OpenFileDialog
        {
            Title = Strings.SettingsDlg_TitleImportSettings,
            Filter = Strings.SettingsDlg_ImportSettingsFilter,
            DefaultExt = "config",
            CheckFileExists = true,
            FilterIndex = 1,
        };
        if (openDlg.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        if (!SettingsTransfer.IsExportFile(openDlg.FileName))
        {
            _ = MessageBox.Show(
                Strings.SettingsDlg_MsgImportInvalidFile,
                Strings.SettingsDlg_TitleImportSettings,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        try
        {
            SettingsTransfer.ImportCurrent(openDlg.FileName);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to import settings.");
            _ = MessageBox.Show(
                Strings.SettingsDlg_MsgImportFailed,
                Strings.SettingsDlg_TitleImportSettings,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        _ = MessageBox.Show(
            Strings.SettingsDlg_MsgImportRestart,
            Strings.SettingsDlg_TitleImportSettings,
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);

        RestartRequired = true;
        DialogResult = DialogResult.OK;
        Close();
    }

    private void InitializeSelectorMenu()
    {
        selectorMenuFont = SelectorMenuAppearance.CreateFont(
            Settings.Default.SelectorMenuFont,
            Font);
        selectorMenuTextColor = SelectorMenuAppearance.ParseTextColor(
            Settings.Default.SelectorMenuFontColor);
        LblSelectorFont.Text = SelectorMenuAppearance.ToSetting(selectorMenuFont);
        NudSelectorWidth.Value = SelectorMenuAppearance.ClampWidth(
            Settings.Default.SelectorMenuWidth);
        NudSelectorItemHeight.Value = SelectorMenuAppearance.ClampItemHeight(
            Settings.Default.SelectorMenuItemHeight);
    }

    private void BtnSelectorFont_Click(object sender, EventArgs e)
    {
        if (selectorMenuFont is null)
        {
            return;
        }

        var startingColor = selectorMenuTextColor
            ?? SelectorMenuAppearance.ThemeTextColor();
        using var dialog = new FontDialog
        {
            Font = selectorMenuFont,
            Color = startingColor,
            ShowColor = true,
            ShowEffects = true,
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            if (dialog.Color.ToArgb() != startingColor.ToArgb())
            {
                selectorMenuTextColor = dialog.Color;
            }

            ReplaceSelectorMenuFont(new Font(dialog.Font, dialog.Font.Style));
            return;
        }

        RefreshSelectorPreview();
    }

    private void BtnSelectorReset_Click(object sender, EventArgs e)
    {
        rebuildingSelectorPreview = true;
        try
        {
            NudSelectorWidth.Value = SelectorMenuAppearance.DefaultWidth;
            NudSelectorItemHeight.Value = SelectorMenuAppearance.DefaultItemHeight;
        }
        finally
        {
            rebuildingSelectorPreview = false;
        }

        selectorMenuTextColor = null;
        ReplaceSelectorMenuFont(
            new Font(Font.FontFamily, SelectorMenuAppearance.DefaultFontSize));
    }

    private void SelectorMenuSize_ValueChanged(object sender, EventArgs e)
    {
        if (rebuildingSelectorPreview)
        {
            return;
        }

        RefreshSelectorPreview();
    }

    private void ReplaceSelectorMenuFont(Font next)
    {
        var previous = selectorMenuFont;
        selectorMenuFont = next;
        LblSelectorFont.Text = SelectorMenuAppearance.ToSetting(next);
        RefreshSelectorPreview();
        if (!ReferenceEquals(previous, next))
        {
            previous?.Dispose();
        }
    }

    private void UpdatePlanMenuPreviewVisibility()
    {
        if (TacSettingsCategories.SelectedTab == TapOtherSettings)
        {
            ShowSelectorPreview();
            return;
        }

        HideSelectorPreview();
    }

    private void ShowSelectorPreview()
    {
        if (!Visible || selectorMenuFont is null)
        {
            return;
        }

        selectorPreview ??= new PowerSchemeSelectorDlg();
        selectorPreview.ApplyPreview(
            selectorMenuFont,
            selectorMenuTextColor,
            (int)NudSelectorWidth.Value,
            (int)NudSelectorItemHeight.Value);
        if (!selectorPreview.Visible)
        {
            selectorPreview.Show(this);
        }

        selectorPreview.BringToFront();
    }

    private void HideSelectorPreview()
    {
        if (selectorPreview is { Visible: true })
        {
            selectorPreview.Hide();
        }
    }

    private void RefreshSelectorPreview()
    {
        if (selectorPreview is not { Visible: true } || selectorMenuFont is null)
        {
            return;
        }

        selectorPreview.ApplyPreview(
            selectorMenuFont,
            selectorMenuTextColor,
            (int)NudSelectorWidth.Value,
            (int)NudSelectorItemHeight.Value);
    }

    private void DisposeSelectorPreview()
    {
        if (selectorPreview is null)
        {
            return;
        }

        var preview = selectorPreview;
        selectorPreview = null;
        if (!preview.IsDisposed)
        {
            preview.Dispose();
        }
    }

    private void DisposeSelectorMenuFont()
    {
        selectorMenuFont?.Dispose();
        selectorMenuFont = null;
    }
}

