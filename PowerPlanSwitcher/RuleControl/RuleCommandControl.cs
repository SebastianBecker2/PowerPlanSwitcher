namespace PowerPlanSwitcher.RuleControl;

using RuleManagement.Dto;

public partial class RuleCommandControl : UserControl
{
    public RuleCommandControl()
    {
        InitializeComponent();
        ApplyLocalization();
        UpdateEnabledState();
    }

    public void LoadFrom(IRuleDto dto)
    {
        ChbEnableActivation.Checked = dto.ActivationCommandEnabled;
        TxtActivationPath.Text = dto.ActivationCommandPath ?? "";
        TxtActivationArguments.Text = dto.ActivationCommandArguments ?? "";
        ChbEnableDeactivation.Checked = dto.DeactivationCommandEnabled;
        TxtDeactivationPath.Text = dto.DeactivationCommandPath ?? "";
        TxtDeactivationArguments.Text = dto.DeactivationCommandArguments ?? "";
        UpdateEnabledState();
    }

    public void SaveTo(IRuleDto dto)
    {
        dto.ActivationCommandEnabled = ChbEnableActivation.Checked;
        dto.ActivationCommandPath = TxtActivationPath.Text.Trim();
        dto.ActivationCommandArguments = TxtActivationArguments.Text;
        dto.DeactivationCommandEnabled = ChbEnableDeactivation.Checked;
        dto.DeactivationCommandPath = TxtDeactivationPath.Text.Trim();
        dto.DeactivationCommandArguments = TxtDeactivationArguments.Text;
    }

    public bool TryValidate(out string errorMessage)
    {
        if (ChbEnableActivation.Checked
            && string.IsNullOrWhiteSpace(TxtActivationPath.Text))
        {
            errorMessage = Strings.RuleDlg_MsgActivationCommandPathRequired;
            return false;
        }

        if (ChbEnableDeactivation.Checked
            && string.IsNullOrWhiteSpace(TxtDeactivationPath.Text))
        {
            errorMessage = Strings.RuleDlg_MsgDeactivationCommandPathRequired;
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }

    public IReadOnlyList<string> GetMissingCommandPaths()
    {
        var missing = new List<string>();
        AddMissingPath(
            missing,
            ChbEnableActivation.Checked,
            TxtActivationPath.Text);
        AddMissingPath(
            missing,
            ChbEnableDeactivation.Checked,
            TxtDeactivationPath.Text);
        return missing;
    }

    private static void AddMissingPath(
        List<string> missing,
        bool enabled,
        string path)
    {
        if (!enabled || string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var expandedPath = Environment.ExpandEnvironmentVariables(
            path.Trim().Trim('"'));
        if (!File.Exists(expandedPath))
        {
            missing.Add(path.Trim());
        }
    }

    private void ApplyLocalization()
    {
        GrpActivation.Text = Strings.RuleCommandControl_GrpActivation;
        GrpDeactivation.Text = Strings.RuleCommandControl_GrpDeactivation;
        ChbEnableActivation.Text = Strings.RuleCommandControl_ChbEnable;
        ChbEnableDeactivation.Text = Strings.RuleCommandControl_ChbEnable;
        LblActivationPath.Text = Strings.RuleCommandControl_LblExecutable;
        LblDeactivationPath.Text = Strings.RuleCommandControl_LblExecutable;
        LblActivationArguments.Text = Strings.RuleCommandControl_LblArguments;
        LblDeactivationArguments.Text = Strings.RuleCommandControl_LblArguments;
        BtnBrowseActivation.Text = Strings.RuleCommandControl_BtnBrowse;
        BtnBrowseDeactivation.Text = Strings.RuleCommandControl_BtnBrowse;
    }

    private void UpdateEnabledState()
    {
        SetCommandEnabled(
            ChbEnableActivation.Checked,
            TxtActivationPath,
            BtnBrowseActivation,
            TxtActivationArguments);
        SetCommandEnabled(
            ChbEnableDeactivation.Checked,
            TxtDeactivationPath,
            BtnBrowseDeactivation,
            TxtDeactivationArguments);
    }

    private static void SetCommandEnabled(
        bool enabled,
        TextBox path,
        Button browse,
        TextBox arguments)
    {
        path.Enabled = enabled;
        browse.Enabled = enabled;
        arguments.Enabled = enabled;
    }

    private void ChbEnableActivation_CheckedChanged(object sender, EventArgs e) =>
        UpdateEnabledState();

    private void ChbEnableDeactivation_CheckedChanged(object sender, EventArgs e) =>
        UpdateEnabledState();

    private void BtnBrowseActivation_Click(object sender, EventArgs e) =>
        BrowseForExecutable(TxtActivationPath);

    private void BtnBrowseDeactivation_Click(object sender, EventArgs e) =>
        BrowseForExecutable(TxtDeactivationPath);

    private static void BrowseForExecutable(TextBox target)
    {
        using var dlg = new OpenFileDialog
        {
            Filter = Strings.RuleCommandControl_BrowseFilter,
            CheckFileExists = true,
            Multiselect = false,
        };

        if (!string.IsNullOrWhiteSpace(target.Text))
        {
            var expandedPath = Environment.ExpandEnvironmentVariables(
                target.Text.Trim().Trim('"'));
            try
            {
                dlg.InitialDirectory = Path.GetDirectoryName(expandedPath);
                dlg.FileName = Path.GetFileName(expandedPath);
            }
            catch (ArgumentException)
            {
                // Keep the dialog defaults when the current path is invalid.
            }
        }

        if (dlg.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        target.Text = dlg.FileName;
    }
}
