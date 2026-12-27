namespace RuleManagementTest;

using System.Windows.Forms;
using PowerPlanSwitcher;
using RuleManagement;
using RuleManagement.Dto;

[TestClass]
[DoNotParallelize]
public sealed class SettingsDlgAppliedRuleTest
{
    [STATestMethod]
    public void AppliedIndicator_FollowsLiveRuleEvenWhenOtherCountsDoNotChange()
    {
        var scheme = Guid.NewGuid();
        var first = new TestRule(new TestRuleDto { SchemeGuid = scheme });
        var second = new TestRule(new TestRuleDto { SchemeGuid = scheme });
        var manager = new RuleManager(null!);
        manager.SetRules([first, second]);
        second.TriggerCount = 1;
        second.TriggerCount = 2;
        first.TriggerCount = 1;

        using var dialog = new TestDialog(manager);
        var grid = dialog.LoadRules();
        Assert.IsTrue(grid.Columns.Contains("DgcApplied"));
        var applied = grid.Columns["DgcApplied"]!;
        Assert.IsTrue(applied.ReadOnly);
        Assert.AreEqual(DataGridViewColumnSortMode.NotSortable, applied.SortMode);

        void AssertApplied(int? expectedRow)
        {
            for (var i = 0; i < grid.Rows.Count; i++)
            {
                Assert.AreEqual(i == expectedRow ? applied.HeaderText : null,
                    grid.Rows[i].Cells[applied.Index].Value);
            }
        }

        AssertApplied(0);
        first.TriggerCount = 0;
        AssertApplied(1);
        Assert.AreEqual(2, grid.Rows[1].Cells["DgcTriggerCount"].Value);
        second.TriggerCount = 0;
        AssertApplied(null);
        first.TriggerCount = 1;
        AssertApplied(0);
    }

    [STATestMethod]
    public void AppliedIndicator_FollowsSavedPriorityWithoutATriggerChange()
    {
        var first = new TestRule(new TestRuleDto { SchemeGuid = Guid.NewGuid() });
        var second = new TestRule(new TestRuleDto { SchemeGuid = Guid.NewGuid() });
        var manager = new RuleManager(null!);
        manager.SetRules([first, second]);
        first.TriggerCount = 1;
        second.TriggerCount = 1;

        using var dialog = new TestDialog(manager);
        var grid = dialog.LoadRules();
        var row = grid.Rows[1];
        grid.Rows.Remove(row);
        grid.Rows.Insert(0, row);

        // A pending move must not change the applied rule until it is saved.
        Assert.IsNull(grid.Rows[0].Cells["DgcApplied"].Value);
        Assert.IsNotNull(grid.Rows[1].Cells["DgcApplied"].Value);

        manager.SetRules(new IRuleDto[] { second.Dto, first.Dto });
        Assert.IsNotNull(grid.Rows[0].Cells["DgcApplied"].Value);
        Assert.IsNull(grid.Rows[1].Cells["DgcApplied"].Value);
    }

    private sealed class TestDialog(RuleManager manager)
        : SettingsDlg(manager, () => throw new NotSupportedException())
    {
        public DataGridView LoadRules()
        {
            _ = Handle;
            OnLoad(EventArgs.Empty);
            return (DataGridView)Controls.Find("DgvRules", true).Single();
        }
    }
}
