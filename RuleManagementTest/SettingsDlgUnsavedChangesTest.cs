namespace RuleManagementTest;

using System.Drawing;
using PowerPlanSwitcher;
using RuleManagement;
using RuleManagement.Dto;

[TestClass]
public sealed class SettingsDlgUnsavedChangesTest
{
    [TestMethod]
    public void RuleListsEqual_SameRules_ReturnsTrue()
    {
        var schemeGuid = Guid.NewGuid();
        IRuleDto[] left =
        [
            new ProcessRuleDto
            {
                Pattern = @"C:\app.exe",
                Type = ComparisonType.Exact,
                SchemeGuid = schemeGuid,
            },
        ];
        IRuleDto[] right =
        [
            new ProcessRuleDto
            {
                Pattern = @"C:\app.exe",
                Type = ComparisonType.Exact,
                SchemeGuid = schemeGuid,
            },
        ];

        Assert.IsTrue(SettingsDlg.RuleListsEqual(left, right));
    }

    [TestMethod]
    public void RuleListsEqual_ProcessPatternDifferingOnlyByCase_ReturnsTrue()
    {
        var schemeGuid = Guid.NewGuid();
        IRuleDto[] left =
        [
            new ProcessRuleDto
            {
                Pattern = @"C:\Games\HandBrake.exe",
                Type = ComparisonType.Exact,
                SchemeGuid = schemeGuid,
            },
        ];
        IRuleDto[] right =
        [
            new ProcessRuleDto
            {
                Pattern = @"c:\games\handbrake.exe",
                Type = ComparisonType.Exact,
                SchemeGuid = schemeGuid,
            },
        ];

        Assert.IsTrue(SettingsDlg.RuleListsEqual(left, right));
    }

    [TestMethod]
    public void RuleListsEqual_DifferentProcessPattern_ReturnsFalse()
    {
        var schemeGuid = Guid.NewGuid();
        IRuleDto[] left =
        [
            new ProcessRuleDto
            {
                Pattern = @"C:\Games\HandBrake.exe",
                Type = ComparisonType.Exact,
                SchemeGuid = schemeGuid,
            },
        ];
        IRuleDto[] right =
        [
            new ProcessRuleDto
            {
                Pattern = @"C:\Games\Affinity.exe",
                Type = ComparisonType.Exact,
                SchemeGuid = schemeGuid,
            },
        ];

        Assert.IsFalse(SettingsDlg.RuleListsEqual(left, right));
    }

    [TestMethod]
    public void RuleListsEqual_CommandPathDifferingOnlyByCase_ReturnsTrue()
    {
        var schemeGuid = Guid.NewGuid();
        IRuleDto[] left =
        [
            new ProcessRuleDto
            {
                Pattern = @"C:\app.exe",
                Type = ComparisonType.Exact,
                SchemeGuid = schemeGuid,
                ActivationCommandEnabled = true,
                ActivationCommandPath = @"C:\Tools\FanControl.exe",
            },
        ];
        IRuleDto[] right =
        [
            new ProcessRuleDto
            {
                Pattern = @"C:\app.exe",
                Type = ComparisonType.Exact,
                SchemeGuid = schemeGuid,
                ActivationCommandEnabled = true,
                ActivationCommandPath = @"c:\tools\fancontrol.exe",
            },
        ];

        Assert.IsTrue(SettingsDlg.RuleListsEqual(left, right));
    }

    [TestMethod]
    public void RuleListsEqual_EditedRule_ReturnsFalse()
    {
        var schemeGuid = Guid.NewGuid();
        IRuleDto[] saved =
        [
            new IdleRuleDto
            {
                IdleTimeThreshold = TimeSpan.FromMinutes(5),
                SchemeGuid = schemeGuid,
            },
        ];
        IRuleDto[] current =
        [
            new IdleRuleDto
            {
                IdleTimeThreshold = TimeSpan.FromMinutes(10),
                SchemeGuid = schemeGuid,
            },
        ];

        Assert.IsFalse(SettingsDlg.RuleListsEqual(current, saved));
    }

    [TestMethod]
    public void RuleListsEqual_ChangedCommandFields_ReturnsFalse()
    {
        var schemeGuid = Guid.NewGuid();
        IRuleDto[] saved =
        [
            new ProcessRuleDto
            {
                Pattern = @"C:\app.exe",
                Type = ComparisonType.Exact,
                SchemeGuid = schemeGuid,
            },
        ];
        IRuleDto[] current =
        [
            new ProcessRuleDto
            {
                Pattern = @"C:\app.exe",
                Type = ComparisonType.Exact,
                SchemeGuid = schemeGuid,
                ActivationCommandEnabled = true,
                ActivationCommandPath = @"C:\Tools\FanControl.exe",
                ActivationCommandArguments = "-c GAMING.json",
            },
        ];

        Assert.IsFalse(SettingsDlg.RuleListsEqual(current, saved));
    }

    [TestMethod]
    public void RuleListsEqual_ReorderedRules_ReturnsFalse()
    {
        var first = new ShutdownRuleDto { SchemeGuid = Guid.NewGuid() };
        var second = new StartupRuleDto { SchemeGuid = Guid.NewGuid() };

        Assert.IsFalse(SettingsDlg.RuleListsEqual([first, second], [second, first]));
    }

    [TestMethod]
    public void SchemeIconsEqual_BothMissing_ReturnsTrue()
    {
        Assert.IsTrue(SettingsDlg.SchemeIconsEqual(null, null));
    }

    [TestMethod]
    public void SchemeIconsEqual_DifferentImages_ReturnsFalse()
    {
        using var left = new Bitmap(32, 32);
        using var right = new Bitmap(32, 32);
        left.SetPixel(0, 0, Color.Red);
        right.SetPixel(0, 0, Color.Blue);

        Assert.IsFalse(SettingsDlg.SchemeIconsEqual(left, right));
    }

    [TestMethod]
    public void SchemeIconsEqual_SameImage_ReturnsTrue()
    {
        using var left = new Bitmap(32, 32);
        using var right = new Bitmap(32, 32);
        left.SetPixel(4, 4, Color.Green);
        right.SetPixel(4, 4, Color.Green);

        Assert.IsTrue(SettingsDlg.SchemeIconsEqual(left, right));
    }
}
