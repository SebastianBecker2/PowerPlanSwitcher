namespace RuleManagement;

using RuleManagement.Dto;
using RuleManagement.Events;
using RuleManagement.Rules;
using Serilog;

public sealed class RuleCommandRunner : IDisposable
{
    private readonly IRuleCommandStarter starter;
    private readonly object gate = new();
    private Task queue = Task.CompletedTask;
    private bool disposed;

    public RuleCommandRunner()
        : this(new ProcessRuleCommandStarter())
    {
    }

    public RuleCommandRunner(IRuleCommandStarter starter)
    {
        this.starter = starter;
    }

    public void HandleRuleApplicationChanged(
        object? sender,
        RuleApplicationChangedEventArgs e)
    {
        var previousRule = e.PreviousRule;
        var currentRule = e.Rule;

        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            queue = queue.ContinueWith(
                _ => ExecuteTransition(previousRule, currentRule),
                CancellationToken.None,
                TaskContinuationOptions.None,
                TaskScheduler.Default);
        }

        // Windows can end the process as soon as QueryEndSession returns.
        if (currentRule?.Dto is ShutdownRuleDto)
        {
            WaitForIdle();
        }
    }

    public void WaitForIdle()
    {
        Task snapshot;
        lock (gate)
        {
            snapshot = queue;
        }

        snapshot.GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
        }

        try
        {
            WaitForIdle();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed while waiting for rule commands to finish");
        }
    }

    private void ExecuteTransition(IRule? previousRule, IRule? currentRule)
    {
        try
        {
            if (previousRule is not null
                && currentRule is not null
                && IsSameLogicalRule(previousRule.Dto, currentRule.Dto))
            {
                return;
            }

            if (previousRule is not null)
            {
                TryStartCommand(
                    previousRule,
                    previousRule.Dto.DeactivationCommandEnabled,
                    previousRule.Dto.DeactivationCommandPath,
                    previousRule.Dto.DeactivationCommandArguments,
                    "deactivation");
            }

            if (currentRule is not null)
            {
                TryStartCommand(
                    currentRule,
                    currentRule.Dto.ActivationCommandEnabled,
                    currentRule.Dto.ActivationCommandPath,
                    currentRule.Dto.ActivationCommandArguments,
                    "activation");
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Unexpected failure while running rule commands");
        }
    }

    private void TryStartCommand(
        IRule rule,
        bool enabled,
        string? path,
        string? arguments,
        string commandKind)
    {
        if (!enabled || string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var expandedPath = Environment.ExpandEnvironmentVariables(path.Trim().Trim('"'));
        var workingDirectory = GetWorkingDirectory(expandedPath);

        try
        {
            Log.Information(
                "Starting rule {CommandKind} command for {RuleDescription}: {FileName} {Arguments}",
                commandKind,
                rule.Dto.GetDescription(),
                expandedPath,
                arguments ?? string.Empty);

            starter.Start(
                expandedPath,
                arguments ?? string.Empty,
                workingDirectory);
        }
        catch (Exception ex)
        {
            Log.Error(
                ex,
                "Failed to start rule {CommandKind} command for {RuleDescription}: {FileName} {Arguments}",
                commandKind,
                rule.Dto.GetDescription(),
                expandedPath,
                arguments ?? string.Empty);
        }
    }

    private static string? GetWorkingDirectory(string fileName)
    {
        try
        {
            var directory = Path.GetDirectoryName(fileName);
            if (!string.IsNullOrWhiteSpace(directory) && Directory.Exists(directory))
            {
                return directory;
            }
        }
        catch (Exception ex)
        {
            Log.Warning(
                ex,
                "Failed to resolve working directory for rule command {FileName}",
                fileName);
        }

        return null;
    }

    private static bool IsSameLogicalRule(IRuleDto left, IRuleDto right)
    {
        if (left.GetType() != right.GetType())
        {
            return false;
        }

        return left switch
        {
            ProcessRuleDto process when right is ProcessRuleDto other =>
                string.Equals(process.Pattern, other.Pattern, StringComparison.Ordinal)
                && process.Type == other.Type,
            PowerLineRuleDto powerLine when right is PowerLineRuleDto other =>
                powerLine.PowerLineStatus == other.PowerLineStatus,
            IdleRuleDto idle when right is IdleRuleDto other =>
                idle.IdleTimeThreshold == other.IdleTimeThreshold
                && idle.CheckExecutionState == other.CheckExecutionState
                && idle.CheckFullscreenApps == other.CheckFullscreenApps,
            StartupRuleDto => true,
            ShutdownRuleDto => true,
            _ => false,
        };
    }
}
