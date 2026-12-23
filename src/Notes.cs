using System.Collections.Generic;
using UnityEngine;

namespace SudosPseudoScience
{
	// "Show messages": a line beside the toolbar button for each result run, newest nearest the top. Every line fades
	// on its own timer, a few seconds after it appeared, and once it has faded away it's gone. The timers wait while
	// the mouse is over the list. The small arrow by the
	// newest line folds the list down to that line; that's remembered with the window's folded categories.
	public static class Notes
	{
		const float SHOW = 6f;
		const float FADE = 2f;
		const int ID = 0x48530C2;
		public const string FOLD = "notes";
		const string GREEN = "#8fe08f";
		const string AMBER = "#e0b45c";

		class Note
		{
			public string Text;
			public string Plain;
			public float At;
		}

		static readonly List<Note> notes = new List<Note>();
		static Rect area;
		static float lastDraw;
		static bool besideButton;
		static GUIStyle text;
		static GUIStyle shade;
		static GUIStyle arrow;
		static float madeAt;
		static float line;
		static float gap;
		static float arrowWidth;

		public static bool Any
		{
			get { return notes.Count > 0; }
		}

		public static void Add(string what, float value)
		{
			Add(what, value.ToString("0.0") + " science");
		}

		// A line with its own ending in green, such as "sending 4.0 science" or "restored".
		public static void Add(string what, string tail)
		{
			Add(what, tail, GREEN);
		}

		// A result left alone because it's worth less than the minimum: in amber, so it doesn't look like one that ran.
		public static void AddUnder(string what, float value)
		{
			Add(what, value.ToString("0.0") + " science, under your minimum", AMBER);
		}

		static void Add(string what, string tail, string color)
		{
			Note n = new Note();
			n.Text = what + "  <color=" + color + ">" + tail + "</color>";
			n.Plain = what + "  " + tail;
			n.At = Time.unscaledTime;
			notes.Insert(0, n);
		}

		static bool Folded
		{
			get { return Settings.Folded.Contains(FOLD); }
		}

		static int Shown
		{
			get { return Folded ? Mathf.Min(1, notes.Count) : notes.Count; }
		}

		// How much a line still shows, 'age' seconds after it appeared.
		static float Alpha(float age)
		{
			return age < SHOW ? 1f : Mathf.Clamp01(1f - (age - SHOW) / FADE);
		}

		// 'button' is the toolbar button on screen, in GUI coordinates. 'beside': the toolbar runs down the right edge,
		// so the lines sit to the button's left, going down; otherwise they sit above the button, going up.
		public static void Draw(Rect button, bool beside)
		{
			float now = Time.unscaledTime;
			notes.RemoveAll(delegate(Note n) { return now - n.At >= SHOW + FADE; });
			if (notes.Count == 0)
				return;
			MakeStyles();
			besideButton = beside;
			float widest = 0f;
			for (int i = 0; i < Shown; i++)
				widest = Mathf.Max(widest, text.CalcSize(new GUIContent(notes[i].Plain)).x);
			float width = widest + gap + arrowWidth;
			float height = Shown * line;
			area = beside
				? new Rect(button.xMin - 10f - width, button.yMin, width, height)
				: new Rect(button.xMax - width, button.yMin - 6f - height, width, height);
			if (area.x < 4f)
				area.x = 4f;
			// While the mouse is over the list every line's timer waits, new ones too, and any already fading show
			// fully again. Off the list, each picks up its own timer where it left off.
			// Capped, since nothing is drawn while the UI is hidden or there are no lines.
			float paused = Mathf.Clamp(now - lastDraw, 0f, 0.25f);
			lastDraw = now;
			if (area.Contains(Event.current.mousePosition))
				foreach (Note n in notes)
					n.At = Mathf.Min(now, Mathf.Max(n.At + paused, now - SHOW));
			// A window, so a click on the arrow doesn't reach the game behind it.
			Bridge.Window(ID, area, Panel, GUIStyle.none);
		}

		static void Panel(int id)
		{
			float now = Time.unscaledTime;
			int shown = Shown;
			float textRight = area.width - arrowWidth - gap;
			Color was = GUI.color;
			for (int i = 0; i < shown; i++)
			{
				Note n = notes[i];
				float alpha = Alpha(now - n.At);
				// Above the button the newest line is the one nearest it, at the bottom.
				float y = (besideButton ? i : shown - 1 - i) * line;
				Vector2 size = text.CalcSize(new GUIContent(n.Plain));
				Rect r = new Rect(textRight - size.x, y, size.x, line);
				GUI.color = new Color(0f, 0f, 0f, alpha * 0.9f);
				GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), n.Plain, shade);
				GUI.color = new Color(1f, 1f, 1f, alpha);
				GUI.Label(r, n.Text, text);
				if (i > 0)
					continue;
				// The arrow, by the newest line, folds the list down to that line or opens it again.
				GUI.color = new Color(1f, 1f, 1f, alpha * 0.8f);
				if (GUI.Button(new Rect(textRight + gap, y, arrowWidth, line), Folded ? "▸" : "▾", arrow))
				{
					if (Folded)
						Settings.Folded.Remove(FOLD);
					else
						Settings.Folded.Add(FOLD);
					Settings.MarkDirty();
				}
			}
			GUI.color = was;
		}

		// Sized by the game's UI scale, and remade if that changes.
		static void MakeStyles()
		{
			float scale = GameSettings.UI_SCALE;
			if (text != null && madeAt == scale)
				return;
			madeAt = scale;
			text = new GUIStyle(HighLogic.Skin.label);
			text.fontSize = Mathf.RoundToInt(14f * scale);
			text.fontStyle = FontStyle.Bold;
			text.wordWrap = false;
			text.richText = true;
			text.alignment = TextAnchor.UpperLeft;
			text.padding = new RectOffset(0, 0, 0, 0);
			text.margin = new RectOffset(0, 0, 0, 0);
			text.normal.textColor = Color.white;
			shade = new GUIStyle(text);
			shade.richText = false;
			arrow = new GUIStyle(text);
			arrow.richText = false;
			arrow.alignment = TextAnchor.UpperCenter;
			arrow.hover.textColor = new Color(0.56f, 0.88f, 0.56f);
			line = text.CalcHeight(new GUIContent("Ag"), 1000f) + 2f;
			gap = Mathf.Round(6f * scale);
			arrowWidth = arrow.CalcSize(new GUIContent("▾")).x + 2f;
		}
	}
}
