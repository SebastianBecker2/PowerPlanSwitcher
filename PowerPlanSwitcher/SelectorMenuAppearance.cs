namespace PowerPlanSwitcher;

using System.ComponentModel;

internal enum SelectorMenuLocation
{
    Taskbar,
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight,
}

internal static class SelectorMenuAppearance
{
    public const int DefaultWidth = 360;
    public const int DefaultItemHeight = 50;
    public const float DefaultFontSize = 12f;
    public const SelectorMenuLocation DefaultLocation = SelectorMenuLocation.Taskbar;

    public const int MinWidth = 180;
    public const int MaxWidth = 1200;
    public const int MinItemHeight = 28;
    public const int MaxItemHeight = 240;

    public static int ClampWidth(int width) =>
        Math.Clamp(width, MinWidth, MaxWidth);

    public static int ClampItemHeight(int height) =>
        Math.Clamp(height, MinItemHeight, MaxItemHeight);

    public static Font CreateFont(string? stored, Font prototype)
    {
        if (!string.IsNullOrWhiteSpace(stored))
        {
            try
            {
                var converter = new FontConverter();
                if (converter.ConvertFromInvariantString(stored) is Font font)
                {
                    // An unknown family is substituted instead of throwing.
                    if (font.SizeInPoints > 0
                        && font.FontFamily.Name.Equals(
                            font.OriginalFontName,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        return font;
                    }

                    font.Dispose();
                }
            }
            catch (Exception ex) when (
                ex is ArgumentException or FormatException or NotSupportedException)
            {
            }
        }

        return new Font(
            prototype.FontFamily.Name,
            DefaultFontSize,
            FontStyle.Regular,
            GraphicsUnit.Point);
    }

    public static string ToSetting(Font font) =>
        new FontConverter().ConvertToInvariantString(font) ?? "";

    public static Color? ParseTextColor(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return null;
        }

        try
        {
            if (new ColorConverter().ConvertFromInvariantString(stored) is Color color
                && !color.IsEmpty)
            {
                return color;
            }
        }
        catch (Exception ex) when (
            ex is ArgumentException or FormatException or NotSupportedException)
        {
        }

        return null;
    }

    public static string ToColorSetting(Color color) =>
        new ColorConverter().ConvertToInvariantString(color) ?? "";

    public static Color ThemeTextColor() =>
        ColorThemeHelper.GetActiveColorTheme() == ColorTheme.Light
            ? Color.Black
            : Color.White;

    internal static Size FitIcon(Size icon, Size available)
    {
        if (icon.Width <= 0 || icon.Height <= 0
            || available.Width <= 0 || available.Height <= 0)
        {
            return Size.Empty;
        }

        if (icon.Width <= available.Width && icon.Height <= available.Height)
        {
            return icon;
        }

        var scale = Math.Min(
            (double)available.Width / icon.Width,
            (double)available.Height / icon.Height);
        return new Size(
            Math.Max(1, (int)Math.Round(icon.Width * scale)),
            Math.Max(1, (int)Math.Round(icon.Height * scale)));
    }

    public static IList<SelectorMenuLocation> GetLocations() =>
    [
        SelectorMenuLocation.Taskbar,
        SelectorMenuLocation.TopLeft,
        SelectorMenuLocation.TopRight,
        SelectorMenuLocation.BottomLeft,
        SelectorMenuLocation.BottomRight,
    ];

    public static string GetLocationDisplayName(SelectorMenuLocation location) =>
        location switch
        {
            SelectorMenuLocation.Taskbar => Strings.SelectorLocation_Taskbar,
            SelectorMenuLocation.TopLeft => Strings.SelectorLocation_TopLeft,
            SelectorMenuLocation.TopRight => Strings.SelectorLocation_TopRight,
            SelectorMenuLocation.BottomLeft => Strings.SelectorLocation_BottomLeft,
            SelectorMenuLocation.BottomRight => Strings.SelectorLocation_BottomRight,
            _ => location.ToString(),
        };

    public static SelectorMenuLocation GetSelectedLocation(string? settingsValue)
    {
        if (string.IsNullOrWhiteSpace(settingsValue))
        {
            return DefaultLocation;
        }

        if (Enum.TryParse<SelectorMenuLocation>(settingsValue, ignoreCase: true, out var location)
            && Enum.IsDefined(location))
        {
            return location;
        }

        return DefaultLocation;
    }

    public static Point GetPosition(
        Size windowSize,
        SelectorMenuLocation location,
        Rectangle taskbarBounds,
        TaskbarPosition taskbarPosition,
        Rectangle workArea)
    {
        if (location != SelectorMenuLocation.Taskbar && !workArea.IsEmpty)
        {
            var left = location is SelectorMenuLocation.TopLeft
                or SelectorMenuLocation.BottomLeft;
            var top = location is SelectorMenuLocation.TopLeft
                or SelectorMenuLocation.TopRight;
            return new Point(
                left ? workArea.Left : workArea.Right - windowSize.Width,
                top ? workArea.Top : workArea.Bottom - windowSize.Height);
        }

        var bounds = taskbarBounds;
        switch (taskbarPosition)
        {
            case TaskbarPosition.Left:
                bounds.Location += bounds.Size;
                return new Point(bounds.X, bounds.Y - windowSize.Height);

            case TaskbarPosition.Top:
                bounds.Location += bounds.Size;
                return new Point(bounds.X - windowSize.Width, bounds.Y);

            case TaskbarPosition.Right:
                bounds.Location -= windowSize;
                return new Point(bounds.X, bounds.Y + bounds.Height);

            case TaskbarPosition.Bottom:
                bounds.Location -= windowSize;
                return new Point(bounds.X + bounds.Width, bounds.Y);

            case TaskbarPosition.Unknown:
            default:
                return new Point(0, 0);
        }
    }

    internal static Size FitMenuWindow(
        Size content,
        Size available,
        int verticalBar,
        int horizontalBar)
    {
        if (content.Width <= available.Width && content.Height <= available.Height)
        {
            return content;
        }

        var needsVertical = content.Height > available.Height;
        var needsHorizontal = content.Width > available.Width;
        if (needsVertical && content.Width + verticalBar > available.Width)
        {
            needsHorizontal = true;
        }

        if (needsHorizontal && content.Height + horizontalBar > available.Height)
        {
            needsVertical = true;
        }

        if (needsVertical && needsHorizontal)
        {
            return available;
        }

        if (needsVertical)
        {
            return new Size(content.Width + verticalBar, available.Height);
        }

        return new Size(available.Width, content.Height + horizontalBar);
    }
}
