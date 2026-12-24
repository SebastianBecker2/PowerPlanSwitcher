namespace RuleManagement.Dto;

public interface IRuleDto
{
    public Guid SchemeGuid { get; set; }

    public bool ActivationCommandEnabled { get; set; }
    public string ActivationCommandPath { get; set; }
    public string ActivationCommandArguments { get; set; }

    public bool DeactivationCommandEnabled { get; set; }
    public string DeactivationCommandPath { get; set; }
    public string DeactivationCommandArguments { get; set; }

    public string GetDescription();
}
