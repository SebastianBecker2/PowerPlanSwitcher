namespace RuleManagementTest;

using System.Xml.Linq;
using PowerPlanSwitcher;

[TestClass]
public sealed class SettingsTransferTest
{
    [TestMethod]
    public void IsExportFile_ValidUserConfig_ReturnsTrue()
    {
        var path = CreateTempPath();
        try
        {
            WriteUserConfig(path, upgradeRequired: false, extraSetting: true);

            Assert.IsTrue(SettingsTransfer.IsExportFile(path));
        }
        finally
        {
            DeleteIfExists(path);
        }
    }

    [TestMethod]
    public void IsExportFile_OlderUserConfigWithoutNewSettings_ReturnsTrue()
    {
        var path = CreateTempPath();
        try
        {
            WriteUserConfig(path, upgradeRequired: false, extraSetting: false);

            Assert.IsTrue(SettingsTransfer.IsExportFile(path));
        }
        finally
        {
            DeleteIfExists(path);
        }
    }

    [TestMethod]
    public void IsExportFile_MissingSettingsSection_ReturnsFalse()
    {
        var path = CreateTempPath();
        try
        {
            File.WriteAllText(path, "<configuration />");

            Assert.IsFalse(SettingsTransfer.IsExportFile(path));
        }
        finally
        {
            DeleteIfExists(path);
        }
    }

    [TestMethod]
    public void IsExportFile_InvalidXml_ReturnsFalse()
    {
        var path = CreateTempPath();
        try
        {
            File.WriteAllText(path, "not xml");

            Assert.IsFalse(SettingsTransfer.IsExportFile(path));
        }
        finally
        {
            DeleteIfExists(path);
        }
    }

    [TestMethod]
    public void CopyExport_CopiesCurrentSettingsFile()
    {
        var sourcePath = CreateTempPath();
        var destinationPath = CreateTempPath();
        try
        {
            WriteUserConfig(sourcePath, upgradeRequired: false, extraSetting: true);

            SettingsTransfer.CopyExport(sourcePath, destinationPath);

            Assert.AreEqual(
                File.ReadAllText(sourcePath),
                File.ReadAllText(destinationPath));
        }
        finally
        {
            DeleteIfExists(sourcePath);
            DeleteIfExists(destinationPath);
        }
    }

    [TestMethod]
    public void ImportFile_ReplacesDestinationWithExport()
    {
        var sourcePath = CreateTempPath();
        var destinationPath = CreateTempPath();
        try
        {
            WriteUserConfig(sourcePath, upgradeRequired: true, extraSetting: false);
            WriteUserConfig(destinationPath, upgradeRequired: false, extraSetting: true);

            SettingsTransfer.ImportFile(sourcePath, destinationPath);

            Assert.AreEqual(
                File.ReadAllText(sourcePath),
                File.ReadAllText(destinationPath));
            Assert.IsTrue(File.Exists(destinationPath + ".bak"));
        }
        finally
        {
            DeleteIfExists(sourcePath);
            DeleteIfExists(destinationPath);
            DeleteIfExists(destinationPath + ".bak");
        }
    }

    [TestMethod]
    public void ImportFile_InvalidSource_LeavesDestinationUnchanged()
    {
        var sourcePath = CreateTempPath();
        var destinationPath = CreateTempPath();
        try
        {
            File.WriteAllText(sourcePath, "<configuration />");
            WriteUserConfig(destinationPath, upgradeRequired: false, extraSetting: true);
            var original = File.ReadAllText(destinationPath);

            _ = Assert.ThrowsExactly<InvalidDataException>(
                () => SettingsTransfer.ImportFile(sourcePath, destinationPath));

            Assert.AreEqual(original, File.ReadAllText(destinationPath));
            Assert.IsFalse(File.Exists(destinationPath + ".bak"));
        }
        finally
        {
            DeleteIfExists(sourcePath);
            DeleteIfExists(destinationPath);
            DeleteIfExists(destinationPath + ".bak");
        }
    }

    private static string CreateTempPath() =>
        Path.Combine(
            Path.GetTempPath(),
            $"pps-settings-transfer-{Guid.NewGuid():N}.config");

    private static void WriteUserConfig(
        string path,
        bool upgradeRequired,
        bool extraSetting)
    {
        var settings = new XElement(
            SettingsTransfer.SettingsSectionName,
            new XElement(
                "setting",
                new XAttribute("name", "UpgradeRequired"),
                new XAttribute("serializeAs", "String"),
                new XElement("value", upgradeRequired ? "True" : "False")));

        if (extraSetting)
        {
            settings.Add(
                new XElement(
                    "setting",
                    new XAttribute("name", "ColorTheme"),
                    new XAttribute("serializeAs", "String"),
                    new XElement("value", "Dark")));
        }

        var document = new XDocument(
            new XElement(
                "configuration",
                new XElement("userSettings", settings)));
        document.Save(path);
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
