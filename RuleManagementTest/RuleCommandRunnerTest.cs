namespace RuleManagementTest;

using FakeItEasy;
using PowerManagement;
using RuleManagement;
using RuleManagement.Dto;
using RuleManagement.Events;
using RuleManagement.Rules;
using SystemManagement;

[TestClass]
public sealed class RuleCommandRunnerTest
{
    [TestMethod]
    public void HandleRuleApplicationChanged_PreviousAndCurrentRules_RunsDeactivateThenActivate()
    {
        var starter = new RecordingStarter();
        using var runner = new RuleCommandRunner(starter);
        var previous = CreateRule(
            '1',
            deactivationEnabled: true,
            deactivationPath: @"C:\Tools\FanControl.exe",
            deactivationArguments: "-c NORMAL.json");
        var current = CreateRule(
            '2',
            activationEnabled: true,
            activationPath: @"C:\Tools\FanControl.exe",
            activationArguments: "-c GAMING.json");

        runner.HandleRuleApplicationChanged(
            null,
            new RuleApplicationChangedEventArgs(current, previous));
        runner.WaitForIdle();

        Assert.HasCount(2, starter.Starts);
        Assert.AreEqual(@"C:\Tools\FanControl.exe", starter.Starts[0].FileName);
        Assert.AreEqual("-c NORMAL.json", starter.Starts[0].Arguments);
        Assert.AreEqual(@"C:\Tools\FanControl.exe", starter.Starts[1].FileName);
        Assert.AreEqual("-c GAMING.json", starter.Starts[1].Arguments);
    }

    [TestMethod]
    public void HandleRuleApplicationChanged_DisabledOrEmptyCommands_StartsNothing()
    {
        var starter = new RecordingStarter();
        using var runner = new RuleCommandRunner(starter);
        var previous = CreateRule(
            '1',
            deactivationEnabled: false,
            deactivationPath: @"C:\Tools\FanControl.exe",
            deactivationArguments: "-c NORMAL.json");
        var current = CreateRule(
            '2',
            activationEnabled: true,
            activationPath: "   ",
            activationArguments: "-c GAMING.json");

        runner.HandleRuleApplicationChanged(
            null,
            new RuleApplicationChangedEventArgs(current, previous));
        runner.WaitForIdle();

        Assert.IsEmpty(starter.Starts);
    }

    [TestMethod]
    public void HandleRuleApplicationChanged_StartFailure_DoesNotThrowToCaller()
    {
        var starter = new RecordingStarter
        {
            ThrowOnStart = new InvalidOperationException("start failed"),
        };
        using var runner = new RuleCommandRunner(starter);
        var current = CreateRule(
            '1',
            activationEnabled: true,
            activationPath: @"C:\Tools\missing.exe",
            activationArguments: "");

        runner.HandleRuleApplicationChanged(
            null,
            new RuleApplicationChangedEventArgs(current));
        runner.WaitForIdle();

        Assert.HasCount(1, starter.Starts);
        Assert.AreEqual(@"C:\Tools\missing.exe", starter.Starts[0].FileName);
    }

    [TestMethod]
    public void HandleRuleApplicationChanged_NoCurrentRule_RunsOnlyPreviousDeactivation()
    {
        var starter = new RecordingStarter();
        using var runner = new RuleCommandRunner(starter);
        var previous = CreateRule(
            '1',
            deactivationEnabled: true,
            deactivationPath: @"C:\Tools\FanControl.exe",
            deactivationArguments: "-c NORMAL.json");

        runner.HandleRuleApplicationChanged(
            null,
            new RuleApplicationChangedEventArgs(null, previous));
        runner.WaitForIdle();

        var start = Assert.ContainsSingle(starter.Starts);
        Assert.AreEqual(@"C:\Tools\FanControl.exe", start.FileName);
        Assert.AreEqual("-c NORMAL.json", start.Arguments);
    }

    [TestMethod]
    public void HandleRuleApplicationChanged_SameLogicalRule_StartsNothing()
    {
        var starter = new RecordingStarter();
        using var runner = new RuleCommandRunner(starter);
        var previous = new StubRule(new PowerLineRuleDto
        {
            PowerLineStatus = PowerLineStatus.Online,
            SchemeGuid = Guid.NewGuid(),
            ActivationCommandEnabled = true,
            ActivationCommandPath = @"C:\Tools\FanControl.exe",
            ActivationCommandArguments = "-c AC.json",
            DeactivationCommandEnabled = true,
            DeactivationCommandPath = @"C:\Tools\FanControl.exe",
            DeactivationCommandArguments = "-c NORMAL.json",
        });
        var current = new StubRule(new PowerLineRuleDto
        {
            PowerLineStatus = PowerLineStatus.Online,
            SchemeGuid = Guid.NewGuid(),
            ActivationCommandEnabled = true,
            ActivationCommandPath = @"C:\Tools\FanControl.exe",
            ActivationCommandArguments = "-c AC.json",
            DeactivationCommandEnabled = true,
            DeactivationCommandPath = @"C:\Tools\FanControl.exe",
            DeactivationCommandArguments = "-c NORMAL.json",
        });

        runner.HandleRuleApplicationChanged(
            null,
            new RuleApplicationChangedEventArgs(current, previous));
        runner.WaitForIdle();

        Assert.IsEmpty(starter.Starts);
    }

    [TestMethod]
    public void HandleRuleApplicationChanged_DifferentPowerLineStatus_RunsDeactivateThenActivate()
    {
        var starter = new RecordingStarter();
        using var runner = new RuleCommandRunner(starter);
        var previous = new StubRule(new PowerLineRuleDto
        {
            PowerLineStatus = PowerLineStatus.Online,
            SchemeGuid = Guid.NewGuid(),
            DeactivationCommandEnabled = true,
            DeactivationCommandPath = @"C:\Tools\FanControl.exe",
            DeactivationCommandArguments = "-c AC.json",
        });
        var current = new StubRule(new PowerLineRuleDto
        {
            PowerLineStatus = PowerLineStatus.Offline,
            SchemeGuid = Guid.NewGuid(),
            ActivationCommandEnabled = true,
            ActivationCommandPath = @"C:\Tools\FanControl.exe",
            ActivationCommandArguments = "-c BATTERY.json",
        });

        runner.HandleRuleApplicationChanged(
            null,
            new RuleApplicationChangedEventArgs(current, previous));
        runner.WaitForIdle();

        Assert.HasCount(2, starter.Starts);
        Assert.AreEqual("-c AC.json", starter.Starts[0].Arguments);
        Assert.AreEqual("-c BATTERY.json", starter.Starts[1].Arguments);
    }

    [TestMethod]
    public void HandleRuleApplicationChanged_ShutdownRule_StartsCommandBeforeReturning()
    {
        var starter = new RecordingStarter
        {
            StartDelay = TimeSpan.FromMilliseconds(150),
        };
        using var runner = new RuleCommandRunner(starter);
        var shutdown = new ShutdownRule(
            A.Fake<IWindowMessageMonitor>(),
            new ShutdownRuleDto
            {
                SchemeGuid = Guid.NewGuid(),
                ActivationCommandEnabled = true,
                ActivationCommandPath = @"C:\Tools\FanControl.exe",
                ActivationCommandArguments = "-c SHUTDOWN.json",
            });

        runner.HandleRuleApplicationChanged(
            null,
            new RuleApplicationChangedEventArgs(shutdown));

        var start = Assert.ContainsSingle(starter.Starts);
        Assert.AreEqual(@"C:\Tools\FanControl.exe", start.FileName);
        Assert.AreEqual("-c SHUTDOWN.json", start.Arguments);
    }

    [TestMethod]
    [Timeout(5000, CooperativeCancellation = true)]
    public void ProcessRuleCommandStarter_CmdWritesMarkerFile()
    {
        var marker = Path.Combine(
            Path.GetTempPath(),
            $"pps-command-starter-{Guid.NewGuid():N}.txt");
        try
        {
            var starter = new ProcessRuleCommandStarter();
            starter.Start(
                Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                $"/c echo ran> \"{marker}\"",
                Path.GetTempPath());

            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(3);
            while (!File.Exists(marker) && DateTime.UtcNow < deadline)
            {
                Thread.Sleep(25);
            }

            Assert.IsTrue(File.Exists(marker), "The started command should write the marker file.");
        }
        finally
        {
            if (File.Exists(marker))
            {
                File.Delete(marker);
            }
        }
    }

    private static TestRule CreateRule(
        char id,
        bool activationEnabled = false,
        string activationPath = "",
        string activationArguments = "",
        bool deactivationEnabled = false,
        string deactivationPath = "",
        string deactivationArguments = "") =>
        new(new TestRuleDto
        {
            SchemeGuid = Guid.Parse($"{new string(id, 8)}-{new string(id, 4)}-{new string(id, 4)}-{new string(id, 4)}-{new string(id, 12)}"),
            ActivationCommandEnabled = activationEnabled,
            ActivationCommandPath = activationPath,
            ActivationCommandArguments = activationArguments,
            DeactivationCommandEnabled = deactivationEnabled,
            DeactivationCommandPath = deactivationPath,
            DeactivationCommandArguments = deactivationArguments,
        });

    private sealed class RecordingStarter : IRuleCommandStarter
    {
        public List<(string FileName, string Arguments, string? WorkingDirectory)> Starts { get; } = [];
        public Exception? ThrowOnStart { get; set; }
        public TimeSpan StartDelay { get; set; }

        public void Start(string fileName, string arguments, string? workingDirectory)
        {
            if (StartDelay > TimeSpan.Zero)
            {
                Thread.Sleep(StartDelay);
            }

            Starts.Add((fileName, arguments, workingDirectory));
            if (ThrowOnStart is not null)
            {
                throw ThrowOnStart;
            }
        }
    }

    private sealed class StubRule(IRuleDto dto) : IRule
    {
        public int TriggerCount => 1;
        public IRuleDto Dto { get; } = dto;
        public event EventHandler<TriggerChangedEventArgs>? TriggerChanged
        {
            add { }
            remove { }
        }

        public void StartRuling()
        {
        }

        public void StopRuling()
        {
        }
    }
}
