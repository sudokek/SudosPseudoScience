# Sudo's Pseudo Science: source

A KSP 1.12.5 mod that runs science experiments automatically, by the game's own rules. The player-facing README is [GameData/SudosPseudoScience/README.md](GameData/SudosPseudoScience/README.md).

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
  - `Icons.cs` holds the toolbar icon's frames.
- `art/source/`: the wizard's flask, made with PixelLab (`wizard_38.png`) and shrunk for Blizzy's toolbar (`wizard_24.png`).
- `art/make_icons.ps1` animates the flask into `GameData/SudosPseudoScience/Icons/`: 12 frames each at 38px and 24px while on (sparkles twinkle, bubbles rise), and one still frame each while off. It also strips the label PixelLab drew on the flask, filling it with liquid.
- `art/candidates/`: every version PixelLab made, for picking a different one.
- `art/make_preview.ps1` writes `art/preview.html`, the icon animating at the mod's speed with an on/off switch.
- `GameData/SudosPseudoScience/`: what goes into the game's GameData folder.

## The toolbar animation

ToolbarControl's `SetTexture` reads the image from disk and makes a new texture on every change, and never frees the old one, so animating through it would leak. Instead the stock frames are read once (`Icons.StockFrame`) and handed straight to ToolbarControl's stock button. Blizzy's toolbar looks images up in the game's own cache, so it gets each frame's name through `SetTexture`, with the stock name held on frame 0 so ToolbarControl doesn't reload it.

## Build

```powershell
powershell -File build.ps1
```

This compiles against your own KSP install with the .NET Framework compiler that comes with Windows. Pass `-Ksp "<KSP folder>"` if the game isn't at `D:\Games\steamapps\common\Kerbal Space Program`, and `-Install` to copy the mod into the game's GameData. Installing never overwrites `PluginData`, so players keep their settings.

## How it stays honest

It never builds a result itself. Stock experiments are described here; other mods follow below. With the results window off (the default), an experiment runs through the game's own `gatherData`, the routine staging uses, without the window. With it on, it runs through its own `DeployExperiment`, exactly what a click does, and its result opens in the game's results window. Either way it runs only after passing the same checks a click would:

- the experiment's Deploy button is active
- the situation and biome allow it
- the facility level allows it
- it isn't shielded
- it isn't cooling down
- its crew and control requirements are met
- any EVA situation is valid

On top of those, it never runs an experiment worth less than the minimum, and never runs a second copy of a subject already on board, in a container, or queued in a transmitter. The row still shows what a copy would earn. That figure applies the game's own formula from `ResearchAndDevelopment.GetScienceValue` once per copy, since each copy earns less than the one before. It also skips subjects the player discarded on that craft, unless the craft's "ask again" choices allow them.

"Stop time warp" drops the stock rate to 1× (which also covers BetterTimeWarp, since it only re-scales the stock rates), cancels the stock warp-to, and aborts MechJeb's Warp Helper by reflection if MechJeb is installed. MechJeb's autopilots give up their own warp when someone else drops the rate.

Other mods, all through reflection:

- **DMagic** and parts built on DMagic's ModuleScienceAnimateGeneric are recognised by their public `canConduct()`, `gatherScienceData(bool)`, `getSituation()` and `getBiome(ExperimentSituations)`. `canConduct()` is asked quietly before running. The subject comes from their own situation and biome, or from their API's `getAsteroidSubject` near an asteroid; without that, asteroid results are left to the player. Quiet runs call `gatherScienceData(true)`; loud ones press the button.
- **Station Science** (`StationScience.StationExperiment`) runs once `Finished()` says it's full. Quiet runs do what its own Deploy does: `DeployChecks()`, the game's `gatherData`, then `currentStatus = Storage`. Starting an experiment is never done for the player.
- **SCANsat** (`SCANexperiment`) is valued from its own private `getAvailableScience()`, then run through `gatherScienceData(silent)`.
- **Unsupported** experiments are any other `ModuleScienceExperiment` subclass. They need "Run unsupported mod experiments" on, a real experiment definition, the stock value checks, and a visible (`guiActive`) Deploy button, which is then invoked exactly as a click. Every run that isn't stock is watched: if no result shows up within 30 s (in the experiment, aboard, in a transmitter or already earned), that module is left alone for 5 minutes.
- Results held by any experiment are counted through `IScienceDataContainer`, since modded modules re-implement it rather than override.

Planet packs need nothing: situations come from `ScienceUtil.GetExperimentSituation`, biomes from the body's own biome map (or `landedAt`), and values from the subject, so Kopernicus bodies and Kerbal Konstructs launch sites behave like stock ones. No body is named anywhere.

Discards are caught by wrapping each results-window page's `OnDiscardData` callback, which the Discard button reads when it's clicked. Collecting uses `ModuleScienceContainer.StoreData`, the game's own collect, and skips any result still waiting on a results-window page. Cleaning uses the lab's `CleanModulesEvent`.
