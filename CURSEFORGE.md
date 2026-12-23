# Sudo's Pseudo Science

You know the routine. Land somewhere new, right-click the pod, crew report. Right-click the goo, observe the goo. Right-click the other goo. Somewhere around your fortieth Mun hop you forget one, take off, and that science is gone.

Sudo's Pseudo Science does the clicking for you. Whenever there's science worth taking, it runs the experiment just like you would, keeps the result, and puts a short note beside the toolbar button saying what it got. If you'd rather decide each one yourself, flip one switch and KSP's results window pops up instead, so you can keep, transmit, or toss every result.

The name's a joke. The science isn't. It doesn't cheat:

- It only does what you could do yourself, right then. Experiments run the same way as when you click them. Crew requirements, closed bays and fairings, cooldowns, facility upgrades and EVA situations all still count.

- No duplicates. If a result is already on board, in a container, or on its way home by radio, it's left alone. The window still tells you what a second copy would be worth, in case you want it anyway. The only exceptions are ones you switch on, for a survey contract or a crewed lab.

- No junk. You set how much science an experiment has to be worth before it runs. If you'd still like to know about the smaller ones, there's a switch that shows a note for each, with no sound, so you can run it yourself.

- One-shot experiments stay one-shot. Goo and Materials Bays run once, and resetting them still takes a scientist or a lab. You can give them a higher minimum of their own, so your Goo isn't used up on the launch pad for 3 science. There's an opt-in switch that lets a scientist reset them from inside the craft instead of going on EVA.

## What else it does

- Moves results into a science container the same way the Collect button does, so your experiments are ready again in the next biome. Some parts, like many crew pods, only take results from a kerbal on EVA, and it respects that.

- Runs EVA reports and surface samples for the kerbal you're controlling, once they're off the ladder and back on their feet.

- Remembers what you discard. Toss a result and that craft won't offer it again. Or tell that craft to ask again after a while (5 minutes to an hour of game time), or as soon as the result is worth more.

- Can send results home by radio, the same way the Transmit button does. You pick the minimum return worth sending, how much battery charge to keep, and whether one-shot results go too.

- Can ask a crewed lab to clean used experiments (at the lab's usual cost), and can run copies for a lab that hasn't studied them yet, then hand them over.

- Can run what your contracts ask for, like survey readings at their waypoints, even when they're worth little. Contract Configurator's science contracts count too.

- Can drop you out of time warp when there's something new to take, including warp from BetterTimeWarp and MechJeb's warp helper.

- Works with planet packs out of the box, and has built-in support for DMagic Orbital Science, Station Science and SCANsat. With Kerbalism, it switches Kerbalism's experiments on and lets Kerbalism handle the rest. For other mods' experiments there's a switch to run them too: off by default, it presses their own button, only for real science, and always shows their window.

- Shares one set of settings across all your saves. Flip one switch to give a save its own.

## The button

A little wizard's flask on the toolbar. It sparkles and bubbles while the mod is on, and sits still while it's off. While it's off, it can still blink, chime and leave a note when there's science ready for you to take yourself. Click it for settings, right-click to switch the mod on or off. If you have Blizzy's toolbar, the button can go there too, or only there.

## Requirements

- KSP 1.12.5

- ToolbarController and ClickThroughBlocker, for the toolbar button and settings window. Both are on CKAN.

Without them it still works, using the settings in GameData/SudosPseudoScience/PluginData/settings.cfg. First launch will give you default settings.

## Installing

Drop the SudosPseudoScience folder into your GameData folder.

## Good to know

- It never speeds up labs or makes results out of thin air.

- Inspired by KerboKatz's Automated Science Sampler, and written from scratch.