namespace RuleManagementTest;

using System.Diagnostics;
using System.Reflection;
using System.Threading;
using FakeItEasy;
using Newtonsoft.Json;
using PowerManagement;
using ProcessManagement;
using RuleManagement;
using RuleManagement.Dto;
using RuleManagement.Events;
using RuleManagement.Rules;
using SystemManagement;

[TestClass]
public sealed class RuleManagerTest
{
    private IBatteryMonitor batteryMonitor = null!;
    private IProcessMonitor processMonitor = null!;
    private IWindowMessageMonitor windowMessageMonitor = null!;
    private IIdleMonitor idleMonitor = null!;
    private RuleFactory ruleFactory = null!;
    private IPowerManager powerManager = null!;
    private ISystemManager systemManager = null!;

    [TestInitialize]
    public void Setup()
    {
        batteryMonitor = A.Fake<IBatteryMonitor>();
        processMonitor = A.Fake<IProcessMonitor>();
        windowMessageMonitor = A.Fake<IWindowMessageMonitor>();
        idleMonitor = A.Fake<IIdleMonitor>();
        powerManager = A.Fake<IPowerManager>();
        systemManager = A.Fake<ISystemManager>();

        ruleFactory = new RuleFactory(
            batteryMonitor,
            processMonitor,
            idleMonitor,
            windowMessageMonitor,
            powerManager,
            systemManager);
    }

    [TestMethod]
    public void SettingRules_WithStartupRule_AppliesStartupRuleImmediately()
    {
        var manager = new RuleManager(ruleFactory);

        var startup = new StartupRule(new StartupRuleDto { SchemeGuid = Guid.NewGuid() });

        IRule? applied = null;
        manager.RuleApplicationChanged += (_, e) => applied = e.Rule;

        manager.SetRules([startup]);

        Assert.AreEqual(startup, applied);
        Assert.AreEqual(startup, manager.AppliedRule);
    }

    [TestMethod]
    [Timeout(8000, CooperativeCancellation = true)]
    public void StartupRule_WithDelayAndDuration_StaysAppliedUntilDurationAfterTrigger()
    {
        var manager = new RuleManager(ruleFactory);
        var delay = TimeSpan.FromMilliseconds(300);
        var duration = TimeSpan.FromMilliseconds(400);
        var startup = new StartupRule(new StartupRuleDto
        {
            SchemeGuid = Guid.NewGuid(),
            Delay = delay,
            Duration = duration
        });

        manager.SetRules([startup]);

        Assert.IsNull(manager.AppliedRule, "StartupRule with delay should not be applied before the delay elapses.");
        Assert.AreEqual(0, startup.TriggerCount);

        WaitUntil(
            () => manager.AppliedRule == startup,
            TimeSpan.FromSeconds(3),
            "StartupRule should be applied after the delay elapses.");

        Thread.Sleep(200);
        Assert.AreEqual(
            startup,
            manager.AppliedRule,
            "StartupRule should remain applied after triggering; duration must be counted from trigger time, not from monitoring start.");

        WaitUntil(
            () => manager.AppliedRule is null,
            TimeSpan.FromSeconds(3),
            "StartupRule should stop being applied after duration counted from trigger time.");

        Assert.AreEqual(0, startup.TriggerCount, "StartupRule should be untriggered after duration elapses.");
    }

    [TestMethod]
    public void IdleRule_Activation_AppliesRule()
    {
        var manager = new RuleManager(ruleFactory);

        var dto = new IdleRuleDto
        {
            SchemeGuid = Guid.NewGuid(),
            IdleTimeThreshold = TimeSpan.FromSeconds(10)
        };

        var idleRule = new IdleRule(idleMonitor, powerManager, systemManager, dto);
        idleRule.StartRuling();

        manager.SetRules([idleRule]);

        IRule? applied = null;
        manager.RuleApplicationChanged += (_, e) => applied = e.Rule;

        idleMonitor.IdleTimeChanged += Raise.With(
            new IdleTimeChangedEventArgs(TimeSpan.FromSeconds(20)));

        Assert.AreEqual(idleRule, applied);
        Assert.AreEqual(idleRule, manager.AppliedRule);
    }

    [TestMethod]
    public void FirstTriggeredRuleByOrder_IsApplied_RegardlessOfType()
    {
        var windowMonitor = A.Fake<IWindowMessageMonitor>();

        var idleRule = new IdleRule(
            idleMonitor,
            powerManager,
            systemManager,
            new IdleRuleDto
            {
                SchemeGuid = Guid.NewGuid(),
                IdleTimeThreshold = TimeSpan.FromSeconds(10)
            });

        var shutdownRule = new ShutdownRule(windowMonitor, new ShutdownRuleDto
        {
            SchemeGuid = Guid.NewGuid()
        });

        // Order: shutdown first, then idle
        var manager = new RuleManager(ruleFactory);
        manager.SetRules([shutdownRule, idleRule]);

        List<IRule?> applied = [];
        manager.RuleApplicationChanged += (_, e) => applied.Add(e.Rule);

        // Trigger both, but in "reverse" temporal order
        idleMonitor.IdleTimeChanged += Raise.With(new IdleTimeChangedEventArgs(TimeSpan.FromSeconds(20)));
        windowMonitor.WindowMessageReceived += Raise.With(
            new WindowMessageEventArgs(WindowMessage.QueryEndSession, 0, 0));

        Assert.AreEqual(shutdownRule, manager.AppliedRule, "First by order should win, even if triggered later.");
        Assert.Contains(shutdownRule, applied);
    }

    [TestMethod]
    public void StartupRule_AtTop_AlwaysWinsOverLaterTriggeredRules()
    {
        var startup = new StartupRule(new StartupRuleDto { SchemeGuid = Guid.NewGuid() });

        var process = new ProcessRule(
            processMonitor,
            new ProcessRuleDto
            {
                Pattern = "test.exe",
                Type = ComparisonType.Exact,
                SchemeGuid = Guid.NewGuid()
            });

        var manager = new RuleManager(ruleFactory);
        List<IRule?> applied = [];
        manager.RuleApplicationChanged += (_, e) => applied.Add(e.Rule);

        manager.SetRules([startup, process]);
        manager.StartMonitoring();

        // Trigger process rule
        var proc = A.Fake<IProcess>();
        _ = A.CallTo(() => proc.ExecutablePath).Returns("test.exe");
        processMonitor.ProcessCreated += Raise.With(new ProcessEventArgs(proc));

        Assert.AreEqual(startup, manager.AppliedRule, "StartupRule should win because it is first in the list.");
        Assert.Contains(startup, applied);
    }

    [TestMethod]
    public void RuleDtoVersion1_IsLoadedProperly()
    {
        var migrationPolicy = new MigrationPolicy(
            MigratedPowerRulesToRules: true,
            AcPowerSchemeGuid: CreateGuid('1'),
            BatteryPowerSchemeGuid: CreateGuid('2'),
            MigratedStartupRule: true,
            ActivateInitialPowerScheme: false,
            InitialPowerSchemeGuid: CreateGuid('3'));

        var version1Json = /*lang=json,strict*/ @"
        {
          ""SchemaVersion"": 1,
          ""Rules"": [
            {
              ""$type"": ""RuleManagement.Dto.PowerLineRuleDto, RuleManagement"",
              ""PowerLineStatus"": 0,
              ""SchemeGuid"": ""aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa""
            },
            {
              ""$type"": ""RuleManagement.Dto.ProcessRuleDto, RuleManagement"",
              ""FilePath"": ""testpath"",
              ""Type"": 0,
              ""SchemeGuid"": ""bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb""
            },
            {
              ""$type"": ""RuleManagement.Dto.StartupRuleDto, RuleManagement"",
              ""SchemeGuid"": ""cccccccc-cccc-cccc-cccc-cccccccccccc""
            },
            {
              ""$type"": ""RuleManagement.Dto.ShutdownRuleDto, RuleManagement"",
              ""SchemeGuid"": ""dddddddd-dddd-dddd-dddd-dddddddddddd""
            },
            {
              ""$type"": ""RuleManagement.Dto.IdleRuleDto, RuleManagement"",
              ""IdleTimeThreshold"": ""00:00:10"",
              ""CheckExecutionState"": false,
              ""CheckFullscreenApps"": true,
              ""SchemeGuid"": ""eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee""
            },
            {
              ""$type"": ""RuleManagement.Dto.IdleRuleDto, RuleManagement"",
              ""IdleTimeThreshold"": ""00:00:20"",
              ""SchemeGuid"": ""ffffffff-ffff-ffff-ffff-ffffffffffff""
            }
          ]
        }";

        var manager = new RuleManager(
            ruleFactory,
            version1Json,
            migrationPolicy,
            batteryMonitor);
        var rules = manager.GetRules().ToList();

        Assert.HasCount(6, rules);
        AssertRule(rules[0], new PowerLineRuleDto
        {
            PowerLineStatus = PowerLineStatus.Offline,
            SchemeGuid = CreateGuid('a'),
        });
        AssertRule(rules[1], new ProcessRuleDto
        {
            Pattern = "testpath",
            Type = ComparisonType.StartsWith,
            SchemeGuid = CreateGuid('b'),
        });
        AssertRule(rules[2], new StartupRuleDto
        {
            SchemeGuid = CreateGuid('c'),
        });
        AssertRule(rules[3], new ShutdownRuleDto
        {
            SchemeGuid = CreateGuid('d'),
        });
        AssertRule(rules[4], new IdleRuleDto
        {
            SchemeGuid = CreateGuid('e'),
            CheckExecutionState = false,
            CheckFullscreenApps = true,
            IdleTimeThreshold = TimeSpan.FromSeconds(10),
        });
        AssertRule(rules[5], new IdleRuleDto
        {
            SchemeGuid = CreateGuid('f'),
            CheckExecutionState = false,
            CheckFullscreenApps = false,
            IdleTimeThreshold = TimeSpan.FromSeconds(20),
        });
    }

    [TestMethod]
    public void RuleDtoVersion1_WithMigrationFlagsSet_DoesNotApplyMigrations()
    {
        _ = A.CallTo(() => batteryMonitor.HasSystemBattery).Returns(true);

        var migrationPolicy = new MigrationPolicy(
            MigratedPowerRulesToRules: true,
            AcPowerSchemeGuid: CreateGuid('1'),
            BatteryPowerSchemeGuid: CreateGuid('2'),
            MigratedStartupRule: true,
            ActivateInitialPowerScheme: true,
            InitialPowerSchemeGuid: CreateGuid('3'));

        var version1Json = /*lang=json,strict*/ @"
        {
          ""SchemaVersion"": 1,
          ""Rules"": [
            {
              ""$type"": ""RuleManagement.Dto.ProcessRuleDto, RuleManagement"",
              ""FilePath"": ""testpath"",
              ""Type"": 2,
              ""SchemeGuid"": ""aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa""
            }
          ]
        }";

        var manager = new RuleManager(
            ruleFactory,
            version1Json,
            migrationPolicy,
            batteryMonitor);
        var rules = manager.GetRules().ToList();

        Assert.HasCount(1, rules, "No migration should run when migration flags are already set");
        AssertRule(rules[0], new ProcessRuleDto
        {
            Pattern = "testpath",
            Type = ComparisonType.EndsWith,
            SchemeGuid = CreateGuid('a'),
        });
    }

    [TestMethod]
    public void LegacyJson_GetsMigrated()
    {
        _ = A.CallTo(() => batteryMonitor.HasSystemBattery).Returns(true);

        var migrationPolicy = new MigrationPolicy(
           MigratedPowerRulesToRules: false,
           AcPowerSchemeGuid: CreateGuid('1'),
           BatteryPowerSchemeGuid: CreateGuid('2'),
           MigratedStartupRule: false,
           ActivateInitialPowerScheme: true,
           InitialPowerSchemeGuid: CreateGuid('5'));

        var legacyJson = /*lang=json,strict*/ @"
        [
          {
            ""FilePath"": ""testpath"",
            ""Type"": 2,
            ""SchemeGuid"": ""33333333-3333-3333-3333-333333333333""
          },
          {
            ""FilePath"": ""anotherpathtest"",
            ""Type"": 1,
            ""SchemeGuid"": ""44444444-4444-4444-4444-444444444444""
          }
        ]";

        var manager = new RuleManager(
            ruleFactory,
            legacyJson,
            migrationPolicy,
            batteryMonitor);
        var rules = manager.GetRules().ToList();

        Assert.HasCount(5, rules, "Migration adds 2 PowerLineRules and one StartupRule to the initial 2 ProcessRules");
        AssertRule(rules[0], new ProcessRuleDto
        {
            Pattern = "testpath",
            Type = ComparisonType.EndsWith,
            SchemeGuid = CreateGuid('3'),
        });
        AssertRule(rules[1], new ProcessRuleDto
        {
            Pattern = "anotherpathtest",
            Type = ComparisonType.Exact,
            SchemeGuid = CreateGuid('4'),
        });
        AssertRule(rules[2], new PowerLineRuleDto
        {
            PowerLineStatus = PowerLineStatus.Online,
            SchemeGuid = CreateGuid('1'),
        });
        AssertRule(rules[3], new PowerLineRuleDto
        {
            PowerLineStatus = PowerLineStatus.Offline,
            SchemeGuid = CreateGuid('2'),
        });
        AssertRule(rules[4], new StartupRuleDto
        {
            SchemeGuid = CreateGuid('5'),
        });
    }

    [TestMethod]
    public void RuleDtoVersion0_IsMigratedProperly()
    {
        var migrationPolicy = new MigrationPolicy(
           MigratedPowerRulesToRules: true,
           AcPowerSchemeGuid: CreateGuid('1'),
           BatteryPowerSchemeGuid: CreateGuid('2'),
           MigratedStartupRule: false,
           ActivateInitialPowerScheme: true,
           InitialPowerSchemeGuid: CreateGuid('3'));

        var legacyJson = /*lang=json,strict*/ @"
        [
          {
            ""$type"": ""PowerPlanSwitcher.RuleManagement.Rules.PowerLineRule, PowerPlanSwitcher"",
            ""SchemeGuid"": ""aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"",
            ""PowerLineStatus"": 1
          },
          {
            ""$type"": ""PowerPlanSwitcher.RuleManagement.Rules.ProcessRule, PowerPlanSwitcher"",
            ""SchemeGuid"": ""bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"",
            ""FilePath"": ""asdf"",
            ""Type"": 0
          }
        ]";

        var manager = new RuleManager(
            ruleFactory,
            legacyJson,
            migrationPolicy,
            batteryMonitor);
        var rules = manager.GetRules().ToList();

        Assert.HasCount(3, rules);
        AssertRule(rules[0], new PowerLineRuleDto
        {
            PowerLineStatus = PowerLineStatus.Online,
            SchemeGuid = CreateGuid('a'),
        });
        AssertRule(rules[1], new ProcessRuleDto
        {
            Pattern = "asdf",
            Type = ComparisonType.StartsWith,
            SchemeGuid = CreateGuid('b'),
        });
        AssertRule(rules[2], new StartupRuleDto
        {
            SchemeGuid = CreateGuid('3'),
        });
    }

    [TestMethod]
    public void RuleDtoVersion0_IsLoadedProperly()
    {
        var migrationPolicy = new MigrationPolicy(
           MigratedPowerRulesToRules: true,
           AcPowerSchemeGuid: CreateGuid('1'),
           BatteryPowerSchemeGuid: CreateGuid('2'),
           MigratedStartupRule: true,
           ActivateInitialPowerScheme: false,
           InitialPowerSchemeGuid: CreateGuid('3'));

        var legacyJson = /*lang=json,strict*/ @"
        [
          {
            ""$type"": ""PowerPlanSwitcher.RuleManagement.Rules.PowerLineRule, PowerPlanSwitcher"",
            ""SchemeGuid"": ""aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"",
            ""PowerLineStatus"": 1
          },
          {
            ""$type"": ""PowerPlanSwitcher.RuleManagement.Rules.ProcessRule, PowerPlanSwitcher"",
            ""SchemeGuid"": ""bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"",
            ""FilePath"": ""asdf"",
            ""Type"": 0
          }
        ]";

        var manager = new RuleManager(
            ruleFactory,
            legacyJson,
            migrationPolicy,
            batteryMonitor);
        var rules = manager.GetRules().ToList();

        Assert.HasCount(2, rules);
        AssertRule(rules[0], new PowerLineRuleDto
        {
            PowerLineStatus = PowerLineStatus.Online,
            SchemeGuid = CreateGuid('a'),
        });
        AssertRule(rules[1], new ProcessRuleDto
        {
            Pattern = "asdf",
            Type = ComparisonType.StartsWith,
            SchemeGuid = CreateGuid('b'),
        });
    }

    [TestMethod]
    public void RoundTripSerialization_PreservesJson()
    {
        // Arrange
        var migrationPolicy = new MigrationPolicy(
          MigratedPowerRulesToRules: true,
          AcPowerSchemeGuid: CreateGuid('1'),
          BatteryPowerSchemeGuid: CreateGuid('2'),
          MigratedStartupRule: true,
          ActivateInitialPowerScheme: false,
          InitialPowerSchemeGuid: CreateGuid('3'));

        var originalJson = /*lang=json,strict*/ @"
        {
          ""$type"": ""RuleManagement.RuleManager+RuleContainer, RuleManagement"",
          ""Rules"": [
            {
              ""$type"": ""RuleManagement.Dto.ProcessRuleDto, RuleManagement"",
              ""FilePath"": ""testpath"",
              ""Type"": 0,
              ""SchemeGuid"": ""11111111-1111-1111-1111-111111111111""
            },
            {
              ""$type"": ""RuleManagement.Dto.PowerLineRuleDto, RuleManagement"",
              ""PowerLineStatus"": 1,
              ""SchemeGuid"": ""22222222-2222-2222-2222-222222222222""
            },
                        {
                            ""$type"": ""RuleManagement.Dto.StartupRuleDto, RuleManagement"",
                            ""Delay"": null,
                            ""Duration"": null,
                            ""SchemeGuid"": ""33333333-3333-3333-3333-333333333333""
                        },
            {
              ""$type"": ""RuleManagement.Dto.ShutdownRuleDto, RuleManagement"",
              ""SchemeGuid"": ""44444444-4444-4444-4444-444444444444""
            },
            {
              ""$type"": ""RuleManagement.Dto.IdleRuleDto, RuleManagement"",
              ""IdleTimeThreshold"": ""00:00:10"",
              ""CheckExecutionState"": false,
              ""CheckFullscreenApps"": false,
              ""SchemeGuid"": ""55555555-5555-5555-5555-555555555555""
            }
          ],
          ""SchemaVersion"": 1
        }";

        var manager = new RuleManager(
            ruleFactory,
            originalJson,
            migrationPolicy,
            batteryMonitor);

        string? serializedFromEvent = null;
        manager.RulesUpdated += (s, e) => serializedFromEvent = e.Serialized;

        // Act
        var rules = manager.GetRules();
        manager.SetRules(rules); // triggers RulesUpdated

        var expectedJson = /*lang=json,strict*/ @"
        {
          ""$type"": ""RuleManagement.RuleManager+RuleContainer, RuleManagement"",
          ""Rules"": [
            {
              ""$type"": ""RuleManagement.Dto.ProcessRuleDto, RuleManagement"",
              ""FilePath"": ""testpath"",
              ""Type"": 0,
              ""SchemeGuid"": ""11111111-1111-1111-1111-111111111111"",
              ""ActivationCommandEnabled"": false,
              ""ActivationCommandPath"": """",
              ""ActivationCommandArguments"": """",
              ""DeactivationCommandEnabled"": false,
              ""DeactivationCommandPath"": """",
              ""DeactivationCommandArguments"": """"
            },
            {
              ""$type"": ""RuleManagement.Dto.PowerLineRuleDto, RuleManagement"",
              ""PowerLineStatus"": 1,
              ""SchemeGuid"": ""22222222-2222-2222-2222-222222222222"",
              ""ActivationCommandEnabled"": false,
              ""ActivationCommandPath"": """",
              ""ActivationCommandArguments"": """",
              ""DeactivationCommandEnabled"": false,
              ""DeactivationCommandPath"": """",
              ""DeactivationCommandArguments"": """"
            },
                        {
                            ""$type"": ""RuleManagement.Dto.StartupRuleDto, RuleManagement"",
                            ""Delay"": null,
                            ""Duration"": null,
                            ""SchemeGuid"": ""33333333-3333-3333-3333-333333333333"",
                            ""ActivationCommandEnabled"": false,
                            ""ActivationCommandPath"": """",
                            ""ActivationCommandArguments"": """",
                            ""DeactivationCommandEnabled"": false,
                            ""DeactivationCommandPath"": """",
                            ""DeactivationCommandArguments"": """"
                        },
            {
              ""$type"": ""RuleManagement.Dto.ShutdownRuleDto, RuleManagement"",
              ""SchemeGuid"": ""44444444-4444-4444-4444-444444444444"",
              ""ActivationCommandEnabled"": false,
              ""ActivationCommandPath"": """",
              ""ActivationCommandArguments"": """",
              ""DeactivationCommandEnabled"": false,
              ""DeactivationCommandPath"": """",
              ""DeactivationCommandArguments"": """"
            },
            {
              ""$type"": ""RuleManagement.Dto.IdleRuleDto, RuleManagement"",
              ""IdleTimeThreshold"": ""00:00:10"",
              ""CheckExecutionState"": false,
              ""CheckFullscreenApps"": false,
              ""SchemeGuid"": ""55555555-5555-5555-5555-555555555555"",
              ""ActivationCommandEnabled"": false,
              ""ActivationCommandPath"": """",
              ""ActivationCommandArguments"": """",
              ""DeactivationCommandEnabled"": false,
              ""DeactivationCommandPath"": """",
              ""DeactivationCommandArguments"": """"
            }
          ],
          ""SchemaVersion"": 1
        }";

        // Assert
        Assert.IsNotNull(serializedFromEvent, "RulesUpdated event should fire");
        Assert.AreEqual(
            expectedJson.Replace(" ", "").Replace("\n", "").Replace("\r", ""),
            serializedFromEvent.Replace(" ", "").Replace("\n", "").Replace("\r", ""),
            "Round-trip serialization should preserve JSON structure"
        );
    }

    [TestMethod]
    public void SetRules_FiresRulesUpdatedEvent()
    {
        // Arrange
        List<IRule> rules = [
            new PowerLineRule(
                batteryMonitor,
                new PowerLineRuleDto {
                    PowerLineStatus = PowerLineStatus.Online,
                    SchemeGuid = CreateGuid('1')
                }),
            new PowerLineRule(
                batteryMonitor,
                new PowerLineRuleDto {
                    PowerLineStatus = PowerLineStatus.Online,
                    SchemeGuid = CreateGuid('2')
                }),
            new ProcessRule(
                processMonitor,
                new ProcessRuleDto {
                    Pattern = "testPath",
                    Type = ComparisonType.StartsWith,
                    SchemeGuid = CreateGuid('3')
                }),
            new ProcessRule(
                processMonitor,
                new ProcessRuleDto {
                    Pattern = "anotherTestPath",
                    Type = ComparisonType.Exact,
                    SchemeGuid = CreateGuid('4')
                }),
            ];
        var manager = new RuleManager(ruleFactory);
        string? serializedFromEvent = null;
        manager.RulesUpdated += (s, e) => serializedFromEvent = e.Serialized;
        var migrationPolicy = new MigrationPolicy(
            MigratedPowerRulesToRules: true,
            AcPowerSchemeGuid: CreateGuid('5'),
            BatteryPowerSchemeGuid: CreateGuid('6'),
            MigratedStartupRule: true,
            ActivateInitialPowerScheme: false,
            InitialPowerSchemeGuid: CreateGuid('7'));

        // Act
        manager.SetRules(rules);

        // Assert
        Assert.IsNotNull(serializedFromEvent, "RulesUpdated event should fire");

        manager = new RuleManager(
            ruleFactory,
            serializedFromEvent,
            migrationPolicy,
            batteryMonitor);
        var deserializedRules = manager.GetRules();

        Assert.AreEqual(rules.Count, deserializedRules.Count(), "Rule count should match after round-trip");

        for (var i = 0; i < rules.Count; i++)
        {
            var originalRule = rules[i];
            var deserializedRule = deserializedRules.Skip(i).First();

            Assert.AreEqual(originalRule.Dto.SchemeGuid, deserializedRule.Dto.SchemeGuid, $"Rule {i} SchemeGuid mismatch");
            switch (deserializedRule)
            {
                case PowerLineRule powerLineRule when originalRule.Dto is PowerLineRuleDto deserializedDto:
                    AssertRule(powerLineRule, deserializedDto);
                    break;

                case ProcessRule processRule when originalRule.Dto is ProcessRuleDto deserializedDto:
                    AssertRule(processRule, deserializedDto);
                    break;

                default:
                    Assert.Fail($"Unexpected DTO type at index {i}");
                    break;
            }
        }
    }

    [TestMethod]
    public void TriggeringRule_AppliesRuleAndFiresEvent()
    {
        // Arrange
        List<TestRule> rules = [
            CreateTestRule('1'),
            ];

        var manager = new RuleManager(ruleFactory);
        manager.SetRules(rules);

        IRule? appliedRuleFromEvent = null;
        manager.RuleApplicationChanged += (s, e) => appliedRuleFromEvent = e.Rule;

        // Act
        rules[0].TriggerCount = 1;

        // Assert
        Assert.IsNotNull(appliedRuleFromEvent, "RulesApplicationChanged should fire when rule is triggered");
        Assert.AreEqual(rules[0], appliedRuleFromEvent, "Applied rule should be the triggered PowerLineRule");
        Assert.AreEqual(rules[0], manager.AppliedRule, "RuleManager.AppliedRule should be updated");
    }

    [TestMethod]
    public void TriggeringHigherPriorityRule_ReplacesAppliedRule()
    {
        // Arrange
        List<TestRule> rules = [
            CreateTestRule('1'),
            CreateTestRule('2'),
            ];

        var manager = new RuleManager(ruleFactory);
        manager.SetRules(rules);

        IRule? appliedRuleFromEvent = null;
        manager.RuleApplicationChanged += (s, e) => appliedRuleFromEvent = e.Rule;

        // Act
        rules[1].TriggerCount = 1;
        rules[0].TriggerCount = 1;

        // Assert
        Assert.IsNotNull(appliedRuleFromEvent, "RulesApplicationChanged should fire when rule is triggered");
        Assert.AreEqual(rules[0], appliedRuleFromEvent, "Applied rule should be the triggered PowerLineRule");
        Assert.AreEqual(rules[0], manager.AppliedRule, "RuleManager.AppliedRule should be updated");
    }

    [TestMethod]
    public void ReTriggeringAppliedRule_DoesNotFireEvent()
    {
        // Arrange
        List<TestRule> rules = [
            CreateTestRule('1'),
            ];

        var manager = new RuleManager(ruleFactory);
        manager.SetRules(rules);

        var eventFireCount = 0;
        IRule? appliedRuleFromEvent = null;
        manager.RuleApplicationChanged += (s, e) =>
        {
            eventFireCount++;
            appliedRuleFromEvent = e.Rule;
        };

        // Act
        rules[0].TriggerCount = 1; // first trigger
        rules[0].TriggerCount = 2; // re-trigger same rule

        // Assert
        Assert.IsNotNull(appliedRuleFromEvent, "RulesApplicationChanged should fire when rule is triggered");
        Assert.AreEqual(1, eventFireCount, "RuleApplicationChanged should fire only once for the same rule");
        Assert.AreEqual(rules[0], appliedRuleFromEvent, "Applied rule should be the triggered rule");
        Assert.AreEqual(rules[0], manager.AppliedRule, "RuleManager.AppliedRule should be updated");
    }

    [TestMethod]
    public void UntriggeringAppliedRule_FallsBackToNextTriggeredRule()
    {
        // Arrange
        List<TestRule> rules = [
            CreateTestRule('1'),
            CreateTestRule('2'),
            ];

        var manager = new RuleManager(ruleFactory);
        manager.SetRules(rules);

        List<IRule?> appliedRules = [];
        manager.RuleApplicationChanged += (s, e) => appliedRules.Add(e.Rule);

        // Act
        rules[1].TriggerCount = 1; // apply rule[1]
        rules[0].TriggerCount = 1; // apply rule[0] (higher priority)
        rules[0].TriggerCount = 0; // untrigger rule[0], should fall back to rule[1]

        // Assert
        Assert.HasCount(3, appliedRules);
        Assert.AreEqual(rules[1], appliedRules[0], "First applied rule should be rules[1]");
        Assert.AreEqual(rules[0], appliedRules[1], "Second applied rule should be rules[0]");
        Assert.AreEqual(rules[1], appliedRules[2], "Third applied rule should fall back to rules[1]");
        Assert.AreEqual(rules[1], manager.AppliedRule, "Final applied rule should be rules[1]");
    }

    [TestMethod]
    public void StartMonitoring_AlreadyOnlinePowerLineRule_RunsActivationCommandOnce()
    {
        _ = A.CallTo(() => batteryMonitor.PowerLineStatus).Returns(PowerLineStatus.Online);

        var migrationPolicy = new MigrationPolicy(
            MigratedPowerRulesToRules: true,
            AcPowerSchemeGuid: CreateGuid('1'),
            BatteryPowerSchemeGuid: CreateGuid('2'),
            MigratedStartupRule: true,
            ActivateInitialPowerScheme: false,
            InitialPowerSchemeGuid: CreateGuid('3'));
        var json = /*lang=json,strict*/ @"
        {
          ""SchemaVersion"": 1,
          ""Rules"": [
            {
              ""$type"": ""RuleManagement.Dto.PowerLineRuleDto, RuleManagement"",
              ""PowerLineStatus"": 1,
              ""SchemeGuid"": ""aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"",
              ""ActivationCommandEnabled"": true,
              ""ActivationCommandPath"": ""C:\\Tools\\FanControl.exe"",
              ""ActivationCommandArguments"": ""-c AC.json"",
              ""DeactivationCommandEnabled"": true,
              ""DeactivationCommandPath"": ""C:\\Tools\\FanControl.exe"",
              ""DeactivationCommandArguments"": ""-c NORMAL.json""
            }
          ]
        }";

        var manager = new RuleManager(
            ruleFactory,
            json,
            migrationPolicy,
            batteryMonitor);
        var starter = new RecordingCommandStarter();
        using var runner = new RuleCommandRunner(starter);
        manager.RuleApplicationChanged += runner.HandleRuleApplicationChanged;

        manager.StartMonitoring();
        runner.WaitForIdle();

        var start = Assert.ContainsSingle(starter.Starts);
        Assert.AreEqual(@"C:\Tools\FanControl.exe", start.FileName);
        Assert.AreEqual("-c AC.json", start.Arguments);
    }

    [TestMethod]
    public void SetRules_SameAppliedPowerLineRuleWithNewScheme_DoesNotRerunCommands()
    {
        _ = A.CallTo(() => batteryMonitor.PowerLineStatus).Returns(PowerLineStatus.Online);

        var manager = new RuleManager(ruleFactory);
        var starter = new RecordingCommandStarter();
        using var runner = new RuleCommandRunner(starter);
        manager.RuleApplicationChanged += runner.HandleRuleApplicationChanged;

        manager.SetRules([
            new PowerLineRuleDto
            {
                PowerLineStatus = PowerLineStatus.Online,
                SchemeGuid = CreateGuid('a'),
                ActivationCommandEnabled = true,
                ActivationCommandPath = @"C:\Tools\FanControl.exe",
                ActivationCommandArguments = "-c AC.json",
                DeactivationCommandEnabled = true,
                DeactivationCommandPath = @"C:\Tools\FanControl.exe",
                DeactivationCommandArguments = "-c NORMAL.json",
            }
        ]);
        runner.WaitForIdle();
        Assert.HasCount(1, starter.Starts);

        manager.SetRules([
            new PowerLineRuleDto
            {
                PowerLineStatus = PowerLineStatus.Online,
                SchemeGuid = CreateGuid('b'),
                ActivationCommandEnabled = true,
                ActivationCommandPath = @"C:\Tools\FanControl.exe",
                ActivationCommandArguments = "-c AC.json",
                DeactivationCommandEnabled = true,
                DeactivationCommandPath = @"C:\Tools\FanControl.exe",
                DeactivationCommandArguments = "-c NORMAL.json",
            }
        ]);
        runner.WaitForIdle();

        Assert.HasCount(1, starter.Starts);
        Assert.AreEqual("-c AC.json", starter.Starts[0].Arguments);
        Assert.AreEqual(CreateGuid('b'), manager.AppliedRule?.Dto.SchemeGuid);
    }

    [TestMethod]
    public void RuleApplicationChanged_IncludesPreviousAppliedRule()
    {
        List<TestRule> rules = [
            CreateTestRule('1'),
            CreateTestRule('2'),
            ];

        var manager = new RuleManager(ruleFactory);
        manager.SetRules(rules);

        List<(IRule? Rule, IRule? PreviousRule)> changes = [];
        manager.RuleApplicationChanged += (_, e) =>
            changes.Add((e.Rule, e.PreviousRule));

        rules[1].TriggerCount = 1;
        rules[0].TriggerCount = 1;
        rules[0].TriggerCount = 0;
        rules[1].TriggerCount = 0;

        Assert.HasCount(4, changes);
        Assert.AreEqual(rules[1], changes[0].Rule);
        Assert.IsNull(changes[0].PreviousRule);
        Assert.AreEqual(rules[0], changes[1].Rule);
        Assert.AreEqual(rules[1], changes[1].PreviousRule);
        Assert.AreEqual(rules[1], changes[2].Rule);
        Assert.AreEqual(rules[0], changes[2].PreviousRule);
        Assert.IsNull(changes[3].Rule);
        Assert.AreEqual(rules[1], changes[3].PreviousRule);
    }

    [TestMethod]
    public void NoRulesTriggered_AppliedRuleIsNull()
    {
        // Arrange
        var rules = new List<TestRule>
        {
            CreateTestRule('1'),
            CreateTestRule('2'),
        };

        var manager = new RuleManager(ruleFactory);
        manager.SetRules(rules);

        var eventFireCount = 0;
        manager.RuleApplicationChanged += (s, e) => eventFireCount++;

        // Act
        // Do not trigger any rules (TriggerCount stays at 0 for all)

        // Assert
        Assert.IsNull(manager.AppliedRule, "AppliedRule should remain null when no rules are triggered");
        Assert.AreEqual(0, eventFireCount, "RuleApplicationChanged should not fire when no rules are triggered");
    }

    [TestMethod]
    public void EmptyRuleSet_ReturnsEmptyRules()
    {
        // Arrange
        var manager = new RuleManager(ruleFactory);
        manager.SetRules(Array.Empty<IRule>());

        // Act
        var rules = manager.GetRules();

        // Assert
        Assert.IsNotNull(rules, "GetRules should not return null");
        Assert.AreEqual(0, rules.Count(), "GetRules should return an empty collection when no rules are set");
        Assert.IsNull(manager.AppliedRule, "AppliedRule should remain null when no rules exist");
    }

    [TestMethod]
    public void UnsupportedSchemaVersion_SkipsLoadingRules()
    {
        // Arrange
        var invalidJson = /*lang=json,strict*/ @"
        {
            ""SchemaVersion"": 99,
            ""Rules"": [
            {
              ""$type"": ""RuleManagement.Dto.ProcessRuleDto, RuleManagement"",
              ""FilePath"": ""testpath"",
              ""Type"": 0,
              ""SchemeGuid"": ""11111111-1111-1111-1111-111111111111""
            },
            {
              ""$type"": ""RuleManagement.Dto.PowerLineRuleDto, RuleManagement"",
              ""PowerLineStatus"": 1,
              ""SchemeGuid"": ""22222222-2222-2222-2222-222222222222""
            },
                        {
                            ""$type"": ""RuleManagement.Dto.StartupRuleDto, RuleManagement"",
                            ""Delay"": null,
                            ""Duration"": null,
                            ""SchemeGuid"": ""33333333-3333-3333-3333-333333333333""
                        },
            {
              ""$type"": ""RuleManagement.Dto.ShutdownRuleDto, RuleManagement"",
              ""SchemeGuid"": ""44444444-4444-4444-4444-444444444444""
            },
            {
              ""$type"": ""RuleManagement.Dto.IdleRuleDto, RuleManagement"",
              ""IdleTimeThreshold"": ""00:00:10"",
              ""SchemeGuid"": ""55555555-5555-5555-5555-555555555555""
            }
          ]
        }";

        var migrationPolicy = new MigrationPolicy(
            MigratedPowerRulesToRules: true,
            AcPowerSchemeGuid: CreateGuid('5'),
            BatteryPowerSchemeGuid: CreateGuid('6'),
            MigratedStartupRule: true,
            ActivateInitialPowerScheme: false,
            InitialPowerSchemeGuid: CreateGuid('7'));

        // Act
        var manager = new RuleManager(ruleFactory, invalidJson, migrationPolicy, batteryMonitor);

        // Assert
        Assert.AreEqual(0, manager.GetRules().Count());
        Assert.IsNull(manager.AppliedRule);
    }

    [TestMethod]
    public void UnsupportedSchemaVersion_DuringStartupMigration_SkipsMigrationAndLoadingRules()
    {
        // Arrange
        var invalidJson = /*lang=json,strict*/ @"
                {
                        ""SchemaVersion"": 99,
                        ""Rules"": [
                        {
                            ""$type"": ""RuleManagement.Dto.ProcessRuleDto, RuleManagement"",
                            ""FilePath"": ""testpath"",
                            ""Type"": 0,
                            ""SchemeGuid"": ""11111111-1111-1111-1111-111111111111""
                        }
                    ]
                }";

        var migrationPolicy = new MigrationPolicy(
                MigratedPowerRulesToRules: true,
                AcPowerSchemeGuid: CreateGuid('5'),
                BatteryPowerSchemeGuid: CreateGuid('6'),
                MigratedStartupRule: false,
                ActivateInitialPowerScheme: true,
                InitialPowerSchemeGuid: CreateGuid('7'));

        // Act
        var manager = new RuleManager(ruleFactory, invalidJson, migrationPolicy, batteryMonitor);

        // Assert
        Assert.AreEqual(0, manager.GetRules().Count(), "Unknown schema should skip startup migration and loading");
        Assert.IsNull(manager.AppliedRule);
    }

    [TestMethod]
    public void UnsupportedSchemaVersion_DuringPowerRulesMigration_ThrowsSerializationException()
    {
        // Arrange
        var invalidJson = /*lang=json,strict*/ @"
                {
                        ""SchemaVersion"": 99,
                        ""Rules"": [
                        {
                            ""$type"": ""RuleManagement.Dto.ProcessRuleDto, RuleManagement"",
                            ""FilePath"": ""testpath"",
                            ""Type"": 0,
                            ""SchemeGuid"": ""11111111-1111-1111-1111-111111111111""
                        }
                    ]
                }";

        var migrationPolicy = new MigrationPolicy(
                MigratedPowerRulesToRules: false,
                AcPowerSchemeGuid: CreateGuid('5'),
                BatteryPowerSchemeGuid: CreateGuid('6'),
                MigratedStartupRule: true,
                ActivateInitialPowerScheme: false,
                InitialPowerSchemeGuid: CreateGuid('7'));

        _ = A.CallTo(() => batteryMonitor.HasSystemBattery).Returns(true);

        // Act + Assert
        _ = Assert.ThrowsExactly<JsonSerializationException>(() =>
            _ = new RuleManager(ruleFactory, invalidJson, migrationPolicy, batteryMonitor));
    }

    [TestMethod]
    public void UntriggeringLastAppliedRule_RaisesEventWithNull()
    {
        // Arrange
        var rules = new List<TestRule> { CreateTestRule('1') };

        var manager = new RuleManager(ruleFactory);
        manager.SetRules(rules);

        List<IRule?> appliedRules = [];
        manager.RuleApplicationChanged += (s, e) => appliedRules.Add(e.Rule);

        // Act
        rules[0].TriggerCount = 1; // apply the rule
        rules[0].TriggerCount = 0; // untrigger it, no other rules active

        // Assert
        Assert.HasCount(2, appliedRules, "Event should fire twice: once for applying, once for clearing");
        Assert.AreEqual(rules[0], appliedRules[0], "First event should apply the rule");
        Assert.IsNull(appliedRules[1], "Second event should clear the applied rule (null)");
        Assert.IsNull(manager.AppliedRule, "Final AppliedRule should be null");
    }

    [TestMethod]
    public void TriggeringLowerPriorityRule_WhenNoHigherPriorityTriggered_AppliesRule()
    {
        // Arrange
        var rules = new List<TestRule>
        {
            CreateTestRule('1'), // higher priority (index 0)
            CreateTestRule('2'), // lower priority (index 1)
        };

        var manager = new RuleManager(ruleFactory);
        manager.SetRules(rules);

        List<IRule?> appliedRules = [];
        manager.RuleApplicationChanged += (s, e) => appliedRules.Add(e.Rule);

        // Act
        rules[1].TriggerCount = 1; // trigger only the lower-priority rule

        // Assert
        Assert.HasCount(1, appliedRules, "Event should fire once");
        Assert.AreEqual(rules[1], appliedRules[0], "Applied rule should be the lower-priority rule");
        Assert.AreEqual(rules[1], manager.AppliedRule, "Manager.AppliedRule should be updated to the lower-priority rule");
    }

    [TestMethod]
    public void TriggeringLowerPriorityRule_WhenHigherPriorityAlreadyApplied_DoesNotFireEvent()
    {
        // Arrange
        var rules = new List<TestRule>
        {
            CreateTestRule('1'), // higher priority (index 0)
            CreateTestRule('2'), // lower priority (index 1)
        };

        var manager = new RuleManager(ruleFactory);
        manager.SetRules(rules);

        var eventFireCount = 0;
        List<IRule?> appliedRules = [];
        manager.RuleApplicationChanged += (s, e) =>
        {
            eventFireCount++;
            appliedRules.Add(e.Rule);
        };

        // Act
        rules[0].TriggerCount = 1; // trigger higher-priority rule
        rules[1].TriggerCount = 1; // trigger lower-priority rule afterwards

        // Assert
        Assert.AreEqual(1, eventFireCount, "Event should fire only once for the higher-priority rule");
        Assert.AreEqual(rules[0], appliedRules[0], "Applied rule should remain the higher-priority rule");
        Assert.AreEqual(rules[0], manager.AppliedRule, "Manager.AppliedRule should still be the higher-priority rule");
    }

    [TestMethod]
    public void TriggerChanged_WithNonRuleSender_Throws()
    {
        // Arrange
        var manager = new RuleManager(ruleFactory);
        var method = typeof(RuleManager)
            .GetMethod("Rule_TriggerChanged", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(method, "Rule_TriggerChanged should exist");

        // Use a real IRule for event args, but a non-IRule sender
        var rule = CreateTestRule('1');
        var args = new TriggerChangedEventArgs(rule);

        // Act
        try
        {
            _ = method.Invoke(manager, [new object(), args]);
            Assert.Fail("Expected InvalidCastException was not thrown.");
        }
        catch (TargetInvocationException tie)
        {
            // Assert
            Assert.IsInstanceOfType(tie.InnerException, typeof(InvalidCastException),
                "InnerException should be InvalidCastException when sender is not IRule.");
        }
    }

    [TestMethod]
    public void CallingSetRules_BehavesConsistent_ForAllOverloads()
    {
        // Arrange
        List<IRule> rules = [
            new PowerLineRule(
                batteryMonitor,
                new PowerLineRuleDto {
                    PowerLineStatus = PowerLineStatus.Online,
                    SchemeGuid = CreateGuid('1')
                }),
            new PowerLineRule(
                batteryMonitor,
                new PowerLineRuleDto {
                    PowerLineStatus = PowerLineStatus.Online,
                    SchemeGuid = CreateGuid('2')
                }),
            new ProcessRule(
                processMonitor,
                new ProcessRuleDto {
                    Pattern = "testPath",
                    Type = ComparisonType.StartsWith,
                    SchemeGuid = CreateGuid('3')
                }),
            new ProcessRule(
                processMonitor,
                new ProcessRuleDto {
                    Pattern = "anotherTestPath",
                    Type = ComparisonType.Exact,
                    SchemeGuid = CreateGuid('4')
                }),
            ];
        var manager = new RuleManager(ruleFactory);
        List<string> serializedFromEvent = [];
        manager.RulesUpdated += (s, e) => serializedFromEvent.Add(e.Serialized);
        var migrationPolicy = new MigrationPolicy(
            MigratedPowerRulesToRules: true,
            AcPowerSchemeGuid: CreateGuid('5'),
            BatteryPowerSchemeGuid: CreateGuid('6'),
            MigratedStartupRule: true,
            ActivateInitialPowerScheme: false,
            InitialPowerSchemeGuid: CreateGuid('7'));

        // Act
        manager.SetRules(rules);
        manager.SetRules(rules.Select(r => r.Dto));

        // Assert
        Assert.HasCount(2, serializedFromEvent);
        Assert.IsFalse(string.IsNullOrEmpty(serializedFromEvent[0]));
        Assert.AreEqual(serializedFromEvent[0], serializedFromEvent[1]);
    }

    [TestMethod]
    public void SetRules_WithEquivalentDtos_KeepsExistingRuleInstances()
    {
        var manager = new RuleManager(ruleFactory);
        var dto = new StartupRuleDto
        {
            SchemeGuid = CreateGuid('a'),
            Duration = TimeSpan.FromMinutes(5)
        };

        manager.SetRules([dto]);
        var originalRule = manager.GetRules().Single();

        manager.SetRules([
            new StartupRuleDto
            {
                SchemeGuid = CreateGuid('a'),
                Duration = TimeSpan.FromMinutes(5)
            }
        ]);

        var updatedRule = manager.GetRules().Single();
        Assert.AreSame(originalRule, updatedRule, "Equivalent DTO updates should keep the existing rule instance.");
    }

    [TestMethod]
    public void SetRules_WithChangedDto_ReplacesOnlyChangedRule()
    {
        var manager = new RuleManager(ruleFactory);

        manager.SetRules([
            new StartupRuleDto
            {
                SchemeGuid = CreateGuid('a'),
                Duration = TimeSpan.FromMinutes(5)
            },
            new ShutdownRuleDto
            {
                SchemeGuid = CreateGuid('b')
            }
        ]);

        var originalRules = manager.GetRules().ToList();

        manager.SetRules([
            new StartupRuleDto
            {
                SchemeGuid = CreateGuid('a'),
                Duration = TimeSpan.FromMinutes(10)
            },
            new ShutdownRuleDto
            {
                SchemeGuid = CreateGuid('b')
            }
        ]);

        var updatedRules = manager.GetRules().ToList();
        Assert.AreNotSame(originalRules[0], updatedRules[0], "Changed DTO should replace the corresponding rule instance.");
        Assert.AreSame(originalRules[1], updatedRules[1], "Unchanged DTO at same index should keep the existing instance.");
    }

    [TestMethod]
    public void SetRules_WithChangedCommandFields_ReplacesRule()
    {
        var manager = new RuleManager(ruleFactory);
        var schemeGuid = CreateGuid('a');

        manager.SetRules([
            new StartupRuleDto
            {
                SchemeGuid = schemeGuid,
            }
        ]);

        var originalRule = manager.GetRules().Single();

        manager.SetRules([
            new StartupRuleDto
            {
                SchemeGuid = schemeGuid,
                ActivationCommandEnabled = true,
                ActivationCommandPath = @"C:\Tools\FanControl.exe",
                ActivationCommandArguments = "-c GAMING.json",
            }
        ]);

        var updatedRule = manager.GetRules().Single();
        Assert.AreNotSame(originalRule, updatedRule, "Changing only command fields should replace the rule instance.");
        Assert.IsTrue(updatedRule.Dto.ActivationCommandEnabled);
        Assert.AreEqual(@"C:\Tools\FanControl.exe", updatedRule.Dto.ActivationCommandPath);
        Assert.AreEqual("-c GAMING.json", updatedRule.Dto.ActivationCommandArguments);
    }

    [TestMethod]
    [Timeout(5000, CooperativeCancellation = true)]
    public void SetRules_WithInPlaceMutatedStartupDuration_ReplacesRuleAndRespectsDuration()
    {
        var manager = new RuleManager(ruleFactory);
        var startupDto = new StartupRuleDto
        {
            SchemeGuid = CreateGuid('a'),
            Duration = null
        };

        manager.SetRules([startupDto]);
        var originalStartupRule = manager.GetRules().OfType<StartupRule>().Single();
        Assert.AreEqual(1, originalStartupRule.TriggerCount, "StartupRule without duration should be triggered indefinitely.");

        startupDto.Duration = TimeSpan.FromMilliseconds(200);

        manager.SetRules([startupDto]);

        var updatedStartupRule = manager.GetRules().OfType<StartupRule>().Single();
        Assert.AreNotSame(originalStartupRule, updatedStartupRule, "Changing StartupRule duration via in-place DTO mutation must replace the running rule instance.");

        WaitUntil(
            () => updatedStartupRule.TriggerCount == 0,
            TimeSpan.FromSeconds(3),
            "StartupRule with duration should untrigger after the configured interval.");

        Assert.IsNull(manager.AppliedRule, "After duration elapsed, StartupRule should no longer be applied.");
    }

    [TestMethod]
    [Timeout(5000, CooperativeCancellation = true)]
    public void SetRules_WithInPlaceMutatedStartupDelay_ReplacesRuleAndRespectsDelay()
    {
        var manager = new RuleManager(ruleFactory);
        var startupDto = new StartupRuleDto
        {
            SchemeGuid = CreateGuid('a'),
            Delay = null,
            Duration = null
        };

        manager.SetRules([startupDto]);
        var originalStartupRule = manager.GetRules().OfType<StartupRule>().Single();
        Assert.AreEqual(1, originalStartupRule.TriggerCount, "StartupRule without delay should be triggered immediately.");

        startupDto.Delay = TimeSpan.FromMilliseconds(250);

        manager.SetRules([startupDto]);

        var updatedStartupRule = manager.GetRules().OfType<StartupRule>().Single();
        Assert.AreNotSame(originalStartupRule, updatedStartupRule, "Changing StartupRule delay via in-place DTO mutation must replace the running rule instance.");
        Assert.AreEqual(0, updatedStartupRule.TriggerCount, "StartupRule with delay should not be triggered until delay elapses.");

        WaitUntil(
            () => updatedStartupRule.TriggerCount == 1,
            TimeSpan.FromSeconds(3),
            "StartupRule with delay should trigger after the configured interval.");

        Assert.AreEqual(updatedStartupRule, manager.AppliedRule, "After delay elapses, StartupRule should be applied.");
    }

    [TestMethod]
    public void SetRules_WithReorderedDtos_ReordersPriorityAndKeepsEquivalentInstances()
    {
        var manager = new RuleManager(ruleFactory);
        var dtoA = new StartupRuleDto
        {
            SchemeGuid = CreateGuid('a'),
            Duration = TimeSpan.FromMinutes(5)
        };
        var dtoB = new StartupRuleDto
        {
            SchemeGuid = CreateGuid('b'),
            Duration = TimeSpan.FromMinutes(5)
        };

        manager.SetRules([dtoA, dtoB]);
        var originalRules = manager.GetRules().ToList();

        manager.SetRules([dtoB, dtoA]);

        var updatedRules = manager.GetRules().ToList();
        Assert.AreSame(originalRules[1], updatedRules[0], "Reordered equivalent DTO should keep the original rule instance now moved to index 0.");
        Assert.AreSame(originalRules[0], updatedRules[1], "Reordered equivalent DTO should keep the original rule instance now moved to index 1.");
        Assert.AreEqual(CreateGuid('b'), updatedRules[0].Dto.SchemeGuid, "Reordered first rule should now be rule B.");
        Assert.AreEqual(CreateGuid('b'), manager.AppliedRule?.Dto.SchemeGuid, "AppliedRule should follow reordered startup priority.");
    }

    [TestMethod]
    [Timeout(5000, CooperativeCancellation = true)]
    public void SetRules_RemovingHigherPriorityRule_DoesNotRetriggerExpiredStartupRule()
    {
        var manager = new RuleManager(ruleFactory);
        var startupDto = new StartupRuleDto
        {
            SchemeGuid = CreateGuid('a'),
            Duration = TimeSpan.FromMilliseconds(200)
        };

        manager.SetRules([
            new ShutdownRuleDto
            {
                SchemeGuid = CreateGuid('b')
            },
            startupDto
        ]);

        var originalRules = manager.GetRules().ToList();
        var originalStartupRule = originalRules.OfType<StartupRule>().Single();

        WaitUntil(
            () => originalStartupRule.TriggerCount == 0,
            TimeSpan.FromSeconds(3),
            "StartupRule should expire before the shutdown rule is deleted.");

        Assert.IsNull(manager.AppliedRule, "Expired StartupRule should no longer be applied before rules are updated.");

        manager.SetRules([startupDto]);

        var updatedStartupRule = manager.GetRules().OfType<StartupRule>().Single();
        Assert.AreSame(originalStartupRule, updatedStartupRule, "Deleting a rule above StartupRule should not recreate the unchanged StartupRule.");
        Assert.AreEqual(0, updatedStartupRule.TriggerCount, "Expired StartupRule should stay untriggered after deleting a different rule.");
        Assert.IsNull(manager.AppliedRule, "Deleting a different rule should not re-apply an expired StartupRule.");
    }

    [TestMethod]
    public void SetRules_WithMixedKeepReplaceAddRemove_UpdatesLifecycleCorrectly()
    {
        var manager = new RuleManager(ruleFactory);

        manager.SetRules([
            new StartupRuleDto
            {
                SchemeGuid = CreateGuid('a'),
                Duration = TimeSpan.FromMinutes(5)
            },
            new ShutdownRuleDto
            {
                SchemeGuid = CreateGuid('b')
            },
            new ProcessRuleDto
            {
                Pattern = "old.exe",
                Type = ComparisonType.Exact,
                SchemeGuid = CreateGuid('c')
            }
        ]);

        var originalRules = manager.GetRules().ToList();
        var removedProcessRule = (ProcessRule)originalRules[2];

        manager.SetRules([
            new StartupRuleDto
            {
                SchemeGuid = CreateGuid('a'),
                Duration = TimeSpan.FromMinutes(10)
            },
            new ShutdownRuleDto
            {
                SchemeGuid = CreateGuid('b')
            },
            new PowerLineRuleDto
            {
                PowerLineStatus = PowerLineStatus.Online,
                SchemeGuid = CreateGuid('d')
            }
        ]);

        var updatedRules = manager.GetRules().ToList();
        Assert.HasCount(3, updatedRules);
        Assert.AreNotSame(originalRules[0], updatedRules[0], "Changed StartupRule should be replaced.");
        Assert.AreSame(originalRules[1], updatedRules[1], "Unchanged ShutdownRule at same index should be kept.");
        Assert.IsInstanceOfType(updatedRules[2], typeof(PowerLineRule), "Added rule should be created from new DTO.");

        var matchingProcess = A.Fake<IProcess>();
        _ = A.CallTo(() => matchingProcess.ExecutablePath).Returns("old.exe");
        processMonitor.ProcessCreated += Raise.With(new ProcessEventArgs(matchingProcess));

        Assert.AreEqual(0, removedProcessRule.TriggerCount, "Removed ProcessRule should no longer react to monitor events.");
    }

    [TestMethod]
    public void StartupRuleWithDuration_SerializesAndDeserializesCorrectly()
    {
        // Arrange
        var migrationPolicy = new MigrationPolicy(
            MigratedPowerRulesToRules: true,
            AcPowerSchemeGuid: CreateGuid('1'),
            BatteryPowerSchemeGuid: CreateGuid('2'),
            MigratedStartupRule: true,
            ActivateInitialPowerScheme: false,
            InitialPowerSchemeGuid: CreateGuid('3'));

        var startup = new StartupRule(new StartupRuleDto
        {
            SchemeGuid = CreateGuid('a'),
            Duration = TimeSpan.FromMinutes(5)
        });

        var manager = new RuleManager(ruleFactory);
        string? serializedJson = null;
        manager.RulesUpdated += (s, e) => serializedJson = e.Serialized;

        // Act
        manager.SetRules([startup]);

        // Assert
        Assert.IsNotNull(serializedJson, "RulesUpdated event should fire");

        var manager2 = new RuleManager(
            ruleFactory,
            serializedJson,
            migrationPolicy,
            batteryMonitor);
        var deserializedRules = manager2.GetRules().ToList();

        Assert.HasCount(1, deserializedRules);
        var deserializedStartup = deserializedRules[0];
        AssertRule(deserializedStartup, new StartupRuleDto
        {
            SchemeGuid = CreateGuid('a'),
            Duration = TimeSpan.FromMinutes(5)
        });
    }

    [TestMethod]
    public void BackwardCompatibility_StartupRuleWithoutDuration_DeserializesWithNullDuration()
    {
        // Arrange
        var migrationPolicy = new MigrationPolicy(
            MigratedPowerRulesToRules: true,
            AcPowerSchemeGuid: CreateGuid('1'),
            BatteryPowerSchemeGuid: CreateGuid('2'),
            MigratedStartupRule: true,
            ActivateInitialPowerScheme: false,
            InitialPowerSchemeGuid: CreateGuid('3'));

        // Old JSON without Duration property
        var version1JsonWithoutDuration = /*lang=json,strict*/ @"
        {
          ""SchemaVersion"": 1,
          ""Rules"": [
            {
              ""$type"": ""RuleManagement.Dto.StartupRuleDto, RuleManagement"",
              ""SchemeGuid"": ""aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa""
            }
          ]
        }";

        // Act
        var manager = new RuleManager(
            ruleFactory,
            version1JsonWithoutDuration,
            migrationPolicy,
            batteryMonitor);
        var rules = manager.GetRules().ToList();

        // Assert
        Assert.HasCount(1, rules);
        var startupRule = rules[0];
        AssertRule(startupRule, new StartupRuleDto
        {
            SchemeGuid = CreateGuid('a'),
            Duration = null // Should be null for backward compat
        });
    }

    [TestMethod]
    public void BackwardCompatibility_StartupRuleWithDurationButWithoutDelayProperty_DeserializesWithNullDelay()
    {
        var migrationPolicy = new MigrationPolicy(
            MigratedPowerRulesToRules: true,
            AcPowerSchemeGuid: CreateGuid('1'),
            BatteryPowerSchemeGuid: CreateGuid('2'),
            MigratedStartupRule: true,
            ActivateInitialPowerScheme: false,
            InitialPowerSchemeGuid: CreateGuid('3'));

        // Saved settings from before Delay existed: Duration present, no Delay property
        var jsonWithDurationOnly = /*lang=json,strict*/ @"
        {
          ""SchemaVersion"": 1,
          ""Rules"": [
            {
              ""$type"": ""RuleManagement.Dto.StartupRuleDto, RuleManagement"",
              ""SchemeGuid"": ""aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"",
              ""Duration"": ""00:05:00""
            }
          ]
        }";

        var manager = new RuleManager(
            ruleFactory,
            jsonWithDurationOnly,
            migrationPolicy,
            batteryMonitor);
        var rules = manager.GetRules().ToList();

        Assert.HasCount(1, rules);
        AssertRule(rules[0], new StartupRuleDto
        {
            SchemeGuid = CreateGuid('a'),
            Delay = null,
            Duration = TimeSpan.FromMinutes(5)
        });
    }

    [TestMethod]
    public void StartupRuleWithDelayAndDuration_SerializesAndDeserializesCorrectly()
    {
        var migrationPolicy = new MigrationPolicy(
            MigratedPowerRulesToRules: true,
            AcPowerSchemeGuid: CreateGuid('1'),
            BatteryPowerSchemeGuid: CreateGuid('2'),
            MigratedStartupRule: true,
            ActivateInitialPowerScheme: false,
            InitialPowerSchemeGuid: CreateGuid('3'));

        var startup = new StartupRule(new StartupRuleDto
        {
            SchemeGuid = CreateGuid('a'),
            Delay = TimeSpan.FromMinutes(1),
            Duration = TimeSpan.FromMinutes(5)
        });

        var manager = new RuleManager(ruleFactory);
        string? serializedJson = null;
        manager.RulesUpdated += (s, e) => serializedJson = e.Serialized;

        manager.SetRules([startup]);

        Assert.IsNotNull(serializedJson, "RulesUpdated event should fire");

        var manager2 = new RuleManager(
            ruleFactory,
            serializedJson,
            migrationPolicy,
            batteryMonitor);
        var deserializedRules = manager2.GetRules().ToList();

        Assert.HasCount(1, deserializedRules);
        AssertRule(deserializedRules[0], new StartupRuleDto
        {
            SchemeGuid = CreateGuid('a'),
            Delay = TimeSpan.FromMinutes(1),
            Duration = TimeSpan.FromMinutes(5)
        });
    }

    private static void WaitUntil(Func<bool> condition, TimeSpan timeout, string timeoutMessage)
    {
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.Elapsed < timeout)
        {
            if (condition())
            {
                return;
            }

            Thread.Sleep(25);
        }

        Assert.Fail(timeoutMessage);
    }

    private static void AssertRule(IRule rule, PowerLineRuleDto dto)
    {
        Assert.IsInstanceOfType(rule, typeof(PowerLineRule));
        Assert.AreEqual(dto.SchemeGuid, ((PowerLineRule)rule).SchemeGuid);
        Assert.AreEqual(dto.PowerLineStatus, ((PowerLineRule)rule).PowerLineStatus);
    }

    private static void AssertRule(IRule rule, ProcessRuleDto dto)
    {
        Assert.IsInstanceOfType(rule, typeof(ProcessRule));
        Assert.AreEqual(dto.SchemeGuid, ((ProcessRule)rule).SchemeGuid);
        Assert.AreEqual(dto.Pattern, ((ProcessRule)rule).Pattern);
        Assert.AreEqual(dto.Type, ((ProcessRule)rule).Type);
    }

    private static void AssertRule(IRule rule, StartupRuleDto dto)
    {
        Assert.IsInstanceOfType(rule, typeof(StartupRule));
        Assert.AreEqual(dto.SchemeGuid, ((StartupRule)rule).SchemeGuid);
        Assert.AreEqual(dto.Delay, ((StartupRule)rule).Dto.Delay);
        Assert.AreEqual(dto.Duration, ((StartupRule)rule).Dto.Duration);
    }

    private static void AssertRule(IRule rule, ShutdownRuleDto dto)
    {
        Assert.IsInstanceOfType(rule, typeof(ShutdownRule));
        Assert.AreEqual(dto.SchemeGuid, ((ShutdownRule)rule).SchemeGuid);
    }

    private static void AssertRule(IRule rule, IdleRuleDto dto)
    {
        Assert.IsInstanceOfType(rule, typeof(IdleRule));
        Assert.AreEqual(dto.SchemeGuid, ((IdleRule)rule).SchemeGuid);
        Assert.AreEqual(dto.IdleTimeThreshold, ((IdleRule)rule).IdleTimeThreshold);
    }

    private static Guid CreateGuid(char c)
    {
        // Build a string of the form "cccccccc-cccc-cccc-cccc-cccccccccccc"
        var hex = new string(c, 8) + "-" +
                     new string(c, 4) + "-" +
                     new string(c, 4) + "-" +
                     new string(c, 4) + "-" +
                     new string(c, 12);

        return Guid.Parse(hex);
    }

    private static TestRule CreateTestRule(char c) =>
        new(new TestRuleDto { SchemeGuid = CreateGuid(c) });

    private sealed class RecordingCommandStarter : IRuleCommandStarter
    {
        public List<(string FileName, string Arguments, string? WorkingDirectory)> Starts { get; } = [];

        public void Start(string fileName, string arguments, string? workingDirectory) =>
            Starts.Add((fileName, arguments, workingDirectory));
    }
}

