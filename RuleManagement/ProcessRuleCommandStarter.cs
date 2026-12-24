namespace RuleManagement;

using System.Diagnostics;

public sealed class ProcessRuleCommandStarter : IRuleCommandStarter
{
    public void Start(string fileName, string arguments, string? workingDirectory)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        if (!string.IsNullOrWhiteSpace(workingDirectory))
        {
            startInfo.WorkingDirectory = workingDirectory;
        }

        using var process = Process.Start(startInfo);
    }
}
