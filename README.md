# Sudo's Pseudo Science

A KSP 1.12.5 mod that runs science experiments automatically.
CurseForge https://www.curseforge.com/kerbal/ksp-mods/sps

- `src/`: the C#.
  - `Sampler.cs` holds the rules and does the running, collecting, cleaning, sending home, restoring and lab copies. It also watches the game's results window for discards.
  - `Window.cs` is the settings window: the main switch, then five folding categories (This vessel, Running, Results, Alerts, General).
  - `Look.cs` is the window's own flat look: a GUISkin whose pictures (panel, title bar, checkboxes, slider, number box, heading bars) are painted in code, so there are no image files for it.
  - `Settings.cs` holds every toggle and saves the shared ones to `PluginData/settings.cfg`. It writes that file by hand, with a note above every line, and makes it on first run.
  - `SaveSettings.cs` is a scenario module (`SudosPseudoScienceSave`) that keeps a save's own settings in its save file, when the player switches that on, and what each craft remembers. Saves record it by class name, so don't rename it. Everything it writes starts with `sps_`, and it ignores anything that doesn't.
  - `Craft.cs` is what each craft remembers: results discarded on it, and its "ask again" choices. Each is saved as one line, keyed by the vessel's `persistentId`, and only when the craft has something to remember.
  - `Notes.cs` draws "Show messages": a line beside the toolbar button for each result, each fading on its own timer.
  - `Contracts.cs` finds what active contracts want ("Run what contracts need"): stock surveys and "collect science", and Contract Configurator's by reflection.
  - `Kerbalism.cs` drives Kerbalism's experiments by reflection when its science is in the game: it switches them on and leaves the rest to Kerbalism.
  - `Chime.cs` makes the sound for new science in code, so there's no sound file.
  - `Hooks.cs` recognises other mods' experiments by reflection, so none of them has to be installed: DMagic (and DMagic's ModuleScienceAnimateGeneric, by its methods), Station Science and SCANsat by name. Anything else is Unsupported.
  - `Icons.cs` loads the toolbar icon's frames.
  - `Optional.cs` makes ToolbarController and ClickThroughBlocker optional (see below), and shows the main menu's message when ToolbarController is missing.
- `GameData/SudosPseudoScience/`: what goes into the game's GameData folder.
  - `Icons/`: the toolbar button, a wizard's flask: 12 frames each at 38px and 24px while on (sparkles twinkle, bubbles rise), and one still frame each while off.
  - `Flags/`: three flags made from the flask, 256×160. The game puts anything in a mod's `Flags` folder in its flag picker.

## The toolbar animation

ToolbarControl's `SetTexture` reads the image from disk and makes a new texture on every change, and never frees the old one, so animating through it would leak. Instead the 38px frames are read once (`Icons.StockFrame`) and handed straight to ToolbarControl's own button object (`stockButton`). Blizzy's toolbar looks images up in KSP's texture cache, so it gets each frame's name through `SetTexture`, with the 38px name held on frame 0 so ToolbarControl doesn't reload it.

## Without ToolbarController or ClickThroughBlocker

Neither is a hard dependency, so the DLL has no `KSPAssemblyDependency`: with one listed and missing, KSP wouldn't load the mod at all.

- **ToolbarController missing:** no toolbar button, so no settings window. Experiments still run, on `PluginData/settings.cfg`. At the main menu the mod writes that file if it isn't there yet, and a message says the mod still works on it.
- **ClickThroughBlocker missing:** the notes are a plain Unity window, so clicks on them also reach the game behind them. ToolbarController needs ClickThroughBlocker, so without it there's no button or settings window either.

Every call into ToolbarController or ClickThroughBlocker is in `Bridge`, each in its own `NoInlining` method that only runs once that mod is known to be loaded. No other class names their types, not even in a field: the runtime couldn't load such a class with them missing, and `Sampler` would never start. That's why `Sampler` keeps the button as a plain `MonoBehaviour`.

## Build

```powershell
powershell -File build.ps1
```

This finds KSP in your Steam libraries and compiles against it with the .NET Framework compiler that comes with Windows. For a copy outside Steam, add `-Ksp "<your KSP folder>"`. ToolbarController and ClickThroughBlocker have to be installed in that game for the build, even though players can do without them. Add `-Install` to copy the mod into that game's GameData. Installing never overwrites `PluginData`, so players keep their settings.

Publishing a release on GitHub also uploads its zip to CurseForge, with the release notes as the changelog (`.github/workflows/curseforge.yml`).

## How experiments are run

It never builds a result itself. Stock experiments are described here; other mods follow below. With the results window off (the default), an experiment runs through KSP's `gatherData`, the routine staging uses, without the window. With it on, it runs through its own `DeployExperiment`, exactly what a click does, and its result opens in the game's results window. Either way it runs only after passing the same checks a click would:

- the experiment's Deploy button is active
- the situation and biome allow it
- the facility level allows it
- it isn't shielded
- it isn't cooling down
- its crew and control requirements are met
- any EVA situation is valid

On top of those, it never runs an experiment worth less than the minimum (one-shot experiments can have a higher one of their own), and never runs a second copy of a subject already on board, in a container, or being sent home. KSP takes a result off the transmitter's queue when it starts sending it, and only adds its science when it's all sent, so the mod checks both the queue and the transmitter's `commStream`. Other mods' antennas don't have those, so what the mod hands them is remembered until they stop being busy. The row still shows what a copy would earn. That figure applies KSP's formula from `ResearchAndDevelopment.GetScienceValue` once per copy, since each copy earns less than the one before. It also skips subjects the player discarded on that craft, unless the craft's "ask again" choices allow them.

"Send results home" uses the antenna `ScienceUtil.GetBestTransmitter` picks, only when its `CanTransmit()` says there's a connection, so RemoteTech's antennas follow RemoteTech's rules. Each result is valued as the results window values it: its transmit value times 1 plus CommNet's science bonus for the signal strength, capped at what bringing it home earns. The game only sets that bonus when a result's window opens, and a result that never had one has a bonus of 0, which the radio sends for nothing. So the mod writes the bonus into each result before handing the batch to the antenna's `TransmitData`. The batch is whatever the charge allows, counted in whole packets as KSP charges for them. A result that doesn't fit waits without holding up the rest.

"Stop time warp" drops the stock rate to 1× (which also covers BetterTimeWarp, since it only re-scales the stock rates), cancels the stock warp-to, and aborts MechJeb's Warp Helper by reflection if MechJeb is installed. MechJeb's autopilots give up their own warp when someone else drops the rate.

Other mods, all through reflection:

- **DMagic** and parts built on DMagic's ModuleScienceAnimateGeneric are recognised by their public `canConduct()`, `gatherScienceData(bool)`, `getSituation()` and `getBiome(ExperimentSituations)`. `canConduct()` is asked quietly before running. The subject comes from their own situation and biome, or from their API's `getAsteroidSubject` near an asteroid; without that, asteroid results are left to the player. Quiet runs call `gatherScienceData(true)`; loud ones press the button.
- **Station Science** (`StationScience.StationExperiment`) runs once `Finished()` says it's full. Quiet runs do what its own Deploy does: `DeployChecks()`, the game's `gatherData`, then `currentStatus = Storage`. Starting an experiment is never done for the player.
- **SCANsat** (`SCANexperiment`) is valued from its own private `getAvailableScience()`, then run through `gatherScienceData(silent)`.
- **Unsupported** experiments are any other `ModuleScienceExperiment` subclass. They need "Run unsupported mod experiments" on, a real experiment definition, the stock value checks, and a visible (`guiActive`) Deploy button, which is then invoked exactly as a click. Every run that isn't stock is watched: if no result shows up within 30 s (in the experiment, aboard, in a transmitter or already earned), that module is left alone for 5 minutes.
- Results held by any experiment are counted through `IScienceDataContainer`, since modded modules re-implement it rather than override.

Planet packs need nothing: situations come from `ScienceUtil.GetExperimentSituation`, biomes from the body's own biome map (or `landedAt`), and values from the subject, so Kopernicus bodies and Kerbal Konstructs launch sites behave like stock ones. No body is named anywhere.

Discards are caught by wrapping each results-window page's `OnDiscardData` callback, which the Discard button reads when it's clicked. Collecting uses `ModuleScienceContainer.StoreData`, what Collect uses, and skips any result still waiting on a results-window page. Cleaning uses the lab's `CleanModulesEvent`.
