namespace RuleManagementTest;

using Newtonsoft.Json;
using RuleManagement.Dto;

[TestClass]
public sealed class RuleCommandDtoTest
{
    [TestMethod]
    public void ProcessRuleDto_CommandFields_RoundTripThroughJson()
    {
        var dto = new ProcessRuleDto
        {
            Pattern = @"C:\Games\game.exe",
            Type = RuleManagement.ComparisonType.Exact,
            SchemeGuid = Guid.NewGuid(),
            ActivationCommandEnabled = true,
            ActivationCommandPath = @"C:\Program Files (x86)\FanControl\FanControl.exe",
            ActivationCommandArguments = "-c GAMING.json",
            DeactivationCommandEnabled = true,
            DeactivationCommandPath = @"C:\Program Files (x86)\FanControl\FanControl.exe",
            DeactivationCommandArguments = "-c NORMAL.json",
        };

        var json = JsonConvert.SerializeObject(
            dto,
            new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.Objects });
        var restored = JsonConvert.DeserializeObject<ProcessRuleDto>(json);

        Assert.IsNotNull(restored);
        Assert.AreEqual(dto.ActivationCommandEnabled, restored.ActivationCommandEnabled);
        Assert.AreEqual(dto.ActivationCommandPath, restored.ActivationCommandPath);
        Assert.AreEqual(dto.ActivationCommandArguments, restored.ActivationCommandArguments);
        Assert.AreEqual(dto.DeactivationCommandEnabled, restored.DeactivationCommandEnabled);
        Assert.AreEqual(dto.DeactivationCommandPath, restored.DeactivationCommandPath);
        Assert.AreEqual(dto.DeactivationCommandArguments, restored.DeactivationCommandArguments);
    }

    [TestMethod]
    public void ProcessRuleDto_LegacyJsonWithoutCommandFields_UsesDisabledDefaults()
    {
        const string json =
            """
            {
              "Pattern": "C:\\Games\\game.exe",
              "Type": 0,
              "SchemeGuid": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"
            }
            """;

        var dto = JsonConvert.DeserializeObject<ProcessRuleDto>(json);

        Assert.IsNotNull(dto);
        Assert.IsFalse(dto.ActivationCommandEnabled);
        Assert.AreEqual("", dto.ActivationCommandPath);
        Assert.AreEqual("", dto.ActivationCommandArguments);
        Assert.IsFalse(dto.DeactivationCommandEnabled);
        Assert.AreEqual("", dto.DeactivationCommandPath);
        Assert.AreEqual("", dto.DeactivationCommandArguments);
    }
}
