namespace PowerPlanSwitcher;

using System.Configuration;
using System.Xml.Linq;
using Properties;

internal static class SettingsTransfer
{
    internal const string SettingsSectionName =
        "PowerPlanSwitcher.Properties.Settings";

    internal static string GetUserConfigPath() =>
        ConfigurationManager.OpenExeConfiguration(
            ConfigurationUserLevel.PerUserRoamingAndLocal).FilePath;

    internal static bool IsExportFile(string path)
    {
        try
        {
            var document = XDocument.Load(path);
            return document.Root?
                .Element("userSettings")?
                .Element(SettingsSectionName) is not null;
        }
        catch (Exception ex) when (
            ex is IOException
            or UnauthorizedAccessException
            or System.Xml.XmlException)
        {
            return false;
        }
    }

    internal static void ExportCurrent(string destinationPath)
    {
        Settings.Default.Save();
        CopyExport(GetUserConfigPath(), destinationPath);
    }

    internal static void CopyExport(string sourcePath, string destinationPath)
    {
        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException(
                "The current settings file was not found.",
                sourcePath);
        }

        var sourceFullPath = Path.GetFullPath(sourcePath);
        var destinationFullPath = Path.GetFullPath(destinationPath);
        if (string.Equals(
            sourceFullPath,
            destinationFullPath,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The export destination is the current settings file.");
        }

        var destinationDirectory = Path.GetDirectoryName(destinationFullPath);
        if (!string.IsNullOrEmpty(destinationDirectory))
        {
            _ = Directory.CreateDirectory(destinationDirectory);
        }

        File.Copy(sourceFullPath, destinationFullPath, overwrite: true);
    }

    internal static void ImportCurrent(string sourcePath)
    {
        var destinationPath = GetUserConfigPath();
        ImportFile(sourcePath, destinationPath);

        try
        {
            Settings.Default.Reload();
            Settings.Default.UpgradeRequired = false;
            Settings.Default.Save();
        }
        catch
        {
            RestoreBackup(destinationPath);
            throw;
        }
    }

    internal static void ImportFile(string sourcePath, string destinationPath)
    {
        if (!IsExportFile(sourcePath))
        {
            throw new InvalidDataException(
                "The selected file is not a PowerPlanSwitcher settings export.");
        }

        var sourceFullPath = Path.GetFullPath(sourcePath);
        var destinationFullPath = Path.GetFullPath(destinationPath);
        if (string.Equals(
            sourceFullPath,
            destinationFullPath,
            StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var destinationDirectory = Path.GetDirectoryName(destinationFullPath)
            ?? throw new InvalidOperationException(
                "The settings destination path is invalid.");
        _ = Directory.CreateDirectory(destinationDirectory);

        var backupPath = destinationFullPath + ".bak";
        var hadDestination = File.Exists(destinationFullPath);
        if (hadDestination)
        {
            File.Copy(destinationFullPath, backupPath, overwrite: true);
        }

        try
        {
            File.Copy(sourceFullPath, destinationFullPath, overwrite: true);
        }
        catch
        {
            if (hadDestination && File.Exists(backupPath))
            {
                File.Copy(backupPath, destinationFullPath, overwrite: true);
            }

            throw;
        }
    }

    private static void RestoreBackup(string destinationPath)
    {
        var backupPath = destinationPath + ".bak";
        if (!File.Exists(backupPath))
        {
            return;
        }

        File.Copy(backupPath, destinationPath, overwrite: true);
        Settings.Default.Reload();
    }
}
