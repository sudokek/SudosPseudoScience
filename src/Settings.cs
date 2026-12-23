using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace SudosPseudoScience
{
	// Every toggle lives here. By default they're shared by every save, in
	// GameData/SudosPseudoScience/PluginData/settings.cfg, which can be edited by hand too.
	// A save can keep its own instead: then they're stored in that save's file (see SaveSettings) and the shared
	// file is left alone. The window's position and its folded categories are always shared.
	public static class Settings
	{
		public const string NODE = "SUDOS_PSEUDO_SCIENCE";

		// Run experiments automatically. Right-click the toolbar button to flip it.
		public static bool Enabled;
		// An experiment only runs if its result is worth at least this much science.
		public static float MinScience;
		// Seconds between looks at the vessel.
		public static float Interval;
		// Run experiments that only work once (Mystery Goo, Materials Bay).
		public static bool OneShot;
		// Only run those if the result is worth at least OneShotLeast, so they aren't used up where they earn little.
		// MinScience still counts too.
		public static bool OneShotLimit;
		public static float OneShotLeast;
		// Move results out of experiments into a science container, so they can run again elsewhere.
		public static bool Collect;
		// Also move one-shot results. The game then marks those experiments used up until they're cleaned.
		public static bool CollectOneShot;
		// Ask a crewed science lab to clean used-up experiments. It costs the lab's usual resources.
		public static bool LabClean;
		// Send results home by radio, the way the Transmit button does, when sending earns at least TransmitMin percent
		// of what bringing them home would.
		public static bool Transmit;
		// 1 to 100: the least a result sent home may earn, as a percent of what bringing it home would earn.
		public static float TransmitMin;
		// Also send results of one-shot experiments (Mystery Goo, Materials Bay), wherever they're kept.
		public static bool TransmitOneShot;
		// 0 to 100: a send only starts if the batteries still hold at least this percent of their capacity after it.
		public static float TransmitReserve;
		// Restore used-up experiments (Mystery Goo, Materials Bay) while a scientist is aboard, as a scientist's Restore on
		// EVA does, without going outside.
		public static bool Restore;
		// Run a copy of a result for a crewed lab that hasn't studied it yet, even if it's worth nothing to R&D, and give it
		// to the lab. Never one-shot experiments.
		public static bool LabCopies;
		// Run what an active contract asks for, even below the minimum science; for a survey, even as a second copy.
		public static bool Contracts;
		// While switched off, still look, and say when there's new science: a line by the toolbar button, a blink of
		// the button and the sound.
		public static bool AlertWhenOff;
		// A short chime for new science, run or ready, at most every few seconds.
		public static bool Sound;
		// Run unsupported mod experiments: experiments from mods this one has no built-in support for, run by pressing their own button,
		// so their own code and checks run. Only ones that give real science. Their own window always opens.
		public static bool Unsupported;
		// Run a kerbal's experiments (EVA report, surface sample, EVA kit) while on EVA.
		public static bool Eva;
		// On EVA, not while the kerbal is on a ladder or tumbling.
		public static bool EvaGroundOnly;
		// Drop out of time warp when there's new science to take.
		public static bool StopWarp;
		// Open the game's own results window for each result, as if the player had run it: keep it, send it home or
		// discard it there. Off (the default): results stay in the experiment quietly, and Messages tells the player.
		public static bool ResultsWindow;
		// A few fading lines beside the toolbar button for the science just run (see Notes).
		public static bool Messages;
		// Also a line, once and without the sound, for a result that isn't run because it's worth less than MinScience.
		public static bool MessagesUnder;
		// Experiments switched off, by experiment id (e.g. crewReport, mysteryGoo).
		public static readonly HashSet<string> Disabled = new HashSet<string>();

		public static float WindowX = 220f;
		public static float WindowY = 120f;
		// The window's categories that are folded away, by name. Always shared, like the window's position.
		public static readonly HashSet<string> Folded = new HashSet<string>();

		// True while the loaded save keeps its own settings.
		public static bool PerSave { get; private set; }

		static bool loaded;
		static bool dirty;
		// The shared settings as last read or written, so a save with its own never changes them.
		static ConfigNode shared;

		static Settings()
		{
			ResetRules();
		}

		public static string FilePath
		{
			get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/SudosPseudoScience/PluginData/settings.cfg"); }
		}

		static void ResetRules()
		{
			Enabled = true;
			MinScience = 1f;
			Interval = 1f;
			OneShot = true;
			OneShotLimit = false;
			OneShotLeast = 10f;
			Unsupported = false;
			Collect = true;
			CollectOneShot = false;
			LabClean = false;
			Transmit = false;
			TransmitMin = 100f;
			TransmitOneShot = false;
			TransmitReserve = 20f;
			Restore = false;
			LabCopies = false;
			Contracts = false;
			AlertWhenOff = true;
			Sound = true;
			Eva = true;
			EvaGroundOnly = true;
			StopWarp = false;
			ResultsWindow = false;
			Messages = true;
			MessagesUnder = false;
			Disabled.Clear();
		}

		// Sets every rule from a node; anything it lacks goes back to its default.
		public static void ReadRules(ConfigNode n)
		{
			ResetRules();
			n.TryGetValue("enabled", ref Enabled);
			n.TryGetValue("minScience", ref MinScience);
			n.TryGetValue("interval", ref Interval);
			n.TryGetValue("oneShot", ref OneShot);
			n.TryGetValue("oneShotLimit", ref OneShotLimit);
			n.TryGetValue("oneShotLeast", ref OneShotLeast);
			n.TryGetValue("unsupportedMods", ref Unsupported);
			n.TryGetValue("collect", ref Collect);
			n.TryGetValue("collectOneShot", ref CollectOneShot);
			n.TryGetValue("labClean", ref LabClean);
			n.TryGetValue("transmit", ref Transmit);
			n.TryGetValue("transmitMin", ref TransmitMin);
			n.TryGetValue("transmitOneShot", ref TransmitOneShot);
			n.TryGetValue("transmitReserve", ref TransmitReserve);
			n.TryGetValue("restore", ref Restore);
			n.TryGetValue("labCopies", ref LabCopies);
			n.TryGetValue("contracts", ref Contracts);
			n.TryGetValue("alertWhenOff", ref AlertWhenOff);
			n.TryGetValue("sound", ref Sound);
			n.TryGetValue("eva", ref Eva);
			n.TryGetValue("evaGroundOnly", ref EvaGroundOnly);
			n.TryGetValue("stopWarp", ref StopWarp);
			n.TryGetValue("resultsWindow", ref ResultsWindow);
			n.TryGetValue("messages", ref Messages);
			n.TryGetValue("messagesUnder", ref MessagesUnder);
			string off = "";
			if (n.TryGetValue("disabled", ref off))
			{
				foreach (string id in off.Split(new char[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
					Disabled.Add(id);
			}
			MinScience = Mathf.Clamp(MinScience, 0f, 100f);
			OneShotLeast = Mathf.Clamp(OneShotLeast, 1f, 500f);
			Interval = Mathf.Clamp(Interval, 0.25f, 10f);
			TransmitMin = Mathf.Clamp(Mathf.Round(TransmitMin), 1f, 100f);
			TransmitReserve = Mathf.Clamp(Mathf.Round(TransmitReserve), 0f, 100f);
		}

		public static void WriteRules(ConfigNode n)
		{
			n.AddValue("enabled", Enabled);
			n.AddValue("minScience", MinScience.ToString("0.##"));
			n.AddValue("interval", Interval.ToString("0.##"));
			n.AddValue("oneShot", OneShot);
			n.AddValue("oneShotLimit", OneShotLimit);
			n.AddValue("oneShotLeast", OneShotLeast.ToString("0.##", CultureInfo.InvariantCulture));
			n.AddValue("unsupportedMods", Unsupported);
			n.AddValue("collect", Collect);
			n.AddValue("collectOneShot", CollectOneShot);
			n.AddValue("labClean", LabClean);
			n.AddValue("transmit", Transmit);
			n.AddValue("transmitMin", TransmitMin.ToString("0", CultureInfo.InvariantCulture));
			n.AddValue("transmitOneShot", TransmitOneShot);
			n.AddValue("transmitReserve", TransmitReserve.ToString("0", CultureInfo.InvariantCulture));
			n.AddValue("restore", Restore);
			n.AddValue("labCopies", LabCopies);
			n.AddValue("contracts", Contracts);
			n.AddValue("alertWhenOff", AlertWhenOff);
			n.AddValue("sound", Sound);
			n.AddValue("eva", Eva);
			n.AddValue("evaGroundOnly", EvaGroundOnly);
			n.AddValue("stopWarp", StopWarp);
			n.AddValue("resultsWindow", ResultsWindow);
			n.AddValue("messages", Messages);
			n.AddValue("messagesUnder", MessagesUnder);
			List<string> off = new List<string>(Disabled);
			off.Sort();
			n.AddValue("disabled", string.Join(",", off.ToArray()));
		}

		public static void MarkDirty()
		{
			dirty = true;
		}

		// Reads the shared file, once a session. Its rules apply unless the loaded save keeps its own.
		public static void Load()
		{
			if (loaded)
				return;
			loaded = true;
			ConfigNode file = null;
			bool noted = false;
			if (File.Exists(FilePath))
			{
				try
				{
					noted = File.ReadAllText(FilePath).Contains(HEADER);
				}
				catch (Exception)
				{
				}
				ConfigNode root = ConfigNode.Load(FilePath);
				if (root != null)
					file = root.GetNode(NODE);
			}
			LoadFile(file);
			// The file always carries its notes: written now if it's missing, or from before they were added.
			if (!noted)
				Save();
		}

		// At the main menu: writes the file with its defaults if it isn't there yet, so it can be edited before the first
		// flight. It's read again when a save loads, so edits made before that still count.
		public static void CreateIfMissing()
		{
			if (loaded || File.Exists(FilePath))
				return;
			Load();
			loaded = false;
		}

		static void LoadFile(ConfigNode file)
		{
			if (file != null)
			{
				file.TryGetValue("windowX", ref WindowX);
				file.TryGetValue("windowY", ref WindowY);
				string folded = "";
				if (file.TryGetValue("folded", ref folded))
				{
					foreach (string name in folded.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
						Folded.Add(name.Trim());
				}
			}
			if (PerSave)
			{
				// A save's own rules are already in place: read the shared ones aside.
				shared = file != null ? file : new ConfigNode(NODE);
				return;
			}
			if (file != null)
				ReadRules(file);
			shared = new ConfigNode(NODE);
			WriteRules(shared);
		}

		// The loaded save keeps its own settings: these, from its save file.
		public static void UseSave(ConfigNode rules)
		{
			Load();
			PerSave = true;
			ReadRules(rules);
		}

		// The loaded save uses the shared settings.
		public static void UseShared()
		{
			Load();
			PerSave = false;
			ReadRules(shared);
		}

		// The window's switch. Turning it on starts the save's own settings from the current ones;
		// turning it off goes back to the shared ones.
		public static void SetPerSave(bool own)
		{
			if (own == PerSave)
				return;
			if (own)
			{
				SaveIfDirty();
				PerSave = true;
			}
			else
			{
				UseShared();
			}
		}

		public static void SaveIfDirty()
		{
			if (dirty)
				Save();
		}

		// Writes the shared file: the shared rules, the window's position and its folded categories. It's written by
		// hand rather than with ConfigNode.Save, so every line keeps its note for anyone editing the file.
		public static void Save()
		{
			dirty = false;
			Load();
			if (!PerSave)
			{
				shared = new ConfigNode(NODE);
				WriteRules(shared);
			}
			List<string> folded = new List<string>(Folded);
			folded.Sort();
			StringBuilder b = new StringBuilder();
			b.AppendLine(HEADER);
			b.AppendLine("// These are shared by every save that doesn't keep its own. Edit this file with KSP closed: the game");
			b.AppendLine("// rewrites it whenever a setting changes in the mod's window, notes and all.");
			b.AppendLine("// Switches are True or False, and numbers use a dot for decimals. A line that's missing uses its default.");
			b.AppendLine(NODE);
			b.AppendLine("{");
			Line(b, "enabled", "True", "Run experiments automatically: the main switch.");
			Heading(b, "Running");
			Line(b, "minScience", "1", "Minimum science per experiment: one runs only if its result is worth at least this much. 0 to 100.");
			Line(b, "interval", "1", "Seconds between looks for new science. 0.25 to 10.");
			Line(b, "oneShot", "True", "Run one-shot experiments, such as Mystery Goo and the Materials Bay. Each runs once.");
			Line(b, "oneShotLimit", "False", "Only run one-shot experiments worth at least oneShotLeast, so they aren't used up where they earn little.");
			Line(b, "oneShotLeast", "10", "What a one-shot experiment's result must be worth while oneShotLimit is True. minScience still counts too. 1 to 500.");
			Line(b, "unsupportedMods", "False", "Run unsupported mod experiments: experiments from mods without built-in support, run by pressing their own button. Only real science; their own window always opens.");
			Line(b, "eva", "True", "Run experiments on EVA: EVA reports, surface samples and EVA kit experiments.");
			Line(b, "evaGroundOnly", "True", "On EVA, not while the kerbal is on a ladder or tumbling.");
			Line(b, "contracts", "False", "Run what active contracts ask for, even below the minimum science; for a survey, even as a second copy.");
			Heading(b, "Results");
			Line(b, "resultsWindow", "False", "Open the game's results window for each result, to keep, send home or discard it there. False: results stay in the experiment quietly.");
			Line(b, "collect", "True", "Move results into a science container with the game's own collect, so experiments can run again.");
			Line(b, "collectOneShot", "False", "Move one-shot results too. The game then marks those experiments used up until they're cleaned.");
			Line(b, "transmit", "False", "Send results home by radio, as the Transmit button does, when it earns at least transmitMin percent of bringing them home.");
			Line(b, "transmitMin", "100", "Minimum return to send: what sending a result home must earn, as a percent of bringing it home. 1 to 100.");
			Line(b, "transmitOneShot", "False", "Send one-shot results too, such as Mystery Goo and the Materials Bay, wherever they're kept.");
			Line(b, "transmitReserve", "20", "Keep at least this much charge: a send only starts if the batteries still hold this percent of their capacity after it. 0 to 100.");
			Line(b, "labClean", "False", "Ask a crewed lab to clean used experiments. It costs the lab's usual resources.");
			Line(b, "restore", "False", "Restore used experiments, such as Mystery Goo, while a scientist is aboard, as a scientist's Restore on EVA does.");
			Line(b, "labCopies", "False", "Run copies of results for a crewed lab that hasn't studied them, even if worth nothing to R&D, and give them to it.");
			Heading(b, "Alerts");
			Line(b, "messages", "True", "Show messages: a line beside the toolbar button for each experiment run, fading on its own.");
			Line(b, "messagesUnder", "False", "Also show a message, once and with no sound, for a result that isn't run because it's worth less than minScience.");
			Line(b, "stopWarp", "False", "Stop time warp when there's new science to take, from any warp mod too.");
			Line(b, "alertWhenOff", "True", "While switched off, say when there's new science: a line by the toolbar button, a blink of the button and the sound.");
			Line(b, "sound", "True", "Play a short chime for new science, run or ready, at most every few seconds.");
			Heading(b, "This vessel");
			Note(b, "Experiments switched off, by id, separated by commas. Stock ids: crewReport, evaReport, surfaceSample,");
			Note(b, "mysteryGoo, mobileMaterialsLab, temperatureScan, barometerScan, seismicScan, gravityScan, atmosphereAnalysis,");
			Line(b, "disabled", "", "infraredTelescope, magnetometer, evaScience. Experiments from other mods have their own ids.");
			Heading(b, "Window");
			Value(b, "windowX", Mathf.Round(WindowX).ToString(CultureInfo.InvariantCulture), "220 and 120",
				"Where the settings window sits on screen, in pixels from the left (windowX) and from the top (windowY).");
			Value(b, "windowY", Mathf.Round(WindowY).ToString(CultureInfo.InvariantCulture), "120", null);
			Value(b, "folded", string.Join(",", folded.ToArray()), "",
				"Categories folded away in the window, separated by commas: vessel, running, results, alerts, general; notes is the recent science list by the toolbar button.");
			b.AppendLine("}");
			b.AppendLine("// The toolbar choice isn't here: ToolbarController keeps it with its other buttons.");
			try
			{
				Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
				File.WriteAllText(FilePath, b.ToString());
			}
			catch (Exception e)
			{
				Debug.LogWarning("[SudosPseudoScience] Couldn't save settings: " + e.Message);
			}
		}

		const string HEADER = "// Sudo's Pseudo Science settings.";

		static void Heading(StringBuilder b, string name)
		{
			b.AppendLine();
			b.Append("\t// ---- ").Append(name).AppendLine(" ----");
		}

		// One shared rule, with its note and its default.
		static void Line(StringBuilder b, string key, string fallback, string note)
		{
			string value = shared.GetValue(key);
			Value(b, key, value != null ? value : fallback, fallback, note);
		}

		static void Value(StringBuilder b, string key, string value, string fallback, string note)
		{
			if (note != null)
				b.Append("\t// ").Append(note).Append(" Default: ").AppendLine(fallback.Length > 0 ? fallback : "empty");
			b.Append("\t").Append(key).Append(" = ").AppendLine(value);
		}

		static void Note(StringBuilder b, string text)
		{
			b.Append("\t// ").AppendLine(text);
		}
	}
}
