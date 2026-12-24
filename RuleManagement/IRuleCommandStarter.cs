namespace RuleManagement;

public interface IRuleCommandStarter
{
    void Start(string fileName, string arguments, string? workingDirectory);
}
