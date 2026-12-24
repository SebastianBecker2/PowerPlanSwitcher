namespace RuleManagementTest;

using System.Drawing;
using PowerPlanSwitcher;

[TestClass]
public sealed class SelectorMenuAppearanceTest
{
    [TestMethod]
    public void ClampWidth_OutsideRange_ClampsToLimits()
    {
        Assert.AreEqual(
            SelectorMenuAppearance.MinWidth,
            SelectorMenuAppearance.ClampWidth(SelectorMenuAppearance.MinWidth - 1));
        Assert.AreEqual(
            SelectorMenuAppearance.MaxWidth,
            SelectorMenuAppearance.ClampWidth(5000));
        Assert.AreEqual(
            SelectorMenuAppearance.DefaultWidth,
            SelectorMenuAppearance.ClampWidth(SelectorMenuAppearance.DefaultWidth));
    }

    [TestMethod]
    public void ClampItemHeight_OutsideRange_ClampsToLimits()
    {
        Assert.AreEqual(
            SelectorMenuAppearance.MinItemHeight,
            SelectorMenuAppearance.ClampItemHeight(1));
        Assert.AreEqual(
            SelectorMenuAppearance.MaxItemHeight,
            SelectorMenuAppearance.ClampItemHeight(999));
        Assert.AreEqual(
            SelectorMenuAppearance.DefaultItemHeight,
            SelectorMenuAppearance.ClampItemHeight(
                SelectorMenuAppearance.DefaultItemHeight));
    }

    [TestMethod]
    public void CreateFont_UnknownFamily_UsesPrototypeFamilyAndDefaultSize()
    {
        using var prototype = new Font(
            FontFamily.GenericSansSerif,
            9f,
            FontStyle.Italic);
        using var font = SelectorMenuAppearance.CreateFont(
            "MissingFontXYZ, 14pt",
            prototype);

        Assert.AreEqual(prototype.FontFamily.Name, font.FontFamily.Name);
        Assert.AreEqual(SelectorMenuAppearance.DefaultFontSize, font.SizeInPoints);
        Assert.AreEqual(FontStyle.Regular, font.Style);
    }

    [TestMethod]
    public void CreateFont_BlankString_UsesPrototypeFamilyAndDefaultSize()
    {
        using var prototype = new Font(FontFamily.GenericSansSerif, 9f, FontStyle.Bold);
        using var font = SelectorMenuAppearance.CreateFont(" ", prototype);

        Assert.AreEqual(prototype.FontFamily.Name, font.FontFamily.Name);
        Assert.AreEqual(SelectorMenuAppearance.DefaultFontSize, font.SizeInPoints);
        Assert.AreEqual(FontStyle.Regular, font.Style);
    }

    [TestMethod]
    public void CreateFont_StoredFont_RoundTripsFamilySizeAndStyle()
    {
        using var original = new Font(
            FontFamily.GenericSansSerif,
            16f,
            FontStyle.Bold);
        using var prototype = new Font(FontFamily.GenericMonospace, 9f);
        using var loaded = SelectorMenuAppearance.CreateFont(
            SelectorMenuAppearance.ToSetting(original),
            prototype);

        Assert.AreEqual(original.FontFamily.Name, loaded.FontFamily.Name);
        Assert.AreEqual(original.SizeInPoints, loaded.SizeInPoints);
        Assert.AreEqual(FontStyle.Bold, loaded.Style);
    }

    [TestMethod]
    public void ParseTextColor_BlankOrUnknown_ReturnsNull()
    {
        Assert.IsNull(SelectorMenuAppearance.ParseTextColor(null));
        Assert.IsNull(SelectorMenuAppearance.ParseTextColor(" "));
        Assert.IsNull(SelectorMenuAppearance.ParseTextColor("not-a-color"));
    }

    [TestMethod]
    public void ParseTextColor_StoredColor_RoundTripsArgb()
    {
        var stored = SelectorMenuAppearance.ToColorSetting(Color.FromArgb(20, 40, 80));
        var loaded = SelectorMenuAppearance.ParseTextColor(stored);

        Assert.IsNotNull(loaded);
        Assert.AreEqual(Color.FromArgb(20, 40, 80).ToArgb(), loaded.Value.ToArgb());
    }

    [TestMethod]
    [DataRow(32, 32, 144, 28, 28, 28)]
    [DataRow(96, 96, 432, 84, 84, 84)]
    [DataRow(32, 16, 20, 28, 20, 10)]
    [DataRow(16, 32, 144, 28, 14, 28)]
    [DataRow(32, 32, 324, 50, 32, 32)]
    [DataRow(32, 32, 0, 28, 0, 0)]
    [DataRow(32, 32, 144, 0, 0, 0)]
    public void FitIcon_FitsAvailableSpaceWithoutStretchingOrEnlarging(
        int width, int height, int availableWidth, int availableHeight,
        int expectedWidth, int expectedHeight)
    {
        var size = SelectorMenuAppearance.FitIcon(
            new Size(width, height),
            new Size(availableWidth, availableHeight));

        Assert.AreEqual(new Size(expectedWidth, expectedHeight), size);
    }

    [TestMethod]
    public void FitMenuWindow_ContentFits_ReturnsContent()
    {
        var content = new Size(360, 150);
        var fitted = SelectorMenuAppearance.FitMenuWindow(
            content,
            new Size(1920, 1000),
            verticalBar: 17,
            horizontalBar: 17);

        Assert.AreEqual(content, fitted);
    }

    [TestMethod]
    public void FitMenuWindow_TallerThanAvailable_CapsHeightAndReservesVerticalBar()
    {
        var fitted = SelectorMenuAppearance.FitMenuWindow(
            new Size(360, 1500),
            new Size(1920, 1000),
            verticalBar: 17,
            horizontalBar: 17);

        Assert.AreEqual(new Size(377, 1000), fitted);
    }

    [TestMethod]
    public void FitMenuWindow_WiderThanAvailable_CapsWidthAndReservesHorizontalBar()
    {
        var fitted = SelectorMenuAppearance.FitMenuWindow(
            new Size(1400, 150),
            new Size(1200, 1000),
            verticalBar: 17,
            horizontalBar: 17);

        Assert.AreEqual(new Size(1200, 167), fitted);
    }

    [TestMethod]
    public void FitMenuWindow_VerticalBarAlsoExceedsWidth_UsesAvailableSize()
    {
        var available = new Size(1200, 1000);
        var fitted = SelectorMenuAppearance.FitMenuWindow(
            new Size(1190, 1500),
            available,
            verticalBar: 17,
            horizontalBar: 17);

        Assert.AreEqual(available, fitted);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("not-a-location")]
    public void GetSelectedLocation_BlankOrUnknown_ReturnsTaskbar(string? stored)
    {
        Assert.AreEqual(
            SelectorMenuLocation.Taskbar,
            SelectorMenuAppearance.GetSelectedLocation(stored));
    }

    [TestMethod]
    [DataRow("Taskbar")]
    [DataRow("TopLeft")]
    [DataRow("TopRight")]
    [DataRow("BottomLeft")]
    [DataRow("BottomRight")]
    public void GetSelectedLocation_StoredName_ReturnsLocation(string stored)
    {
        Assert.AreEqual(
            stored,
            SelectorMenuAppearance.GetSelectedLocation(stored).ToString());
    }

    [TestMethod]
    public void GetPosition_TaskbarBottom_PlacesWindowAboveTaskbarAtRight()
    {
        var position = SelectorMenuAppearance.GetPosition(
            new Size(360, 150),
            SelectorMenuLocation.Taskbar,
            new Rectangle(0, 1040, 1920, 40),
            TaskbarPosition.Bottom,
            new Rectangle(0, 0, 1920, 1040));

        Assert.AreEqual(new Point(1560, 890), position);
    }

    [TestMethod]
    [DataRow("TopLeft", 0, 0)]
    [DataRow("TopRight", 1560, 0)]
    [DataRow("BottomLeft", 0, 890)]
    [DataRow("BottomRight", 1560, 890)]
    public void GetPosition_Corner_PlacesWindowInWorkArea(
        string location,
        int expectedX,
        int expectedY)
    {
        var position = SelectorMenuAppearance.GetPosition(
            new Size(360, 150),
            SelectorMenuAppearance.GetSelectedLocation(location),
            new Rectangle(0, 1040, 1920, 40),
            TaskbarPosition.Bottom,
            new Rectangle(0, 0, 1920, 1040));

        Assert.AreEqual(new Point(expectedX, expectedY), position);
    }

    [TestMethod]
    public void GetPosition_CornerWithEmptyWorkArea_FallsBackToTaskbar()
    {
        var position = SelectorMenuAppearance.GetPosition(
            new Size(360, 150),
            SelectorMenuLocation.TopLeft,
            new Rectangle(0, 1040, 1920, 40),
            TaskbarPosition.Bottom,
            Rectangle.Empty);

        Assert.AreEqual(new Point(1560, 890), position);
    }
}
