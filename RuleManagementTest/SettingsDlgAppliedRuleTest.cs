namespace RuleManagementTest;

using System.Drawing;
using System.Reflection;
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

    [STATestMethod]
    public void AppliedCell_EditedRule_IsHatchedAndDropsLiveStatus()
    {
        var first = new TestRule(new TestRuleDto { SchemeGuid = Guid.NewGuid() });
        var second = new TestRule(new TestRuleDto { SchemeGuid = Guid.NewGuid() });
        var manager = new RuleManager(null!);
        manager.SetRules([first, second]);
        first.TriggerCount = 1;

        using var dialog = new TestDialog(manager);
        var grid = dialog.ShowRules();
        Assert.IsTrue(IsAppliedDotVisible(grid, 0));
        Assert.IsFalse(IsAppliedCellHatched(grid, 0));
        Assert.IsFalse(IsAppliedCellHatched(grid, 1));

        ReplaceWithDraftRow(grid, 0, first.Dto);

        Assert.IsNull(grid.Rows[0].Cells["DgcApplied"].Value);
        Assert.IsTrue(IsAppliedCellHatched(grid, 0));
        Assert.IsFalse(IsAppliedCellHatched(grid, 1));
        Assert.IsFalse(IsAppliedDotVisible(grid, 1));
    }

    [STATestMethod]
    public void AppliedCell_NewRule_IsHatched()
    {
        var live = new TestRule(new TestRuleDto { SchemeGuid = Guid.NewGuid() });
        var manager = new RuleManager(null!);
        manager.SetRules([live]);

        using var dialog = new TestDialog(manager);
        var grid = dialog.ShowRules();
        Assert.IsFalse(IsAppliedCellHatched(grid, 0));

        var draft = new TestRuleDto { SchemeGuid = Guid.NewGuid() };
        _ = grid.Rows.Add(CreateDraftRow(draft));

        Assert.AreEqual(2, grid.Rows.Count);
        Assert.IsFalse(IsAppliedCellHatched(grid, 0));
        Assert.IsTrue(IsAppliedCellHatched(grid, 1));
        Assert.IsNull(grid.Rows[1].Cells["DgcApplied"].Value);
    }

    private static void ReplaceWithDraftRow(
        DataGridView grid,
        int index,
        IRuleDto dto)
    {
        grid.Rows.RemoveAt(index);
        grid.Rows.Insert(index, CreateDraftRow(dto));
        grid.Rows[index].Selected = true;
    }

    private static DataGridViewRow CreateDraftRow(IRuleDto dto)
    {
        var method = typeof(SettingsDlg).GetMethod(
            "RuleDtoToRow",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(method);
        return (DataGridViewRow)method.Invoke(null, [dto])!;
    }

    private static bool IsAppliedCellHatched(DataGridView grid, int rowIndex)
    {
        using var bitmap = DrawGrid(grid);
        var cell = grid.GetCellDisplayRectangle(
            grid.Columns["DgcApplied"]!.Index, rowIndex, true);
        Assert.IsGreaterThan(4, cell.Width);
        Assert.IsGreaterThan(4, cell.Height);

        var interior = Rectangle.Inflate(cell, -3, -3);
        var background = MostCommonColor(bitmap, interior);
        var corner = Math.Max(3, Math.Min(interior.Width, interior.Height) / 4);
        var corners = new[]
        {
            new Rectangle(interior.Left, interior.Top, corner, corner),
            new Rectangle(interior.Right - corner, interior.Top, corner, corner),
            new Rectangle(interior.Left, interior.Bottom - corner, corner, corner),
            new Rectangle(interior.Right - corner, interior.Bottom - corner, corner, corner),
        };

        var inkedCorners = 0;
        foreach (var area in corners)
        {
            if (HasNonBackgroundPixel(bitmap, area, background))
            {
                inkedCorners++;
            }
        }

        return inkedCorners >= 3;
    }

    private static bool IsAppliedDotVisible(DataGridView grid, int rowIndex)
    {
        using var bitmap = DrawGrid(grid);
        var cell = grid.GetCellDisplayRectangle(
            grid.Columns["DgcApplied"]!.Index, rowIndex, true);
        var interior = Rectangle.Inflate(cell, -3, -3);
        var background = MostCommonColor(bitmap, interior);
        var center = bitmap.GetPixel(
            interior.Left + (interior.Width / 2),
            interior.Top + (interior.Height / 2));
        return center.ToArgb() != background.ToArgb();
    }

    private static Bitmap DrawGrid(DataGridView grid)
    {
        grid.ClearSelection();
        grid.Refresh();
        var bitmap = new Bitmap(Math.Max(grid.Width, 1), Math.Max(grid.Height, 1));
        grid.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
        return bitmap;
    }

    private static bool HasNonBackgroundPixel(
        Bitmap bitmap,
        Rectangle area,
        Color background)
    {
        for (var y = area.Top; y < area.Bottom; y++)
        {
            for (var x = area.Left; x < area.Right; x++)
            {
                if (bitmap.GetPixel(x, y).ToArgb() != background.ToArgb())
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static Color MostCommonColor(Bitmap bitmap, Rectangle area)
    {
        var counts = new Dictionary<int, int>();
        for (var y = area.Top; y < area.Bottom; y++)
        {
            for (var x = area.Left; x < area.Right; x++)
            {
                var argb = bitmap.GetPixel(x, y).ToArgb();
                counts[argb] = counts.GetValueOrDefault(argb) + 1;
            }
        }

        return Color.FromArgb(counts.MaxBy(pair => pair.Value).Key);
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

        public DataGridView ShowRules()
        {
            _ = Handle;
            Show();
            var tabs = (TabControl)Controls.Find("TacSettingsCategories", true).Single();
            tabs.SelectedTab = (TabPage)Controls.Find("TapRules", true).Single();
            Refresh();
            Application.DoEvents();
            return (DataGridView)Controls.Find("DgvRules", true).Single();
        }
    }
}
