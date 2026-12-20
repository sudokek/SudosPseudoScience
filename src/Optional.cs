using System;
using System.Collections;
using System.Runtime.CompilerServices;
using ClickThroughFix;
using KSP.UI.Screens;
using ToolbarControl_NS;
using UnityEngine;

namespace SudosPseudoScience
{
	// ToolbarController and ClickThroughBlocker are optional. Without ToolbarController there's no toolbar button and so
	// no settings window: the mod still runs, on settings.cfg. Without ClickThroughBlocker the windows are plain ones.
	public static class Optional
	{
		public static readonly bool Toolbar = Loaded("ToolbarControl_NS.ToolbarControl");
		public static readonly bool Blocker = Loaded("ClickThroughFix.ClickThruBlocker");

		static bool Loaded(string type)
		{
			foreach (AssemblyLoader.LoadedAssembly a in AssemblyLoader.loadedAssemblies)
			{
				try
				{
					if (a.assembly != null && a.assembly.GetType(type, false) != null)
						return true;
				}
				catch (Exception)
				{
				}
			}
			return false;
		}
	}

	// Every call into ToolbarController and ClickThroughBlocker is here, and made only while they're loaded. No other
	// class names their types, not even in a field: with them missing, the game couldn't load a class that did, and the
	// mod would stop. Each call sits in a method of its own that's never inlined, so it's only compiled once it runs.
	static class Bridge
	{
		[MethodImpl(MethodImplOptions.NoInlining)]
		public static void Register()
		{
			ToolbarControl.RegisterMod(Mod.ID, Mod.NAME, false, true, false);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		public static Type ButtonType()
		{
			return typeof(ToolbarControl);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		public static MonoBehaviour AddButton(GameObject on, Callback open, Callback close, Callback rightClick,
			ApplicationLauncher.AppScenes scenes, string id, string large, string small, string tip)
		{
			ToolbarControl t = on.AddComponent<ToolbarControl>();
			t.AddToAllToolbars(new ToolbarControl.TC_ClickHandler(open), new ToolbarControl.TC_ClickHandler(close),
				scenes, Mod.ID, id, large, small, tip);
			t.AddLeftRightClickCallbacks(null, rightClick);
			return t;
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		public static void RemoveButton(MonoBehaviour button)
		{
			ToolbarControl t = (ToolbarControl)button;
			t.OnDestroy();
			UnityEngine.Object.Destroy(t);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		public static void SetTexture(MonoBehaviour button, string large, string small)
		{
			((ToolbarControl)button).SetTexture(large, small);
		}

		// Pops the button back up.
		[MethodImpl(MethodImplOptions.NoInlining)]
		public static void SetFalse(MonoBehaviour button)
		{
			((ToolbarControl)button).SetFalse(false);
		}

		// Puts the button on the stock toolbar, Blizzy's, or both. It's ToolbarController's own setting.
		[MethodImpl(MethodImplOptions.NoInlining)]
		public static void UseToolbars(MonoBehaviour button, bool stock, bool blizzy)
		{
			ToolbarControl.ButtonsActive(Mod.ID, stock, blizzy);
			((ToolbarControl)button).UseButtons(Mod.ID);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		public static bool StockActive()
		{
			return ToolbarControl.StockActive(Mod.ID, null);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		public static bool BlizzyActive()
		{
			return ToolbarControl.BlizzyActive(Mod.ID, null);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		public static bool BlizzyAvailable()
		{
			return ToolbarManager.ToolbarAvailable;
		}

		public static Rect LayoutWindow(int id, Rect rect, GUI.WindowFunction body, float width)
		{
			if (Optional.Blocker)
				return BlockedLayoutWindow(id, rect, body, width);
			return GUILayout.Window(id, rect, body, "", GUILayout.Width(width));
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		static Rect BlockedLayoutWindow(int id, Rect rect, GUI.WindowFunction body, float width)
		{
			return ClickThruBlocker.GUILayoutWindow(id, rect, body, "", GUILayout.Width(width));
		}

		public static void Window(int id, Rect area, GUI.WindowFunction body, GUIStyle style)
		{
			if (Optional.Blocker)
				BlockedWindow(id, area, body, style);
			else
				GUI.Window(id, area, body, "", style);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		static void BlockedWindow(int id, Rect area, GUI.WindowFunction body, GUIStyle style)
		{
			ClickThruBlocker.GUIWindow(id, area, body, "", style);
		}
	}

	// At the main menu, once a session: registers the button with ToolbarController, or says the mod runs on
	// settings.cfg when ToolbarController isn't installed.
	[KSPAddon(KSPAddon.Startup.MainMenu, true)]
	public class AtMainMenu : MonoBehaviour
	{
		IEnumerator Start()
		{
			if (Optional.Toolbar)
			{
				Bridge.Register();
				yield break;
			}
			// So the file the message names is there to edit.
			Settings.CreateIfMissing();
			// The main menu takes a frame to be ready for dialogs.
			yield return null;
			PopupDialog.SpawnPopupDialog(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
				new MultiOptionDialog("SudosPseudoScienceNoToolbar",
					"ToolbarController isn't installed, so this mod has no toolbar button or settings window.\n\n" +
					"It still works, using the settings in GameData/SudosPseudoScience/PluginData/settings.cfg. " +
					"ToolbarController is on CKAN.",
					Mod.NAME, HighLogic.UISkin, new DialogGUIButton("OK", delegate { }, true)),
				false, HighLogic.UISkin, true, "");
		}
	}
}
