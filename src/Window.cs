using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SudosPseudoScience
{
	// The settings window: the main switch on top, then five categories that fold: This vessel, Running, Results,
	// Alerts and General. Every slider has a box beside it showing its value as it moves; a value can be typed there too.
	public class Window
	{
		const int ID = 0x48530C1;
		const float WIDTH = 460f;
		const float INDENT = 22f;
		const string FIELD = "sps_";
		const string LOCK = "SudosPseudoScienceTyping";
		static readonly GUIContent[] toolbars = {
			new GUIContent("ToolbarController", "ToolbarController shows the button."),
			new GUIContent("Blizzy's", "Blizzy's toolbar."),
			new GUIContent("Both", "ToolbarController and Blizzy's toolbar.")
		};

		public bool Visible;
		readonly Sampler sampler;
		Rect rect;
		// The experiment list shows ROWS at a time; 'first' is the top row shown.
		const int ROWS = 5;
		const float LANE = 10f;
		const float BAR = 3f;
		int first;
		bool dragging;
		// The experiment list's columns: the name, then what it's doing.
		const float NAME = 170f;
		const float STATUS = 214f;
		readonly Dictionary<string, string> fitted = new Dictionary<string, string>();
		GUIStyle good;
		GUIStyle dim;
		GUIStyle small;
		GUIStyle heading;
		GUIStyle number;
		GUIStyle field;
		static bool locked;
		// What's being typed in each number box until it's done, so typing "0." doesn't turn into "0" under the cursor.
		readonly Dictionary<string, string> typing = new Dictionary<string, string>();

		public Window(Sampler sampler)
		{
			this.sampler = sampler;
			rect = new Rect(Settings.WindowX, Settings.WindowY, WIDTH, 0f);
		}

		public void Draw()
		{
			if (!Visible)
			{
				LockKeys(false);
				return;
			}
			GUI.skin = Look.Skin;
			MakeStyles();
			// The title is drawn by Body, on the title bar that's part of the window's own picture.
			rect = Bridge.LayoutWindow(ID, rect, Body, WIDTH);
			if (rect.x != Settings.WindowX || rect.y != Settings.WindowY)
			{
				Settings.WindowX = rect.x;
				Settings.WindowY = rect.y;
				Settings.MarkDirty();
			}
		}

		void MakeStyles()
		{
			good = Look.Good;
			dim = Look.Dim;
			small = Look.Small;
			heading = Look.Heading;
			number = Look.Unit;
			field = Look.Field;
		}

		void Body(int id)
		{
			// A click anywhere, Enter or Escape finishes typing in a number box; a click on a box starts it again.
			Event e = Event.current;
			if (e.type == EventType.MouseDown || (e.type == EventType.KeyDown &&
				(e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Escape)))
				GUIUtility.keyboardControl = 0;
			GUI.Label(new Rect(0f, 0f, rect.width, Look.TITLE), Mod.NAME, Look.Title);
			GUILayout.BeginVertical();

			bool on = Look.Check(Settings.Enabled, new GUIContent("Run experiments automatically", "Right-click the toolbar button to flip this too."));
			if (on != Settings.Enabled)
				sampler.SetEnabled(on);
			GUILayout.Label(sampler.Headline, small);

			if (Section("This vessel", "vessel"))
				ThisVessel();
			if (Section("Running", "running"))
				Running();
			if (Section("Results", "results"))
				Results();
			if (Section("Alerts", "alerts"))
				Alerts();
			// Folded away entirely when it has nothing to show.
			if ((SudosPseudoScienceSave.Instance != null || BlizzyAvailable()) && Section("General", "general"))
				General();

			GUILayout.Space(4f);
			GUILayout.Label(GUI.tooltip, small, GUILayout.Height(30f));
			GUILayout.BeginHorizontal();
			GUILayout.Label(Mod.AUTHOR + " | " + Mod.NAME + " | V" + Mod.VERSION, Look.Footer);
			GUILayout.FlexibleSpace();
			if (GUILayout.Button("Close", GUILayout.Width(90f)))
				sampler.HideWindow();
			GUILayout.EndHorizontal();

			GUILayout.EndVertical();
			// While a number is being typed, keys go to the box, not to the vessel.
			string focused = GUI.GetNameOfFocusedControl();
			LockKeys(!string.IsNullOrEmpty(focused) && focused.StartsWith(FIELD));
			GUI.DragWindow();
		}

		public static void LockKeys(bool on)
		{
			if (on == locked)
				return;
			locked = on;
			if (on)
				InputLockManager.SetControlLock(ControlTypes.KEYBOARDINPUT, LOCK);
			else
				InputLockManager.RemoveControlLock(LOCK);
		}

		// A category's heading: click it to fold or unfold what's under it. Which ones are folded is remembered in the
		// shared settings file, for every save.
		bool Section(string name, string key)
		{
			bool open = !Settings.Folded.Contains(key);
			if (GUILayout.Button((open ? "▾  " : "▸  ") + name, heading))
			{
				open = !open;
				if (open)
					Settings.Folded.Remove(key);
				else
					Settings.Folded.Add(key);
				Settings.MarkDirty();
				rect.height = 0f;
			}
			return open;
		}

		// Every experiment aboard with what it's doing, then this craft's own choices for results discarded on it.
		void ThisVessel()
		{
			if (sampler.Rows.Count == 0)
			{
				GUILayout.Label("No experiments aboard.", dim);
			}
			else
			{
				// ROWS at a time, with a thin scrollbar at the right for the rest; the mouse wheel scrolls it too.
				int count = sampler.Rows.Count;
				int most = Mathf.Max(0, count - ROWS);
				first = Mathf.Clamp(first, 0, most);
				GUILayout.BeginHorizontal();
				GUILayout.BeginVertical();
				for (int i = first; i < count && i < first + ROWS; i++)
				{
					Row row = sampler.Rows[i];
					GUILayout.BeginHorizontal();
					bool rowOn = !Settings.Disabled.Contains(row.Id);
					bool now = Look.Check(rowOn, new GUIContent("", "Switch " + row.Title + " on or off everywhere."), GUILayout.Width(22f));
					if (now != rowOn)
					{
						if (now)
							Settings.Disabled.Remove(row.Id);
						else
							Settings.Disabled.Add(row.Id);
						Changed();
					}
					// Names and reasons too long for their column end in "...", the whole of them in the tooltip.
					string title = Fit(row.Title, dim, NAME);
					GUILayout.Label(new GUIContent(title, title == row.Title ? row.Part : row.Title + ", " + row.Part), dim, GUILayout.Width(NAME));
					GUIStyle look = row.Good ? good : dim;
					string status = Fit(row.Status, look, STATUS);
					GUILayout.Label(new GUIContent(status, status == row.Status ? null : row.Status), look, GUILayout.Width(STATUS));
					GUILayout.EndHorizontal();
				}
				GUILayout.EndVertical();
				Rect lane = GUILayoutUtility.GetRect(LANE, LANE, GUILayout.Width(LANE), GUILayout.ExpandHeight(true));
				GUILayout.EndHorizontal();
				if (most > 0)
					ThinBar(GUILayoutUtility.GetLastRect(), lane, count, most);
			}
			if (Settings.Disabled.Count > 0 && GUILayout.Button("Switch every experiment back on"))
			{
				Settings.Disabled.Clear();
				Changed();
			}
			CraftChoices();
		}

		// 'text' cut short with "..." so it fits 'width'. Remembered, since the same names come back every frame.
		string Fit(string text, GUIStyle style, float width)
		{
			string done;
			if (text == null)
				return "";
			if (fitted.TryGetValue(text, out done))
				return done;
			done = text;
			if (style.CalcSize(new GUIContent(text)).x > width)
			{
				int n = text.Length - 1;
				while (n > 1 && style.CalcSize(new GUIContent(text.Substring(0, n) + "...")).x > width)
					n--;
				done = text.Substring(0, n).TrimEnd() + "...";
			}
			if (fitted.Count > 300)
				fitted.Clear();
			fitted[text] = done;
			return done;
		}

		// A thin bar drawn at the middle of 'lane', easy to ignore. The whole lane catches the mouse so it's still easy
		// to grab; the wheel scrolls anywhere over 'list'.
		void ThinBar(Rect list, Rect lane, int count, int most)
		{
			Event e = Event.current;
			Rect track = new Rect(lane.center.x - BAR / 2f, lane.y + 2f, BAR, lane.height - 4f);
			float span = Mathf.Max(track.height * ROWS / count, 12f);
			if (e.type == EventType.Repaint)
			{
				Color was = GUI.color;
				GUI.color = new Color(1f, 1f, 1f, 0.12f);
				GUI.DrawTexture(track, Texture2D.whiteTexture);
				GUI.color = new Color(1f, 1f, 1f, 0.45f);
				GUI.DrawTexture(new Rect(track.x, track.y + (track.height - span) * first / most, BAR, span), Texture2D.whiteTexture);
				GUI.color = was;
			}
			if (!Input.GetMouseButton(0))
				dragging = false;
			if (e.type == EventType.MouseDown && e.button == 0 && lane.Contains(e.mousePosition))
				dragging = true;
			if (dragging && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
			{
				float f = Mathf.Clamp01((e.mousePosition.y - track.y - span / 2f) / Mathf.Max(1f, track.height - span));
				first = Mathf.RoundToInt(f * most);
				e.Use();
			}
			if (e.type == EventType.MouseUp)
				dragging = false;
			if (e.type == EventType.ScrollWheel && list.Contains(e.mousePosition))
			{
				first = Mathf.Clamp(first + (e.delta.y > 0f ? 1 : -1), 0, most);
				e.Use();
			}
		}

		// This craft's own choices for results discarded on it. They're kept with the save, one short line per craft.
		void CraftChoices()
		{
			if (!Sampler.ScienceGame())
				return;
			Craft craft = Craft.Of(FlightGlobals.ActiveVessel);
			if (craft == null)
				return;
			GUILayout.Space(4f);
			GUILayout.Label("Discarded on this craft", small);
			craft.AskAgain = CraftToggle(craft.AskAgain, "Ask again about results discarded here",
				"Off: a result you discard in the results window is never run again on this craft. " +
				"On: this craft offers it again, by the choices below. Each craft keeps its own choices.");
			bool was = GUI.enabled;
			GUILayout.BeginHorizontal();
			GUILayout.Space(INDENT);
			GUILayout.BeginVertical();
			GUI.enabled = was && craft.AskAgain;
			string wait = Craft.Duration(craft.WaitMinutes * 60f);
			craft.AfterWait = CraftToggle(craft.AfterWait, "After " + wait + " of game time",
				"Once that much game time has passed, the result is offered again, as long as it's worth at least what it was when you discarded it.");
			GUI.enabled = was && craft.AskAgain && craft.AfterWait;
			// The slider moves in 5-minute steps; any whole number of minutes in range can be typed.
			float minutes = Number("wait", craft.WaitMinutes, Craft.WAIT_LEAST, Craft.WAIT_MOST, Craft.WAIT_LEAST, Craft.WAIT_MOST,
				delegate(float m) { return Mathf.Round(m / 5f) * 5f; }, "0", "min");
			minutes = Mathf.Round(minutes);
			if (minutes != craft.WaitMinutes)
			{
				craft.WaitMinutes = minutes;
				sampler.ScanSoon();
			}
			GUI.enabled = was && craft.AskAgain;
			craft.WhenWorthMore = CraftToggle(craft.WhenWorthMore, "As soon as it's worth more",
				"Offered again right away once it would earn more than when you discarded it, such as after a copy aboard is gone.");
			GUI.enabled = was;
			GUILayout.EndVertical();
			GUILayout.EndHorizontal();
		}

		void Running()
		{
			if (KerbalismHooks.Active)
				GUILayout.Label("Kerbalism runs science in this game: its experiments are switched on and left on, and Kerbalism keeps and sends " +
					"their results. The settings below are for all other science.", small);
			GUILayout.Label(new GUIContent("Minimum science per experiment", "An experiment runs only if its result is worth at least this much."), dim);
			// The slider moves by 0.1 below 1 and by 0.5 above it. Anything up to 100 can be typed.
			float min = Number("min", Settings.MinScience, 0f, 20f, 0f, 100f,
				delegate(float m) { return m < 1f ? Mathf.Round(m * 10f) / 10f : Mathf.Round(m * 2f) / 2f; }, "0.0#", null);
			if (min != Settings.MinScience)
			{
				Settings.MinScience = min;
				Changed();
			}
			GUILayout.Label(new GUIContent("Look for new science every", "How often it checks the vessel."), dim);
			// The slider moves by a quarter second up to 5 s; anything from 0.25 to 10 can be typed.
			float every = Number("every", Settings.Interval, 0.25f, 5f, 0.25f, 10f,
				delegate(float s) { return Mathf.Round(s * 4f) / 4f; }, "0.##", "s");
			if (every != Settings.Interval)
			{
				Settings.Interval = Mathf.Max(0.25f, every);
				Changed();
			}
			Toggle(ref Settings.OneShot, "Run one-shot experiments",
				"Mystery Goo, the Materials Bay and other experiments that only work once. Each runs at the first place its result is worth your minimum.");
			OneShotLimit();
			Toggle(ref Settings.Unsupported, "Run unsupported mod experiments",
				"Experiments this mod doesn't know: presses their own button, only for real science worth the minimum. Their window always opens.");
			Toggle(ref Settings.Eva, "Run experiments on EVA",
				"EVA reports, surface samples and EVA kit experiments, on the kerbal you're controlling.");
			Sub(ref Settings.EvaGroundOnly, Settings.Eva, "Not while on a ladder or tumbling",
				"Waits until the kerbal has let go of the ladder and is upright again, on the ground or floating free.");
			Toggle(ref Settings.Contracts, "Run what contracts need",
				"Runs what an active contract asks for here even below the minimum science: a survey's experiment at its waypoint, " +
				"even as a second copy, and one result for a contract that wants science from this place brought home.");
		}

		// On one row under "Run one-shot experiments": a switch, then the slider and number box it turns on.
		void OneShotLimit()
		{
			bool was = GUI.enabled;
			GUILayout.BeginHorizontal();
			GUILayout.Space(INDENT);
			GUI.enabled = was && Settings.OneShot;
			Toggle(ref Settings.OneShotLimit, "Only if worth at least",
				"Saves one-shot experiments for a result worth at least this much, so Mystery Goo isn't used up on the launch pad for 3 science. " +
				"The minimum above still counts too.");
			GUI.enabled = was && Settings.OneShot && Settings.OneShotLimit;
			// The slider moves by 1. Anything up to 500 can be typed.
			float least = Number("oneshot", Settings.OneShotLeast, 1f, 50f, 1f, 500f, delegate(float m) { return Mathf.Round(m); }, "0.##", null);
			if (least != Settings.OneShotLeast)
			{
				Settings.OneShotLeast = least;
				Changed();
			}
			GUI.enabled = was;
			GUILayout.EndHorizontal();
		}

		void Results()
		{
			Toggle(ref Settings.ResultsWindow, "Open the game's results window",
				"Each result opens KSP's results window, as if you'd run it yourself: keep it, send it home or discard it there. " +
				"Nothing is moved into a container while its window is open. Off: results stay in the experiment quietly. " +
				"Unsupported mod experiments always open their own window.");
			Toggle(ref Settings.Collect, "Move results into a science container",
				"Uses KSP's Collect, so experiments can run again in the next biome. A container never takes a second copy of a result.");
			Sub(ref Settings.CollectOneShot, Settings.Collect, "Move one-shot results too",
				"The game then marks those experiments used up until a scientist or a lab cleans them.");
			Toggle(ref Settings.Transmit, "Send results home",
				"Sends results home by radio as the Transmit button does, through the best antenna with a connection home, one send at a time. " +
				"Only results that sending earns at least the minimum return for; the rest stay aboard to be brought home.");
			bool was = GUI.enabled;
			GUILayout.BeginHorizontal();
			GUILayout.Space(INDENT);
			GUILayout.BeginVertical();
			GUI.enabled = was && Settings.Transmit;
			GUILayout.Label(new GUIContent("Minimum return to send", "What sending a result home must earn, as a percent of what bringing it home would. " +
				"100%: only results that lose nothing by radio, such as crew and EVA reports."), dim);
			float least = Number("send", Settings.TransmitMin, 1f, 100f, 1f, 100f, delegate(float m) { return Mathf.Round(m); }, "0", "%");
			if (Mathf.Round(least) != Settings.TransmitMin)
			{
				Settings.TransmitMin = Mathf.Round(least);
				Changed();
			}
			GUILayout.Label(new GUIContent("Keep at least this much charge", "A send only starts if the batteries still hold this share of their capacity after it, " +
				"so sending never flattens them. Anything that needs more charge than that waits."), dim);
			float keep = Number("charge", Settings.TransmitReserve, 0f, 100f, 0f, 100f, delegate(float m) { return Mathf.Round(m); }, "0", "%");
			if (Mathf.Round(keep) != Settings.TransmitReserve)
			{
				Settings.TransmitReserve = Mathf.Round(keep);
				Changed();
			}
			Toggle(ref Settings.TransmitOneShot, "Send one-shot results too",
				"Mystery Goo, the Materials Bay and other experiments that only work once, wherever their results are kept. Off: those stay aboard to be brought home.");
			if (Settings.Transmit && sampler.Sending.Length > 0)
				GUILayout.Label(sampler.Sending, small);
			GUI.enabled = was;
			GUILayout.EndVertical();
			GUILayout.EndHorizontal();
			Toggle(ref Settings.LabClean, "Clean used experiments in a crewed lab",
				"Uses the lab's own Clean Experiments: it needs the lab's scientists aboard and spends its usual resources.");
			Toggle(ref Settings.Restore, "Restore used experiments with a scientist aboard",
				"Does what a scientist's Restore does on EVA, from inside the craft, while anyone aboard has a scientist's skill. For experiments " +
				"emptied by moving or sending their results: see \"Move one-shot results too\" and \"Send one-shot results too\".");
			Toggle(ref Settings.LabCopies, "Run copies for a crewed lab",
				"Runs a result a crewed lab aboard hasn't studied yet, even if it's worth nothing to R&D, and gives it to the lab, as the results window's " +
				"lab button does. The lab turns it into science over time. Never one-shot experiments.");
		}

		void Alerts()
		{
			Toggle(ref Settings.Messages, "Show messages",
				"A few lines beside the toolbar button for the science just run. They fade on their own.");
			Sub(ref Settings.MessagesUnder, Settings.Messages, "Also for results under your minimum",
				"Results worth less than your minimum science aren't run. This shows one line for each, with no sound, so you can run it yourself.");
			Toggle(ref Settings.StopWarp, "Stop time warp for new science",
				"Drops out of warp when an experiment would earn science here.");
			Toggle(ref Settings.AlertWhenOff, "When switched off, say when science is ready",
				"While \"Run experiments automatically\" is off, it still looks, and new science here gets a line by the toolbar button, " +
				"a blink of the button and the sound, so you can run it yourself.");
			Toggle(ref Settings.Sound, "Play a sound for new science",
				"A short chime when science is run, or ready while switched off. At most once every few seconds, at the game's interface volume.");
		}

		void General()
		{
			if (SudosPseudoScienceSave.Instance != null)
			{
				bool own = Look.Check(Settings.PerSave, new GUIContent("This save keeps its own settings",
					"On: this window's settings apply to this save only, kept in its save file. Off: they're shared by all saves. On starts from the current settings."));
				if (own != Settings.PerSave)
				{
					Settings.SetPerSave(own);
					Changed();
				}
			}
			ToolbarChoice();
		}

		// Which toolbar shows the button. It's ToolbarController's own setting, so its settings window agrees.
		// Only there while Blizzy's toolbar is installed: without it, ToolbarController is the only choice. The choices get
		// a row of their own, so "ToolbarController" fits on its button.
		void ToolbarChoice()
		{
			if (!BlizzyAvailable())
				return;
			GUILayout.Space(2f);
			GUILayout.Label(new GUIContent("Toolbar button", "Which toolbar shows this button. ToolbarController's own settings change it too."), dim);
			bool stock = Bridge.StockActive();
			bool blizzy = Bridge.BlizzyActive();
			int now = stock && blizzy ? 2 : blizzy ? 1 : stock ? 0 : -1;
			int pick = GUILayout.Toolbar(now, toolbars, Look.Choice);
			if (pick != now && pick >= 0)
				sampler.UseToolbars(pick != 1, pick != 0);
		}

		// Blizzy's toolbar, as ToolbarController sees it. The window only opens from ToolbarController's button, but the
		// check comes first anyway.
		static bool BlizzyAvailable()
		{
			return Optional.Toolbar && Bridge.BlizzyAvailable();
		}

		// A slider with a box at its right end that shows its value as it moves. The slider snaps to its steps between
		// 'least' and 'most'; the box takes any number typed between 'typedLeast' and 'typedMost'.
		float Number(string name, float value, float least, float most, float typedLeast, float typedMost,
			Func<float, float> snap, string format, string unit)
		{
			GUILayout.BeginHorizontal();
			float onSlider = Mathf.Clamp(value, least, most);
			float slid = GUILayout.HorizontalSlider(onSlider, least, most, GUILayout.ExpandWidth(true));
			if (slid != onSlider)
			{
				value = Mathf.Clamp(snap(slid), least, most);
				typing.Remove(name);
			}
			string control = FIELD + name;
			bool focused = GUI.GetNameOfFocusedControl() == control;
			string shown;
			if (!focused || !typing.TryGetValue(name, out shown))
				shown = value.ToString(format, CultureInfo.InvariantCulture);
			GUI.SetNextControlName(control);
			string typed = GUILayout.TextField(shown, 6, field, GUILayout.Width(48f));
			if (typed != shown)
			{
				typing[name] = typed;
				float parsed;
				if (float.TryParse(typed.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
					value = Mathf.Clamp(parsed, typedLeast, typedMost);
			}
			if (!focused && GUI.GetNameOfFocusedControl() != control)
				typing.Remove(name);
			GUILayout.Label(unit != null ? unit : "", number, GUILayout.Width(26f));
			GUILayout.EndHorizontal();
			return value;
		}

		void Toggle(ref bool value, string label, string tip)
		{
			bool now = Look.Check(value, new GUIContent(label, tip));
			if (now != value)
			{
				value = now;
				Changed();
			}
		}

		// An indented setting that only matters while the one above it is on; greyed out otherwise.
		void Sub(ref bool value, bool parent, string label, string tip)
		{
			bool was = GUI.enabled;
			GUILayout.BeginHorizontal();
			GUILayout.Space(INDENT);
			GUI.enabled = was && parent;
			Toggle(ref value, label, tip);
			GUI.enabled = was;
			GUILayout.EndHorizontal();
		}

		bool CraftToggle(bool value, string label, string tip)
		{
			bool now = Look.Check(value, new GUIContent(label, tip));
			if (now != value)
			{
				sampler.ScanSoon();
				rect.height = 0f;
			}
			return now;
		}

		void Changed()
		{
			Settings.MarkDirty();
			sampler.ScanSoon();
			rect.height = 0f;
		}
	}
}
