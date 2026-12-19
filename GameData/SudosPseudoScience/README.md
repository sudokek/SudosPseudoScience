# Sudo's Pseudo Science

Runs your science experiments automatically, by the game's own rules. It only does what you could do yourself with a click, at the moment you could do it.

For Kerbal Space Program 1.12. Needs **ToolbarController** and **ClickThroughBlocker** (both on CKAN).

## What you see

Each time it runs an experiment, a line appears beside the toolbar button with what the result is worth (**Show messages**). Each line fades away on its own a few seconds after it appears, and isn't shown again. While your mouse is over the list, they all stay, new ones too. The small arrow by the newest line folds the list down to that line. The result stays in the experiment, as if you'd run it and kept it.

If you'd rather choose for each one, switch on **Open the game's results window**. Each result then opens in the game's own window, the same as if you'd clicked the experiment yourself, and you keep it, send it home or discard it there. Until you choose, the mod leaves that result alone. While a result is waiting in that window, the mod never moves it into a container.

## What it won't do

- **Take a result you already have.** It never runs a second copy of a result that's already aboard, in a container, or being sent home. The game pays less for each copy: a second Mystery Goo at the launch pad earns about 0.7 science after the first one's 3.0, and it uses up a canister. The window shows what a copy would earn, so you can run one yourself if it's worth it to you.
- **Take a result worth less than your minimum.**
- **Run a result you discarded again** on that craft, unless you tell that craft to ask again. See [Results you discard](#results-you-discard).
- **Cheat.** Experiments run through the game's own code, the same way clicking them does:
  - **Surface samples** need a kerbal on EVA with their feet on the ground, and the facility upgrade the game asks for.
  - **Mystery Goo and the Materials Bay** run once. Using one again takes a scientist or a lab to clean it, as in the stock game.
  - **Labs** are never sped up. It can ask a crewed lab to clean experiments, which costs the lab its usual resources.
  - **Shielded parts and crew:** an experiment inside a closed bay or fairing waits until it's open. Crew requirements, cooldowns and the EVA experiments kit all count.
- **Run unsupported mods' experiments**, unless you switch on **Run unsupported mod experiments**. See [Other mods](#other-mods).

## Other mods

- **Planet packs** (Kopernicus, OPM and the rest) need nothing extra. Situations, biomes and what a result is worth all come from the game, so new planets, moons and launch sites work like stock ones.
- **DMagic Orbital Science**, **DMagic's animated science parts** (used by many part packs), **Station Science** and **SCANsat** are built in and treated like stock experiments: the same settings apply, and the window never names them. Station Science experiments run once they've collected everything they need; starting one stays up to you. SCANsat's analysis runs once enough of the body is mapped to be worth your minimum.
- **Run unsupported mod experiments** covers every other mod's experiments. It only touches experiments the game knows as real science, worth at least your minimum by the stock rules, and only presses a button you could see and press yourself, so the mod's own code and checks run. Their own window always opens. One that gives nothing is left alone for 5 minutes. Off by default.

## The toolbar button

- **Click** to open the window.
- **Right-click** to switch automatic science on or off. While it's on, the wizard's flask sparkles and bubbles. While it's off, it sits still.
- With Blizzy's toolbar (from the Toolbar Continued mod) installed, the button can sit on the stock toolbar, Blizzy's, or both. Choose under **Toolbar button** in the window's General category, or in ToolbarController's own settings. Both places change the same setting. Without it, the choice doesn't appear: the button is on the stock toolbar.

## The window

**Run experiments automatically** sits at the top: the main switch, with a line saying what's happening. Below it are five categories. Click a category's heading to fold it away. The window remembers which ones you folded, in every save. Every setting has a tooltip in the window, and every slider has a box beside it showing its value as you move it. You can also type a value in that box. An indented setting only matters while the one above it is on, and is greyed out otherwise.

**This vessel**

- Every experiment aboard, with what it's doing right now and why, 5 at a time with a thin scrollbar for the rest. Its box switches that kind of experiment off everywhere, for example to keep crew reports manual.
- **Discarded on this craft:** this craft's own choices for results you discard on it. See [Results you discard](#results-you-discard).

**Running**

| Setting | Default | What it does |
|---|---|---|
| Minimum science per experiment | 1.0 | Runs an experiment only if its result is worth at least this much. The slider moves by 0.1 below 1 and by 0.5 above, up to 20; type up to 100. |
| Look for new science every | 1 s | How often it checks the vessel. The slider goes up to 5 s; type up to 10. |
| Run one-shot experiments | on | Mystery Goo, the Materials Bay and similar experiments, each once. |
| Run unsupported mod experiments | off | Experiments from mods without built-in support. See [Other mods](#other-mods). |
| Run experiments on EVA | on | EVA reports, surface samples and EVA kit experiments. |
| ↳ Not while on a ladder or tumbling | on | Waits until the kerbal lets go of the ladder and is upright again. |

**Results**

| Setting | Default | What it does |
|---|---|---|
| Open the game's results window | off | Each result opens the game's own window, so you keep it, send it home or discard it. Off: results stay in the experiment quietly. |
| Move results into a science container | on | Uses the game's collect, so experiments can run again in the next biome. |
| ↳ Move one-shot results too | off | The game then marks those experiments used up until they're cleaned. |
| Clean used experiments in a crewed lab | off | Uses the lab's own Clean Experiments, which costs its resources. |

**Alerts**

| Setting | Default | What it does |
|---|---|---|
| Show messages | on | A line beside the toolbar button for each experiment run, fading on its own. |
| Stop time warp for new science | off | Drops out of warp when there's new science here. That includes warp from BetterTimeWarp and similar mods, the stock "warp to", and MechJeb's warp helper. |

**General**

| Setting | Default | What it does |
|---|---|---|
| This save keeps its own settings | off | Gives this save its own copy of the settings. See below. |
| Toolbar button | Stock | Stock, Blizzy's or both. Only shown with Blizzy's toolbar installed. Saved by ToolbarController with its other buttons, not in this mod's settings. |

## Results you discard

When you discard a result in the game's results window, the craft it was on remembers it, whether you or the mod ran the experiment. With **Open the game's results window** off, you can still open a result with the part's Review Data and discard it there. Each craft has its own choices, under **This vessel**:

| Choice | Default | What it does |
|---|---|---|
| Ask again about results discarded here | off | Off: that craft never runs a result you discarded again. You can still run it yourself. |
| After *a set time* of game time | on | Once that much game time has passed (5 minutes to an hour; the slider moves in 5-minute steps, and any whole number of minutes can be typed; 5 minutes to start with), the craft offers the result again, as long as it's worth at least what it was. |
| As soon as it's worth more | on | The craft offers the result again right away once it would earn more than it did, for example after a copy aboard is gone. |

The two "ask again" choices can both be on. What each craft remembers goes in the save, one short line per craft, and only for craft that have something to remember. Lines for craft that no longer exist are dropped.

## Shared or per-save settings

By default, settings are shared by all your saves. They're kept in `GameData/SudosPseudoScience/PluginData/settings.cfg`, which you can also edit by hand, with KSP closed. Each line has a note saying what it does.

Switch on **This save keeps its own settings** to give one save its own:

- It starts as a copy of the current settings.
- From then on, the main switch, the experiment switches and the settings in Running, Results and Alerts apply to that save only. The shared settings and your other saves don't change.
- Its settings are kept in its save file, so they go with the save. Reverting a flight or loading an older quicksave brings back the settings that save had then.
- Switching it off puts the save back on the shared settings.

The window's position, its folded categories and the toolbar choice are always shared.

Everything the mod writes into a save starts with `sps_`. Anything else is ignored, so a save from an older version simply uses the shared settings.

Sandbox games have no science, so it does nothing there.
