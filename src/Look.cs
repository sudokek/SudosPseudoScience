using UnityEngine;

namespace SudosPseudoScience
{
	// The settings window's own flat look, drawn in code so there are no image files: a dark panel with a title bar and
	// thin edges, square checkboxes, slim sliders, small number boxes and a bar behind each category's heading.
	// Made once and kept across scenes.
	public static class Look
	{
		public const float BOX = 14f;
		public const float TITLE = 27f;

		static readonly Color Back = C(0x1d2326), Edge = C(0x4a5458), TitleBar = C(0x2b3337), Bright = C(0xe8ece9),
			Text = C(0xc9d1cc), Faint = C(0x8b9691), Green = C(0x8fe08f), LightGreen = C(0xb8f5b8), Bar = C(0x283034),
			BarHover = C(0x323c40), ButtonBack = C(0x2b3337), ButtonEdge = C(0x5b6669), ButtonHover = C(0x36403f),
			ButtonOn = C(0x4a5a5e), FieldBack = C(0x11161a), Unchecked = C(0x7c8783), UncheckedHover = C(0xa9b4ae),
			Track = C(0x3a4448);

		static GUISkin skin;
		public static GUIStyle Title, Heading, Dim, Good, Small, Unit, Field, Toggle, Box, Footer, Choice;

		public static GUISkin Skin
		{
			get
			{
				if (skin == null)
					Make();
				return skin;
			}
		}

		// A checkbox: its box drawn at the left, the label after it. Hovering lights both up.
		public static bool Check(bool value, GUIContent content, params GUILayoutOption[] options)
		{
			Rect r = GUILayoutUtility.GetRect(content, Toggle, options);
			bool now = GUI.Toggle(r, value, content, Toggle);
			if (Event.current.type == EventType.Repaint)
			{
				Rect box = new Rect(r.x, r.y + Mathf.Round((r.height - BOX) / 2f), BOX, BOX);
				Box.Draw(box, GUI.enabled && r.Contains(Event.current.mousePosition), false, now, false);
			}
			return now;
		}

		static void Make()
		{
			skin = ScriptableObject.CreateInstance<GUISkin>();
			skin.hideFlags = HideFlags.HideAndDontSave;
			skin.font = HighLogic.Skin.font;

			GUIStyle label = Style(13, Text);
			skin.label = label;
			Dim = Style(12, Faint);
			Dim.clipping = TextClipping.Clip;
			Good = Style(12, Green);
			Good.clipping = TextClipping.Clip;
			Small = Style(11, Faint);
			Small.wordWrap = true;
			Small.alignment = TextAnchor.UpperLeft;
			Unit = Style(12, Green);
			Unit.margin = new RectOffset(4, 0, 3, 0);
			Footer = Style(11, Faint);
			Footer.stretchWidth = false;
			Footer.margin = new RectOffset(2, 2, 7, 3);
			Title = Style(13, Bright);
			Title.fontStyle = FontStyle.Bold;
			Title.alignment = TextAnchor.MiddleCenter;

			Heading = Style(12, Bright);
			Heading.fontStyle = FontStyle.Bold;
			Heading.normal.background = PanelTexture(12, 12, 3f, 0f, Bar, Bar);
			Heading.hover.background = PanelTexture(12, 12, 3f, 0f, BarHover, BarHover);
			Heading.active.background = Heading.hover.background;
			Heading.hover.textColor = Heading.active.textColor = Bright;
			Heading.border = new RectOffset(4, 4, 4, 4);
			Heading.padding = new RectOffset(6, 6, 3, 4);
			Heading.margin = new RectOffset(0, 0, 9, 3);

			Toggle = Style(13, Text);
			Toggle.onNormal.textColor = Text;
			Toggle.hover.textColor = Toggle.onHover.textColor = Bright;
			Toggle.active.textColor = Toggle.onActive.textColor = Bright;
			Toggle.padding = new RectOffset((int)BOX + 7, 0, 2, 2);
			Toggle.margin = new RectOffset(0, 4, 2, 2);
			Toggle.stretchWidth = false;
			skin.toggle = Toggle;

			Box = new GUIStyle();
			Box.normal.background = CheckBox(Unchecked, false);
			Box.hover.background = Box.active.background = CheckBox(UncheckedHover, false);
			Box.onNormal.background = CheckBox(Green, true);
			Box.onHover.background = Box.onActive.background = CheckBox(LightGreen, true);

			GUIStyle button = Style(12, Bright);
			button.alignment = TextAnchor.MiddleCenter;
			button.normal.background = PanelTexture(12, 12, 3f, 1f, ButtonBack, ButtonEdge);
			button.hover.background = PanelTexture(12, 12, 3f, 1f, ButtonHover, ButtonEdge);
			button.active.background = PanelTexture(12, 12, 3f, 1f, ButtonOn, ButtonEdge);
			button.onNormal.background = button.onHover.background = button.onActive.background = button.active.background;
			button.hover.textColor = button.active.textColor = Bright;
			button.onNormal.textColor = button.onHover.textColor = button.onActive.textColor = Bright;
			button.border = new RectOffset(4, 4, 4, 4);
			button.padding = new RectOffset(14, 14, 4, 5);
			button.margin = new RectOffset(2, 2, 3, 3);
			skin.button = button;
			// A row of choices: buttons with less padding at the sides, so a long name fits.
			Choice = new GUIStyle(button);
			Choice.padding = new RectOffset(6, 6, 4, 5);

			Field = Style(12, Green);
			Field.alignment = TextAnchor.MiddleRight;
			Field.normal.background = PanelTexture(12, 12, 3f, 1f, FieldBack, Edge);
			Field.hover.background = PanelTexture(12, 12, 3f, 1f, FieldBack, ButtonEdge);
			Field.focused.background = Field.onFocused.background = PanelTexture(12, 12, 3f, 1f, FieldBack, Green);
			Field.hover.textColor = Field.focused.textColor = Field.onFocused.textColor = Green;
			Field.border = new RectOffset(4, 4, 4, 4);
			Field.padding = new RectOffset(5, 5, 3, 3);
			Field.margin = new RectOffset(6, 0, 0, 0);
			Field.fixedHeight = 22f;
			Field.clipping = TextClipping.Clip;
			Field.stretchWidth = false;
			skin.textField = Field;

			GUIStyle slider = new GUIStyle();
			slider.normal.background = Make(12, 16, delegate(float x, float y) { return Fade(Track, Cover(Rounded(x, y, 0f, 6f, 12f, 10f, 2f))); });
			slider.border = new RectOffset(3, 3, 0, 0);
			slider.fixedHeight = 16f;
			slider.padding = new RectOffset(0, 0, 1, 1);
			slider.margin = new RectOffset(2, 4, 3, 3);
			skin.horizontalSlider = slider;
			GUIStyle thumb = new GUIStyle();
			thumb.normal.background = PanelTexture(14, 14, 7f, 1.5f, TitleBar, Faint);
			thumb.hover.background = PanelTexture(14, 14, 7f, 1.5f, TitleBar, Green);
			thumb.active.background = PanelTexture(14, 14, 7f, 1.5f, ButtonOn, Green);
			thumb.fixedWidth = 14f;
			thumb.fixedHeight = 14f;
			skin.horizontalSliderThumb = thumb;

			// The title bar is part of the window's picture: its top TITLE pixels, then a line, then the body.
			GUIStyle window = new GUIStyle();
			window.normal.background = window.onNormal.background = Make(24, 40, delegate(float x, float y)
			{
				Color fill = y < TITLE ? TitleBar : y < TITLE + 1f ? Edge : Back;
				return Panel(x, y, 24f, 40f, 6f, 1f, fill, Edge);
			});
			window.border = new RectOffset(7, 7, (int)TITLE + 3, 7);
			window.padding = new RectOffset(12, 12, (int)TITLE + 8, 10);
			skin.window = window;

			skin.box = new GUIStyle();
			skin.settings.cursorColor = Green;
			skin.settings.selectionColor = new Color(Green.r, Green.g, Green.b, 0.35f);
		}

		static Color C(int rgb)
		{
			return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
		}

		static GUIStyle Style(int size, Color color)
		{
			GUIStyle s = new GUIStyle();
			s.fontSize = size;
			s.normal.textColor = color;
			s.wordWrap = false;
			s.richText = false;
			s.alignment = TextAnchor.MiddleLeft;
			s.margin = new RectOffset(2, 2, 1, 1);
			return s;
		}

		// Pictures are painted pixel by pixel, top-down; edges are smoothed by how much of each pixel a shape covers.
		delegate Color Paint(float x, float y);

		static Texture2D Make(int w, int h, Paint paint)
		{
			Texture2D t = new Texture2D(w, h, TextureFormat.ARGB32, false);
			t.hideFlags = HideFlags.HideAndDontSave;
			t.wrapMode = TextureWrapMode.Clamp;
			t.filterMode = FilterMode.Bilinear;
			Color[] pixels = new Color[w * h];
			for (int y = 0; y < h; y++)
				for (int x = 0; x < w; x++)
					pixels[(h - 1 - y) * w + x] = paint(x + 0.5f, y + 0.5f);
			t.SetPixels(pixels);
			t.Apply();
			return t;
		}

		static Texture2D PanelTexture(int w, int h, float radius, float edge, Color fill, Color line)
		{
			return Make(w, h, delegate(float x, float y) { return Panel(x, y, w, h, radius, edge, fill, line); });
		}

		// A rounded panel 'w' by 'h' filled with 'fill', with an 'edge'-wide line of colour 'line' around it.
		static Color Panel(float x, float y, float w, float h, float radius, float edge, Color fill, Color line)
		{
			float outer = Cover(Rounded(x, y, 0f, 0f, w, h, radius));
			float inner = edge > 0f ? Cover(Rounded(x, y, edge, edge, w - edge, h - edge, Mathf.Max(0f, radius - edge))) : 1f;
			Color c = Color.Lerp(line, fill, inner);
			c.a *= outer;
			return c;
		}

		// A square outline, with a check mark in it when 'check'.
		static Texture2D CheckBox(Color color, bool check)
		{
			return Make((int)BOX, (int)BOX, delegate(float x, float y)
			{
				float ring = Cover(Rounded(x, y, 0.5f, 0.5f, 13.5f, 13.5f, 3f)) - Cover(Rounded(x, y, 2f, 2f, 12f, 12f, 1.5f));
				float mark = 0f;
				if (check)
					mark = Cover(Mathf.Min(Segment(x, y, 3.8f, 7.2f, 6.1f, 9.6f), Segment(x, y, 6.1f, 9.6f, 10.3f, 4.5f)) - 0.85f);
				return Fade(color, Mathf.Max(ring, mark));
			});
		}

		// Distance from a point to a rounded rectangle's edge: below zero inside it.
		static float Rounded(float x, float y, float left, float top, float right, float bottom, float radius)
		{
			float qx = Mathf.Abs(x - (left + right) / 2f) - ((right - left) / 2f - radius);
			float qy = Mathf.Abs(y - (top + bottom) / 2f) - ((bottom - top) / 2f - radius);
			float ox = Mathf.Max(qx, 0f);
			float oy = Mathf.Max(qy, 0f);
			return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
		}

		static float Segment(float x, float y, float ax, float ay, float bx, float by)
		{
			float vx = bx - ax;
			float vy = by - ay;
			float t = Mathf.Clamp01(((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy));
			float dx = x - (ax + t * vx);
			float dy = y - (ay + t * vy);
			return Mathf.Sqrt(dx * dx + dy * dy);
		}

		static float Cover(float distance)
		{
			return Mathf.Clamp01(0.5f - distance);
		}

		static Color Fade(Color c, float alpha)
		{
			return new Color(c.r, c.g, c.b, c.a * alpha);
		}
	}
}
