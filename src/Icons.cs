using System;
using System.IO;
using UnityEngine;

namespace SudosPseudoScience
{
	// The toolbar icon: a wizard's flask that sparkles and bubbles while the mod is on and sits still while it's off.
	// 38px frames are for the stock toolbar, 24px for Blizzy's.
	public static class Icons
	{
		public const int FRAMES = 12;
		public const float FRAME_TIME = 0.1f;

		static readonly string[] onLarge = Paths("on_38_", FRAMES);
		static readonly string[] onSmall = Paths("on_24_", FRAMES);
		static readonly string offLarge = Mod.ICONS + "off_38";
		static readonly string offSmall = Mod.ICONS + "off_24";
		static readonly Texture2D[] stockFrames = new Texture2D[FRAMES];
		static Texture2D stockOff;

		static string[] Paths(string stem, int count)
		{
			string[] paths = new string[count];
			for (int i = 0; i < count; i++)
				paths[i] = Mod.ICONS + stem + i.ToString("00");
			return paths;
		}

		// Paths under GameData, without the extension, as ToolbarControl takes them.
		public static string Large(bool on, int frame) { return on ? onLarge[frame] : offLarge; }
		public static string Small(bool on, int frame) { return on ? onSmall[frame] : offSmall; }

		// A stock-toolbar frame, read from disk the first time and kept from then on. ToolbarControl's own SetTexture
		// reads the file and makes a new texture on every change, which an animation can't afford.
		public static Texture2D StockFrame(int frame)
		{
			if (stockFrames[frame] == null)
				stockFrames[frame] = Read(onLarge[frame]);
			return stockFrames[frame];
		}

		// The still flask, kept the same way, for the blink that says there's science ready while switched off.
		public static Texture2D StockOff()
		{
			if (stockOff == null)
				stockOff = Read(offLarge);
			return stockOff;
		}

		static Texture2D Read(string path)
		{
			string file = KSPUtil.ApplicationRootPath + "GameData/" + path + ".png";
			try
			{
				Texture2D tex = new Texture2D(2, 2, TextureFormat.ARGB32, false);
				if (ImageConversion.LoadImage(tex, File.ReadAllBytes(file)))
				{
					tex.wrapMode = TextureWrapMode.Clamp;
					tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
					return tex;
				}
			}
			catch (Exception e)
			{
				Debug.LogWarning("[SudosPseudoScience] Couldn't read " + file + ": " + e.Message);
			}
			// The game loads every image in GameData at startup, so its copy is the fallback.
			return GameDatabase.Instance.GetTexture(path, false);
		}
	}
}
