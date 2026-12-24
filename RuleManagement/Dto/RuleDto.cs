namespace RuleManagement.Dto;

public abstract class RuleDto
{
    public Guid SchemeGuid { get; set; }

    public bool ActivationCommandEnabled { get; set; }
    public string ActivationCommandPath { get; set; } = "";
    public string ActivationCommandArguments { get; set; } = "";

    public bool DeactivationCommandEnabled { get; set; }
    public string DeactivationCommandPath { get; set; } = "";
    public string DeactivationCommandArguments { get; set; } = "";

    public abstract string GetDescription();
}
