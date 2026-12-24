# PowerPlanSwitcher

[![Build status](https://ci.appveyor.com/api/projects/status/k4umrwnp4grsp164/branch/main?svg=true)](https://ci.appveyor.com/project/SebastianBecker2/powerplanswitcher/branch/main)

Configure visibility, icon and global hotkey for your Windows power plans in the settings dialog.

<img width="770" height="431" alt="image" src="https://github.com/user-attachments/assets/593bbdf4-4bf8-41bd-91c9-556de41b9cc6" />

Switch your power plan easily and quickly by clicking the tray-icon.

<img width="383" height="229" alt="image" src="https://github.com/user-attachments/assets/393e5673-2456-4cfd-98d5-8e77233deebd" />

Or let PowerPlanSwitcher automatically switch between power plans depending on what you do.

## Install

WinGet (`SebastianBecker.PowerPlanSwitcher`) and Scoop (`extras/powerplanswitcher`) packages are pending their first submissions to the public catalogs. Until those pull requests are merged, install the MSI from the GitHub releases.

The app needs the .NET 10 Desktop Runtime. Once published, `winget install SebastianBecker.PowerPlanSwitcher` also installs `Microsoft.DotNet.DesktopRuntime.10`. `scoop install extras/powerplanswitcher` does not install that runtime; install the .NET 10 Desktop Runtime before launching the app.

## Using rules to automatically switch power plans

Create a list of rules that determine which power plan should be active. Rules will be triggered by various events but only the first rule in the list with a trigger of 1 or higher, determines the power plan. Click the info icons to get more information in the app.

<img width="707" height="431" alt="image" src="https://github.com/user-attachments/assets/ebf6810e-cb84-43ce-aa0e-b34b606b3b70" />

Create rules that switch Windows power plans based on:

- ProcessRule: Processes being created or terminated

<img width="671" height="241" alt="image" src="https://github.com/user-attachments/assets/04d67658-fa1d-4d1d-8fd5-f6d180db1308" />

- PowerLineRule: Plugging or unplugging your laptop from power

<img width="671" height="186" alt="image" src="https://github.com/user-attachments/assets/b4966c3f-d179-4c8f-bef0-b64f4a39f7e2" />

- IdleRule: No user input happening for a configurable amount of time

<img width="671" height="249" alt="image" src="https://github.com/user-attachments/assets/326a2f9e-d63b-414c-824f-201489c86a67" />

- StartupRule: PowerPlanSwitcher being started. Optionally configure a delay before the rule triggers (so the power scheme is not applied until after that wait), and optionally a duration after which the scheme will be automatically deactivated once the rule has triggered. The duration countdown starts only when the rule actually triggers (after any delay). For example, you can wait two minutes after startup, then activate a performance plan for five minutes, then fall back to other rules.
Note: This rule should probably be the last rule in the list!

<img width="671" height="348" alt="image" src="https://github.com/user-attachments/assets/bb296c9f-5017-4ea7-82c5-15937f95ccbe" />

- ShutdownRule: Windows initiating a shutdown

<img width="671" height="153" alt="image" src="https://github.com/user-attachments/assets/a08f3430-6901-42ea-ba80-62ffef428bb9" />

Each rule can optionally run a command when it becomes the active rule, and another command when it stops being the active rule. Commands are stored as an executable path plus arguments. For example, a process rule for a game can switch to a performance power plan and load a gaming fan profile:

- Executable: `C:\Program Files (x86)\FanControl\FanControl.exe`
- Arguments: `-c GAMING.json`

When the game exits, the deactivation command can restore the normal profile:

- Executable: `C:\Program Files (x86)\FanControl\FanControl.exe`
- Arguments: `-c NORMAL.json`

Furher settings allow you to:
- Configure a global hotkey to cycle through your power plans.
- Set your prefered color theme.
- Specify the display of notifications when a power plan is switched by a rule or a hotkey press.
- Activate extended logging.

<img width="707" height="351" alt="image" src="https://github.com/user-attachments/assets/884ee63a-1c6e-402c-9a1a-e112f8785050" />

## Command-line interface (`pps`)

After install, `pps.exe` sits next to the tray app and can list/activate/cycle power plans without talking to the running tray process. It uses Windows power APIs and reads Visible / cycle preferences from the same user settings file.

```text
pps list [--visible] [--json]
pps activate <guid-or-name>
pps cycle [--all | --visible]
pps get-active [--json]
```

PowerPlanSwitcher is using the following tools, resources and libraries:

- [.NET 10](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-10)
- [Newtonsoft.Json](https://www.newtonsoft.com/json)
- The amazing [FatCow IconPack](https://www.fatcow.com/free-icons)
- [WindowsAPICodePack](https://github.com/contre/Windows-API-Code-Pack-1.1)
- [Vanara](https://github.com/dahall/Vanara)
- [Serilog](https://serilog.net/)
- [SevenZipSharp](https://github.com/squid-box/SevenZipSharp)
- [WiX Toolset 6](https://wixtoolset.org/)
- [HotkeyManager](https://github.com/SebastianBecker2/HotkeyManager)
- [DotNet.Glob](https://github.com/dazinator/DotNet.Glob)
- [AutoFac](https://autofac.org/)
- [System.CommandLine](https://learn.microsoft.com/en-us/dotnet/standard/commandline/)
