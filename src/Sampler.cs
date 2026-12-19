using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using KSP.Localization;
using KSP.UI;
using KSP.UI.Screens;
using KSP.UI.Screens.Flight.Dialogs;
using ToolbarControl_NS;
using UnityEngine;

namespace SudosPseudoScience
{
	public static class Mod
	{
		public const string ID = "SudosPseudoScience";
		public const string NAME = "Sudo's Pseudo Science";
		public const string ICONS = "SudosPseudoScience/Icons/";
	}

	// Lets the player choose the stock toolbar, Blizzy's toolbar or both, here or in ToolbarControl's own settings.
	// The button starts on the stock toolbar and can't be left on neither, since it's the only way into the settings.
	[KSPAddon(KSPAddon.Startup.MainMenu, true)]
	public class RegisterToolbar : MonoBehaviour
	{
		void Start()
		{
			ToolbarControl.RegisterMod(Mod.ID, Mod.NAME, false, true, false);
		}
	}

	// One line of the window: an experiment on this vessel and what it's doing.
	public class Row
	{
		public string Id;
		public string Title;
		public string Part;
		public string Status;
		public bool Good;
	}

	// Looks over the active vessel every second or so and runs what the game would let a player run by hand.
	// It never builds results itself: experiments run through the game's own code, the same path as staging them.
	[KSPAddon(KSPAddon.Startup.Flight, false)]
	public class Sampler : MonoBehaviour
	{
		// An experiment that was just run, until its result shows up. Other mods' experiments are watched: one that
		// gives nothing in VERIFY seconds is left alone for BACK_OFF seconds, instead of being pressed again and again.
		class Pending
		{
			public string Subject;
			public float Amount;
			public float Ratio;
			public float Started;
			public bool Verify;
			public Vessel Vessel;
			public int Held;
			public float Earned;
			public string Title;
			public float Value;
			public bool Noted;
		}

		const float VERIFY = 30f;
		const float BACK_OFF = 300f;

		// One copy of a result: aboard, on its way home by radio, or about to exist. The game pays less for each copy
		// of the same result than for the one before, so each counts against the next.
		struct Copy
		{
			public float Amount;
			public float Ratio;
			public float Xmit;
		}

		// Wraps the results window's Discard button for one page, so the craft remembers what the player turned down.
		class DiscardWatch
		{
			readonly ExperimentResultDialogPage page;
			readonly Callback<ScienceData> inner;

			public DiscardWatch(ExperimentResultDialogPage page, Callback<ScienceData> inner)
			{
				this.page = page;
				this.inner = inner;
			}

			public void Call(ScienceData data)
			{
				try
				{
					Discarded(page, data);
				}
				catch (Exception e)
				{
					Debug.LogException(e);
				}
				if (inner != null)
					inner(data);
			}
		}

		public static Sampler Instance;
		public readonly List<Row> Rows = new List<Row>();
		public string Headline = "";

		ToolbarControl toolbar;
		Window window;
		float nextScan;
		float nextSave;
		float lastClean = -1000f;
		float lastWarpStop = -1000f;
		bool uiHidden;
		int frame;
		float nextFrame;
		readonly Dictionary<PartModule, Pending> pending = new Dictionary<PartModule, Pending>();
		readonly Dictionary<PartModule, float> backOff = new Dictionary<PartModule, float>();

		static MethodInfo gatherData;
		static MethodInfo validEva;
		static FieldInfo stockButton;
		static FieldInfo stockActive;
		static FieldInfo transmissionQueue;
		static readonly Vector3[] corners = new Vector3[4];

		void Start()
		{
			Instance = this;
			Settings.Load();
			window = new Window(this);
			const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
			gatherData = typeof(ModuleScienceExperiment).GetMethod("gatherData", hidden, null, new Type[] { typeof(bool) }, null);
			validEva = typeof(ModuleScienceExperiment).GetMethod("ValidEVASituation", hidden, null, Type.EmptyTypes, null);
			if (gatherData == null)
				Debug.LogWarning("[SudosPseudoScience] The game's gatherData wasn't found: experiments will open the results window.");
			// Results on their way home by radio, so they aren't run again before they arrive.
			transmissionQueue = typeof(ModuleDataTransmitter).GetField("transmissionQueue", hidden);
			if (transmissionQueue == null)
				Debug.LogWarning("[SudosPseudoScience] The game's transmissionQueue wasn't found: results being sent home won't count as aboard.");

			// ToolbarControl's own stock button, so animation frames can go straight to it.
			stockButton = typeof(ToolbarControl).GetField("stockButton", hidden);
			stockActive = typeof(ToolbarControl).GetField("stockActive", hidden);
			if (stockButton == null || stockActive == null)
				Debug.LogWarning("[SudosPseudoScience] This ToolbarController is different: the stock button won't animate.");

			toolbar = gameObject.AddComponent<ToolbarControl>();
			toolbar.AddToAllToolbars(OpenWindow, CloseWindow,
				ApplicationLauncher.AppScenes.FLIGHT | ApplicationLauncher.AppScenes.MAPVIEW,
				Mod.ID, "sudosPseudoScienceButton", Icons.Large(Settings.Enabled, 0), Icons.Small(Settings.Enabled, 0),
				Mod.NAME + ": click for settings, right-click to switch on or off");
			toolbar.AddLeftRightClickCallbacks(null, ToggleEnabled);

			GameEvents.onHideUI.Add(OnHideUI);
			GameEvents.onShowUI.Add(OnShowUI);
		}

		void OnDestroy()
		{
			// A number box still being typed in when the scene ends mustn't leave the keyboard locked.
			Window.LockKeys(false);
			GameEvents.onHideUI.Remove(OnHideUI);
			GameEvents.onShowUI.Remove(OnShowUI);
			if (toolbar != null)
			{
				toolbar.OnDestroy();
				Destroy(toolbar);
			}
			Settings.SaveIfDirty();
			if (Instance == this)
				Instance = null;
		}

		void OnHideUI() { uiHidden = true; }
		void OnShowUI() { uiHidden = false; }

		// While on, the next frame every tenth of a second: sparkles twinkle and bubbles rise. While off, the still
		// flask that SetEnabled put up stays.
		void Animate(float now)
		{
			if (toolbar == null || !Settings.Enabled || uiHidden || now < nextFrame)
				return;
			nextFrame = now + Icons.FRAME_TIME;
			frame = (frame + 1) % Icons.FRAMES;
			bool direct = stockButton != null && stockActive != null;
			bool stockOn = !direct || (bool)stockActive.GetValue(toolbar);
			// Blizzy's toolbar looks images up in the game's own cache, so it takes the frame's name. The stock name
			// stays on frame 0 while the stock button is up, since ToolbarControl reloads it from disk on every change.
			toolbar.SetTexture(Icons.Large(true, stockOn ? 0 : frame), Icons.Small(true, frame));
			if (direct && stockOn)
			{
				ApplicationLauncherButton button = stockButton.GetValue(toolbar) as ApplicationLauncherButton;
				if (button != null)
					button.SetTexture(Icons.StockFrame(frame));
			}
		}

		// Puts the button on the toolbars the player chose: the stock one, Blizzy's, or both.
		public void UseToolbars(bool stock, bool blizzy)
		{
			ToolbarControl.ButtonsActive(Mod.ID, stock, blizzy);
			if (toolbar != null)
				toolbar.UseButtons(Mod.ID);
		}

		void OpenWindow() { window.Visible = true; nextScan = 0f; }
		void CloseWindow() { window.Visible = false; }

		// Called by the window's Close button, so the toolbar button pops back up too.
		public void HideWindow()
		{
			window.Visible = false;
			if (toolbar != null)
				toolbar.SetFalse(false);
		}

		public void ScanSoon()
		{
			nextScan = 0f;
		}

		public void ToggleEnabled()
		{
			SetEnabled(!Settings.Enabled);
		}

		public void SetEnabled(bool on)
		{
			Settings.Enabled = on;
			Settings.MarkDirty();
			if (toolbar != null)
				toolbar.SetTexture(Icons.Large(on, 0), Icons.Small(on, 0));
			frame = 0;
			Message(on ? "on" : "off");
			nextScan = 0f;
		}

		void OnGUI()
		{
			if (uiHidden)
			{
				Window.LockKeys(false);
				return;
			}
			window.Draw();
			if (Notes.Any && Settings.Messages)
			{
				Rect button;
				bool beside;
				ButtonOnScreen(out button, out beside);
				Notes.Draw(button, beside);
			}
		}

		// Where the toolbar button is, in GUI coordinates. Without a stock button to find (Blizzy's toolbar only),
		// the top right corner.
		void ButtonOnScreen(out Rect button, out bool beside)
		{
			button = new Rect(Screen.width - 48f, 48f, 40f, 40f);
			beside = true;
			if (stockButton == null || toolbar == null || UIMainCamera.Camera == null)
				return;
			ApplicationLauncherButton b = stockButton.GetValue(toolbar) as ApplicationLauncherButton;
			if (b == null || !b.gameObject.activeInHierarchy)
				return;
			RectTransform t = b.transform as RectTransform;
			if (t == null)
				return;
			t.GetWorldCorners(corners);
			Vector3 low = UIMainCamera.Camera.WorldToScreenPoint(corners[0]);
			Vector3 high = UIMainCamera.Camera.WorldToScreenPoint(corners[2]);
			button = Rect.MinMaxRect(low.x, Screen.height - high.y, high.x, Screen.height - low.y);
			beside = ApplicationLauncher.Instance == null || ApplicationLauncher.Instance.IsPositionedAtTop;
		}

		void Update()
		{
			float now = Time.unscaledTime;
			if (now > nextSave)
			{
				nextSave = now + 2f;
				Settings.SaveIfDirty();
			}
			WatchDiscards();
			Animate(now);
			if (!FlightGlobals.ready || now < nextScan)
				return;
			nextScan = now + Settings.Interval;
			Vessel v = FlightGlobals.ActiveVessel;
			if (v == null)
				return;
			bool act = Settings.Enabled;
			if (!act && !window.Visible)
				return;
			Scan(v, act);
		}

		public static bool ScienceGame()
		{
			if (HighLogic.CurrentGame == null || ResearchAndDevelopment.Instance == null)
				return false;
			return HighLogic.CurrentGame.Mode == Game.Modes.CAREER || HighLogic.CurrentGame.Mode == Game.Modes.SCIENCE_SANDBOX;
		}

		void Scan(Vessel v, bool act)
		{
			Rows.Clear();
			ForgetFinished();
			if (!ScienceGame())
			{
				Headline = "Sandbox games have no science.";
				return;
			}
			bool canAct = act && !v.packed && !FlightDriver.Pause;
			if (v.isEVA && !Settings.Eva)
				canAct = false;

			ExperimentSituations sit = ScienceUtil.GetExperimentSituation(v);
			Craft craft = Craft.Of(v);
			Dictionary<string, List<Copy>> aboard = Copies(v, null);
			foreach (Pending p in pending.Values)
				AddCopy(aboard, p.Subject, p.Amount, p.Ratio, 1f);
			List<ModuleScienceExperiment> exps = v.FindPartModulesImplementing<ModuleScienceExperiment>();
			List<PartModule> scans = ScanModules(v);

			if (canAct && Settings.Collect)
				Collect(v, exps, scans);

			int ready = 0;
			int ran = 0;
			for (int i = 0; i < exps.Count; i++)
			{
				ModuleScienceExperiment exp = exps[i];
				Hooks h = Hooks.Of(exp);
				ScienceSubject subject;
				float value;
				string why;
				bool ok;
				try
				{
					ok = Check(exp, h, v, sit, craft, aboard, out subject, out value, out why);
				}
				catch (Exception e)
				{
					// Another mod's experiment that didn't answer as it should: left to the player.
					Hooks.Warn(exp, e);
					subject = null;
					value = 0f;
					why = h.Kind == Kind.Stock ? "Couldn't read this experiment" : "Couldn't read this mod's experiment";
					ok = false;
				}
				Row row = new Row();
				row.Id = exp.experimentID;
				row.Title = exp.experiment != null ? exp.experiment.experimentTitle : exp.experimentID;
				row.Part = PartTitle(exp);
				row.Status = why;
				row.Good = ok;
				if (ok)
				{
					ready++;
					// Counted whether it runs or not, so a second experiment of the same kind shows as a copy.
					AddCopy(aboard, subject.id, Amount(exp), exp.scienceValueRatio, 1f);
					if (canAct)
					{
						Run(exp, h, subject, value, v);
						row.Status = "Running: " + why;
						ran++;
					}
				}
				Rows.Add(row);
			}
			for (int i = 0; i < scans.Count; i++)
			{
				PartModule m = scans[i];
				ScanHooks h = ScanHooks.Of(m);
				string id = h.Id(m);
				ScienceSubject subject;
				float amount;
				float value;
				string why;
				bool ok;
				try
				{
					ok = CheckScan(m, h, id, craft, aboard, out subject, out amount, out value, out why);
				}
				catch (Exception e)
				{
					Hooks.Warn(m, e);
					subject = null;
					amount = value = 0f;
					why = "Couldn't read this experiment";
					ok = false;
				}
				Row row = new Row();
				row.Id = id;
				row.Title = ScanHooks.Title(id);
				row.Part = PartTitle(m);
				row.Status = why;
				row.Good = ok;
				if (ok)
				{
					ready++;
					AddCopy(aboard, subject.id, amount, 1f, 1f);
					if (canAct)
					{
						RunScan(m, h, subject, amount, value, row.Title, v);
						row.Status = "Running: " + why;
						ran++;
					}
				}
				Rows.Add(row);
			}

			if (act && Settings.StopWarp && ready > 0 && Warping() && Time.unscaledTime - lastWarpStop > 10f)
			{
				lastWarpStop = Time.unscaledTime;
				StopWarp(v);
				Message("stopped time warp for new science");
			}
			if (canAct && Settings.LabClean)
				CleanInLab(v, exps);

			string where = Localizer.Format(v.mainBody.displayName).Replace("^N", "") + ", " + SituationName(sit);
			if (!act)
				Headline = "Off. " + where + ": " + ready + " ready.";
			else if (v.isEVA && !Settings.Eva)
				Headline = "EVA experiments are off.";
			else if (v.packed)
				Headline = "Waiting for time warp to end. " + where + ": " + ready + " ready.";
			else
				Headline = where + ": " + (ran > 0 ? "running " + ran : "nothing new") + ".";
		}

		// Every rule a player's own click would have to pass, plus the ones that keep it from wasting experiments.
		bool Check(ModuleScienceExperiment exp, Hooks h, Vessel v, ExperimentSituations sit, Craft craft,
			Dictionary<string, List<Copy>> aboard, out ScienceSubject subject, out float value, out string why)
		{
			subject = null;
			value = 0f;
			// A real experiment the game knows, so its result is science and not something else a mod calls an experiment.
			ScienceExperiment e = exp.experiment;
			if (e == null) { why = "Not set up"; return false; }
			if (h.Kind == Kind.Unsupported && !Settings.Unsupported) { why = "Unsupported mod experiments are off"; return false; }
			if (Settings.Disabled.Contains(exp.experimentID)) { why = "Switched off"; return false; }
			if (pending.ContainsKey(exp)) { why = "Running"; return false; }
			if (BackingOff(exp, out why)) return false;
			if (Count(exp) > 0) { why = "Holding results"; return false; }
			if (exp.Inoperable) { why = "Used up: needs cleaning"; return false; }
			// DMagic's experiments can run more than once without being rerunnable: their own check below says when.
			if (h.Kind != Kind.DMagic && exp.Deployed && !exp.rerunnable) { why = "Used up"; return false; }
			if (h.OneShot(exp) && !Settings.OneShot) { why = "One-shot experiments are off"; return false; }
			if (!e.IsUnlocked()) { why = "Needs a facility upgrade"; return false; }
			// DMagic's experiments work out their own situation: near an asteroid, they file results under it.
			ExperimentSituations here = h.Kind == Kind.DMagic ? (ExperimentSituations)h.Situation.Invoke(exp, null) : sit;
			if (h.Kind != Kind.DMagic && !e.IsAvailableWhile(here, v.mainBody)) { why = "Can't run here"; return false; }
			BaseEvent deploy = exp.Events["DeployExperiment"];
			if (deploy == null || !deploy.active) { why = "Not available right now"; return false; }
			// An unsupported mod's experiment: only a button the player could see and press.
			if (h.Kind == Kind.Unsupported && !deploy.guiActive) { why = "Its button isn't showing"; return false; }
			if ((!exp.availableShielded || e.requireAtmosphere) && exp.part.ShieldedFromAirstream) { why = "Shielded: open the bay or fairing"; return false; }
			if (exp.useCooldown && exp.cooldownToGo > 0) { why = "Cooling down"; return false; }
			string msg = "";
			if (!ScienceUtil.RequiredUsageInternalAvailable(v, exp.part, (ExperimentUsageReqs)exp.usageReqMaskInternal, e, ref msg))
			{
				why = string.IsNullOrEmpty(msg) ? "Needs crew or control" : StripTags(msg);
				return false;
			}
			if (v.isEVA && Settings.EvaGroundOnly && !Grounded(v, sit, out why))
				return false;
			if (exp.requiresEVASituation && validEva != null)
			{
				object fits = validEva.Invoke(exp, null);
				if (fits is bool && !(bool)fits) { why = "Wrong EVA situation"; return false; }
			}
			// Each mod's own check, the one its button makes, asked quietly first.
			if (h.Kind == Kind.DMagic && !(bool)h.CanConduct.Invoke(exp, null)) { why = "Can't run here"; return false; }
			if (h.Kind == Kind.Station && !(bool)h.Finished.Invoke(exp, null)) { why = "Not finished yet"; return false; }
			if (h.Kind == Kind.DMagic)
			{
				if (h.AtAsteroid(exp))
				{
					subject = h.AsteroidSubject != null ? h.AsteroidSubject.Invoke(null, new object[] { exp }) as ScienceSubject : null;
					if (subject == null) { why = "Asteroid science: run it by hand"; return false; }
				}
				else
				{
					if (h.PrepareBiome != null)
						h.PrepareBiome.Invoke(exp, null);
					string biome = h.Biome.Invoke(exp, new object[] { here }) as string;
					subject = SubjectIn(e, v, here, biome);
				}
			}
			else
			{
				subject = Subject(e, v, sit);
			}
			if (subject == null) { why = "No subject here"; return false; }
			return Weigh(subject, Amount(exp), exp.scienceValueRatio, craft, aboard, out value, out why);
		}

		// What a result for the subject would earn, and whether that's enough to run it for.
		static bool Weigh(ScienceSubject subject, float amount, float ratio, Craft craft, Dictionary<string, List<Copy>> aboard,
			out float value, out string why)
		{
			List<Copy> copies;
			aboard.TryGetValue(subject.id, out copies);
			bool copy = copies != null && copies.Count > 0;
			value = Worth(amount, ratio, subject, copies);
			string held = craft != null ? craft.HeldBack(subject.id, value) : null;
			if (held != null) { why = held; return false; }
			// A second copy earns less than the first and uses up an experiment: worth the player's thought, never run
			// automatically. The row says what it would earn, so the player can run it by hand.
			if (copy)
			{
				why = value < 0.05f ? "Already have this result" : "Already have this: a copy earns " + value.ToString("0.0");
				return false;
			}
			if (value < 0.01f) { why = "No science left here"; return false; }
			if (value < Settings.MinScience) { why = "Only " + value.ToString("0.0") + " science"; return false; }
			why = value.ToString("0.0") + " science";
			return true;
		}

		bool BackingOff(PartModule m, out string why)
		{
			why = "";
			float until;
			if (!backOff.TryGetValue(m, out until))
				return false;
			float left = until - Time.unscaledTime;
			if (left <= 0f)
			{
				backOff.Remove(m);
				return false;
			}
			why = "Gave nothing last time: tries again in " + Mathf.CeilToInt(left / 60f) + " min";
			return true;
		}

		// SCANsat's analysis: worth what the map covered so far would earn, less what's been earned already.
		bool CheckScan(PartModule m, ScanHooks h, string id, Craft craft, Dictionary<string, List<Copy>> aboard,
			out ScienceSubject subject, out float amount, out float value, out string why)
		{
			subject = null;
			amount = 0f;
			value = 0f;
			if (Settings.Disabled.Contains(id)) { why = "Switched off"; return false; }
			if (pending.ContainsKey(m)) { why = "Running"; return false; }
			if (BackingOff(m, out why)) return false;
			if (Count(m) > 0) { why = "Holding results"; return false; }
			BaseEvent analyze = m.Events["analyze"];
			if (analyze == null || !analyze.active) { why = "Not available right now"; return false; }
			ScienceData data = h.Available.Invoke(m, null) as ScienceData;
			if (data == null) { why = "Nothing mapped here yet"; return false; }
			subject = ResearchAndDevelopment.GetSubjectByID(data.subjectID);
			if (subject == null) { why = "No subject here"; return false; }
			amount = data.dataAmount;
			if (!Weigh(subject, amount, data.scienceValueRatio, craft, aboard, out value, out why))
			{
				// SCANsat counts less than 30% of the map as nothing yet.
				if (why == "No science left here" && subject.science < subject.scienceCap - 0.01f)
					why = "Map more of it first";
				return false;
			}
			return true;
		}

		static bool Grounded(Vessel v, ExperimentSituations sit, out string why)
		{
			why = "";
			KerbalEVA eva = v.evaController;
			if (eva == null)
				return true;
			if (eva.OnALadder) { why = "On a ladder"; return false; }
			if (eva.isRagdoll) { why = "Tumbling"; return false; }
			bool surface = sit == ExperimentSituations.SrfLanded || sit == ExperimentSituations.SrfSplashed;
			if (surface && !v.Landed && !v.Splashed) { why = "Not on the ground"; return false; }
			return true;
		}

		// The same subject the game will file the result under, so "already have it" is never wrong.
		static ScienceSubject Subject(ScienceExperiment e, Vessel v, ExperimentSituations sit)
		{
			Vessel at = v.EVALadderVessel;
			if (at == null)
				at = v;
			string biome = "";
			string shown = "";
			if (e.BiomeIsRelevantWhile(sit))
			{
				if (!string.IsNullOrEmpty(at.landedAt))
				{
					biome = Vessel.GetLandedAtString(at.landedAt);
					shown = Localizer.Format(at.displaylandedAt);
				}
				else
				{
					biome = ScienceUtil.GetExperimentBiome(at.mainBody, at.latitude, at.longitude);
					shown = ScienceUtil.GetBiomedisplayName(at.mainBody, biome);
				}
				if (string.IsNullOrEmpty(shown))
					shown = biome;
			}
			return ResearchAndDevelopment.GetExperimentSubject(e, sit, v.mainBody, biome, shown);
		}

		// The subject for a biome another mod worked out itself (DMagic does), named the way the game names it.
		static ScienceSubject SubjectIn(ScienceExperiment e, Vessel v, ExperimentSituations sit, string biome)
		{
			if (biome == null)
				biome = "";
			string shown = "";
			if (biome.Length > 0)
			{
				Vessel at = v.EVALadderVessel;
				if (at == null)
					at = v;
				if (!string.IsNullOrEmpty(at.landedAt) && biome == Vessel.GetLandedAtString(at.landedAt))
					shown = Localizer.Format(at.displaylandedAt);
				else
					shown = ScienceUtil.GetBiomedisplayName(v.mainBody, biome);
				if (string.IsNullOrEmpty(shown))
					shown = biome;
			}
			return ResearchAndDevelopment.GetExperimentSubject(e, sit, v.mainBody, biome, shown);
		}

		// The data an experiment's result holds, as the game's own run makes it.
		static float Amount(ModuleScienceExperiment exp)
		{
			return exp.experiment.baseValue * exp.experiment.dataScale;
		}

		// What one more result would earn if brought home, after what's been earned from the subject so far and what
		// the copies already aboard will earn: the game pays less for each copy of the same result.
		static float Worth(float amount, float ratio, ScienceSubject subject, List<Copy> copies)
		{
			if (ratio <= 0f)
				ratio = 1f;
			float value;
			if (copies == null || copies.Count == 0)
			{
				value = ResearchAndDevelopment.GetScienceValue(amount, ratio, subject, 1f);
			}
			else
			{
				float science = subject.science;
				foreach (Copy c in copies)
					science += Gain(c.Amount, c.Ratio, c.Xmit, subject, science);
				value = Gain(amount, ratio, 1f, subject, science);
			}
			return value * HighLogic.CurrentGame.Parameters.Career.ScienceGainMultiplier;
		}

		// The game's own formula (ResearchAndDevelopment.GetScienceValue), as if the subject had already earned
		// 'science'. 'xmit' is the share a radio sends home; 1 for a result brought home.
		static float Gain(float amount, float ratio, float xmit, ScienceSubject subject, float science)
		{
			float reference = ResearchAndDevelopment.GetReferenceDataValue(amount, subject);
			float cap = subject.scienceCap * ratio;
			float first = Mathf.Min(reference * ResearchAndDevelopment.GetSubjectValue(science, subject) * xmit, cap);
			float most = Mathf.Lerp(reference, cap, xmit) * xmit;
			return Mathf.Max(Mathf.Min(science + first, most) - science, 0f);
		}

		// Every copy of every result on board or on its way home, by subject; 'skip' is left out. On EVA, nearby
		// vessels count too, since the kerbal will board one.
		static Dictionary<string, List<Copy>> Copies(Vessel v, ScienceData skip)
		{
			Dictionary<string, List<Copy>> aboard = new Dictionary<string, List<Copy>>();
			AddCopies(v, aboard, skip);
			if (v.isEVA)
			{
				Vector3d here = v.GetWorldPos3D();
				foreach (Vessel other in FlightGlobals.VesselsLoaded)
				{
					if (other != v && Vector3d.Distance(other.GetWorldPos3D(), here) < 250.0)
						AddCopies(other, aboard, skip);
				}
			}
			return aboard;
		}

		static void AddCopies(Vessel v, Dictionary<string, List<Copy>> aboard, ScienceData skip)
		{
			foreach (IScienceDataContainer box in v.FindPartModulesImplementing<IScienceDataContainer>())
			{
				ScienceData[] data = box.GetData();
				if (data == null)
					continue;
				foreach (ScienceData d in data)
				{
					if (d != null && d != skip)
						AddCopy(aboard, d.subjectID, d.dataAmount, d.scienceValueRatio, 1f);
				}
			}
			if (transmissionQueue == null)
				return;
			foreach (ModuleDataTransmitter radio in v.FindPartModulesImplementing<ModuleDataTransmitter>())
			{
				List<ScienceData> queue = transmissionQueue.GetValue(radio) as List<ScienceData>;
				if (queue == null)
					continue;
				foreach (ScienceData d in queue)
				{
					if (d == null || d == skip)
						continue;
					float xmit = d.baseTransmitValue > 0f ? Mathf.Clamp01(d.baseTransmitValue * (1f + d.transmitBonus)) : 1f;
					AddCopy(aboard, d.subjectID, d.dataAmount, d.scienceValueRatio, xmit);
				}
			}
		}

		static void AddCopy(Dictionary<string, List<Copy>> aboard, string subject, float amount, float ratio, float xmit)
		{
			List<Copy> list;
			if (!aboard.TryGetValue(subject, out list))
			{
				list = new List<Copy>();
				aboard[subject] = list;
			}
			Copy c;
			c.Amount = amount;
			c.Ratio = ratio > 0f ? ratio : 1f;
			c.Xmit = xmit;
			list.Add(c);
		}

		// Wraps the Discard button of every page in the game's results window, whoever ran the experiment.
		static void WatchDiscards()
		{
			ExperimentsResultDialog dialog = ExperimentsResultDialog.Instance;
			if (dialog == null || dialog.pages == null)
				return;
			foreach (ExperimentResultDialogPage page in dialog.pages)
			{
				if (page == null || page.OnDiscardData == null || page.OnDiscardData.Target is DiscardWatch)
					continue;
				page.OnDiscardData = new DiscardWatch(page, page.OnDiscardData).Call;
			}
		}

		// The player discarded a result in the results window: the craft it was on remembers it, and what it was
		// worth then, counted the same way Check counts it.
		static void Discarded(ExperimentResultDialogPage page, ScienceData data)
		{
			if (data == null || !ScienceGame())
				return;
			Vessel v = page.host != null && page.host.vessel != null ? page.host.vessel : FlightGlobals.ActiveVessel;
			Craft craft = Craft.Of(v);
			if (craft == null)
				return;
			float value = page.scienceValue;
			ScienceSubject subject = ResearchAndDevelopment.GetSubjectByID(data.subjectID);
			if (subject != null)
			{
				List<Copy> copies;
				Copies(v, data).TryGetValue(data.subjectID, out copies);
				value = Worth(data.dataAmount, data.scienceValueRatio, subject, copies);
			}
			craft.Remember(data.subjectID, value);
			if (Instance != null)
			{
				Instance.ForgetRun(page.host, data.subjectID);
				Instance.ScanSoon();
			}
		}

		// A run whose result was discarded before the next look is over, not still running.
		void ForgetRun(Part part, string subject)
		{
			List<PartModule> gone = new List<PartModule>();
			foreach (KeyValuePair<PartModule, Pending> kv in pending)
			{
				// Other mods' experiments may file their result under a subject of their own, so for those the part is enough.
				if (kv.Key == null || (kv.Key.part == part && (kv.Value.Subject == subject || kv.Value.Verify)))
					gone.Add(kv.Key);
			}
			foreach (PartModule m in gone)
				pending.Remove(m);
		}

		// True while a result is on a page of the game's results window, waiting for the player to choose.
		static bool Open(ScienceData[] data)
		{
			ExperimentsResultDialog dialog = ExperimentsResultDialog.Instance;
			if (dialog == null || dialog.pages == null)
				return false;
			foreach (ExperimentResultDialogPage page in dialog.pages)
			{
				if (page == null)
					continue;
				foreach (ScienceData d in data)
				{
					if (page.pageData == d)
						return true;
				}
			}
			return false;
		}

		// Stock and built-in mods follow "Open the game's results window". Unsupported mods' experiments are always run by pressing the
		// experiment's own button, so its own code, checks and window run exactly as for the player.
		void Run(ModuleScienceExperiment exp, Hooks h, ScienceSubject subject, float value, Vessel v)
		{
			string title = string.IsNullOrEmpty(subject.title) ? exp.experiment.experimentTitle : subject.title;
			Pending p = Watch(exp, subject, Amount(exp), exp.scienceValueRatio, value, title, v, h.Kind != Kind.Stock);
			bool loud = Settings.ResultsWindow || h.Kind == Kind.Unsupported;
			try
			{
				switch (h.Kind)
				{
					case Kind.Stock:
						// Clicking the experiment opens its result in the game's results window.
						if (loud || gatherData == null)
							exp.DeployExperiment();
						else
							Quietly(exp);
						break;
					case Kind.DMagic:
						if (loud)
							Press(exp);
						else
							h.Gather.Invoke(exp, new object[] { true });
						break;
					case Kind.Station:
						if (loud || gatherData == null)
						{
							Press(exp);
						}
						else if (h.DeployChecks == null || (bool)h.DeployChecks.Invoke(exp, null))
						{
							// Station Science's own button: its checks, the game's run, then it marks itself stored.
							Quietly(exp);
							if (h.Status != null)
								h.Status.SetValue(exp, h.Storage);
						}
						else
						{
							Failed(exp);
							return;
						}
						break;
					default:
						Press(exp);
						break;
				}
			}
			catch (Exception e)
			{
				Hooks.Warn(exp, e);
				Failed(exp);
				return;
			}
			// The game's own experiments always give their result. Others are told about once it shows up.
			if (!p.Verify)
				Note(p);
		}

		void RunScan(PartModule m, ScanHooks h, ScienceSubject subject, float amount, float value, string title, Vessel v)
		{
			Watch(m, subject, amount, 1f, value, title, v, true);
			try
			{
				// Silent skips SCANsat's results window; not silent is the same as pressing Analyze.
				h.Gather.Invoke(m, new object[] { !Settings.ResultsWindow });
			}
			catch (Exception e)
			{
				Hooks.Warn(m, e);
				Failed(m);
			}
		}

		Pending Watch(PartModule m, ScienceSubject subject, float amount, float ratio, float value, string title, Vessel v, bool verify)
		{
			Pending p = new Pending();
			p.Subject = subject.id;
			p.Amount = amount;
			p.Ratio = ratio;
			p.Started = Time.unscaledTime;
			p.Verify = verify;
			p.Vessel = v;
			p.Held = verify ? CopiesOf(v, subject.id) : 0;
			p.Earned = subject.science;
			p.Title = title;
			p.Value = value;
			pending[m] = p;
			return p;
		}

		// What staging the experiment does: the game's own run, without the results window.
		static void Quietly(ModuleScienceExperiment exp)
		{
			exp.Events["DeployExperiment"].active = false;
			IEnumerator routine = gatherData.Invoke(exp, new object[] { false }) as IEnumerator;
			if (routine != null)
				exp.StartCoroutine(routine);
		}

		// Exactly what the player's click on the experiment does.
		static void Press(ModuleScienceExperiment exp)
		{
			exp.Events["DeployExperiment"].Invoke();
		}

		void Failed(PartModule m)
		{
			pending.Remove(m);
			backOff[m] = Time.unscaledTime + BACK_OFF;
		}

		static void Note(Pending p)
		{
			p.Noted = true;
			if (Settings.Messages)
				Notes.Add(p.Title, p.Value);
		}

		void ForgetFinished()
		{
			float now = Time.unscaledTime;
			List<PartModule> done = new List<PartModule>();
			List<PartModule> failed = new List<PartModule>();
			foreach (KeyValuePair<PartModule, Pending> kv in pending)
			{
				PartModule m = kv.Key;
				Pending p = kv.Value;
				if (m == null)
				{
					done.Add(m);
				}
				else if (Count(m) > 0 || (p.Verify && Arrived(p)))
				{
					done.Add(m);
					if (!p.Noted)
						Note(p);
				}
				else if (p.Verify && now - p.Started > VERIFY)
				{
					failed.Add(m);
				}
				else if (now - p.Started > 60f)
				{
					done.Add(m);
				}
			}
			foreach (PartModule m in done)
				pending.Remove(m);
			foreach (PartModule m in failed)
				Failed(m);
		}

		// A result that went straight on: sent home by radio, moved into a container, or already earned.
		static bool Arrived(Pending p)
		{
			if (CopiesOf(p.Vessel, p.Subject) > p.Held)
				return true;
			ScienceSubject s = ResearchAndDevelopment.GetSubjectByID(p.Subject);
			return s != null && s.science > p.Earned + 0.001f;
		}

		static int CopiesOf(Vessel v, string subject)
		{
			if (v == null)
				return 0;
			List<Copy> list;
			return Copies(v, null).TryGetValue(subject, out list) ? list.Count : 0;
		}

		// Results held by an experiment, asked the way the game asks: other mods answer for their own.
		static int Count(PartModule m)
		{
			IScienceDataContainer box = m as IScienceDataContainer;
			return box != null ? box.GetScienceCount() : 0;
		}

		static string PartTitle(PartModule m)
		{
			return m.part.partInfo != null ? m.part.partInfo.title : m.part.name;
		}

		// SCANsat's science modules on the vessel. None without SCANsat.
		static List<PartModule> ScanModules(Vessel v)
		{
			List<PartModule> found = new List<PartModule>();
			if (!ScanHooks.Installed)
				return found;
			foreach (Part part in v.parts)
			{
				foreach (PartModule m in part.Modules)
				{
					if (m != null && ScanHooks.Of(m) != null)
						found.Add(m);
				}
			}
			return found;
		}

		// Any time warp, on rails or physics, whoever started it. Mods like BetterTimeWarp only change the stock warp
		// speeds, so the stock rate shows them too.
		static bool Warping()
		{
			return TimeWarp.CurrentRateIndex > 0 || TimeWarp.CurrentRate > 1.001f || Time.timeScale > 1.001f;
		}

		// Back to normal time, from any warp: the stock rates (BetterTimeWarp and the like included), the stock
		// "warp to" that alarms and other mods use, and MechJeb's Warp Helper, which would start warping again.
		// MechJeb's autopilots drop their own warp when the rate is set back by someone else.
		static void StopWarp(Vessel v)
		{
			if (TimeWarp.fetch != null)
				TimeWarp.fetch.CancelAutoWarp(0, false);
			TimeWarp.SetRate(0, true);
			StopMechJebWarpHelper(v);
		}

		static bool mechJebLooked;
		static MethodInfo mechJebMaster;
		static MethodInfo mechJebModule;
		static FieldInfo mechJebWarping;
		static MethodInfo mechJebAbort;

		// Found by name, so there's no need for MechJeb to be installed.
		static void StopMechJebWarpHelper(Vessel v)
		{
			if (!mechJebLooked)
			{
				mechJebLooked = true;
				foreach (AssemblyLoader.LoadedAssembly a in AssemblyLoader.loadedAssemblies)
				{
					Type ext = a.assembly.GetType("MuMech.VesselExtensions", false);
					Type core = a.assembly.GetType("MuMech.MechJebCore", false);
					Type helper = a.assembly.GetType("MuMech.MechJebModuleWarpHelper", false);
					if (ext == null || core == null || helper == null)
						continue;
					mechJebMaster = ext.GetMethod("GetMasterMechJeb", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(Vessel) }, null);
					mechJebModule = core.GetMethod("GetComputerModule", BindingFlags.Public | BindingFlags.Instance, null, new Type[] { typeof(string) }, null);
					mechJebWarping = helper.GetField("warping", BindingFlags.Public | BindingFlags.Instance);
					mechJebAbort = helper.GetMethod("AbortWarp", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
					break;
				}
			}
			if (mechJebMaster == null || mechJebModule == null || mechJebWarping == null || mechJebAbort == null)
				return;
			try
			{
				object core = mechJebMaster.Invoke(null, new object[] { v });
				object helper = core != null ? mechJebModule.Invoke(core, new object[] { "MechJebModuleWarpHelper" }) : null;
				if (helper != null && (bool)mechJebWarping.GetValue(helper))
					mechJebAbort.Invoke(helper, null);
			}
			catch (Exception e)
			{
				Debug.LogWarning("[SudosPseudoScience] Couldn't stop MechJeb's warp helper: " + e.Message);
			}
		}

		// The game's own "collect" for each experiment: never a second copy of a subject in one container.
		// Other mods' experiments are collected the same way the container's own Collect All does it; unsupported mods'
		// only while "Run unsupported mod experiments" is on.
		void Collect(Vessel v, List<ModuleScienceExperiment> exps, List<PartModule> scans)
		{
			List<ModuleScienceContainer> boxes = v.FindPartModulesImplementing<ModuleScienceContainer>();
			if (boxes.Count == 0)
				return;
			foreach (ModuleScienceExperiment exp in exps)
			{
				Hooks h = Hooks.Of(exp);
				if (h.Kind == Kind.Unsupported && !Settings.Unsupported)
					continue;
				if (pending.ContainsKey(exp) || Settings.Disabled.Contains(exp.experimentID))
					continue;
				if (h.OneShot(exp) && !Settings.CollectOneShot)
					continue;
				Move(boxes, exp);
			}
			foreach (PartModule m in scans)
			{
				if (!pending.ContainsKey(m) && !Settings.Disabled.Contains(ScanHooks.Of(m).Id(m)))
					Move(boxes, m);
			}
		}

		void Move(List<ModuleScienceContainer> boxes, PartModule m)
		{
			IScienceDataContainer from = m as IScienceDataContainer;
			if (from == null)
				return;
			try
			{
				ScienceData[] data = from.GetData();
				if (data == null || data.Length == 0)
					return;
				// The player hasn't chosen yet: keep it, send it home or discard it is theirs to say.
				if (Open(data))
					return;
				ModuleScienceContainer box = PickBox(boxes, data);
				if (box != null)
					box.StoreData(new List<IScienceDataContainer> { from }, false, false, false);
			}
			catch (Exception e)
			{
				Hooks.Warn(m, e);
			}
		}

		static ModuleScienceContainer PickBox(List<ModuleScienceContainer> boxes, ScienceData[] data)
		{
			foreach (ModuleScienceContainer box in boxes)
			{
				if (!box.canTransferInVessel)
					continue;
				if (box.capacity > 0 && box.GetScienceCount() + data.Length > box.capacity)
					continue;
				bool clash = false;
				if (!box.allowRepeatedSubjects)
				{
					foreach (ScienceData d in data)
					{
						if (box.HasData(d))
							clash = true;
					}
				}
				if (!clash)
					return box;
			}
			return null;
		}

		// The lab's own "Clean Experiments": it needs its scientists aboard and spends its usual resources.
		void CleanInLab(Vessel v, List<ModuleScienceExperiment> exps)
		{
			if (Time.unscaledTime - lastClean < 120f)
				return;
			bool used = false;
			foreach (ModuleScienceExperiment exp in exps)
			{
				if (exp.Inoperable && !Settings.Disabled.Contains(exp.experimentID))
					used = true;
			}
			if (!used)
				return;
			foreach (ModuleScienceLab lab in v.FindPartModulesImplementing<ModuleScienceLab>())
			{
				BaseEvent clean = lab.Events["CleanModulesEvent"];
				if (!lab.IsOperational() || clean == null || !clean.active)
					continue;
				lastClean = Time.unscaledTime;
				lab.CleanModulesEvent();
				Message("cleaning used experiments in the " + lab.part.partInfo.title);
				return;
			}
		}

		static string SituationName(ExperimentSituations sit)
		{
			switch (sit)
			{
				case ExperimentSituations.SrfLanded: return "landed";
				case ExperimentSituations.SrfSplashed: return "splashed down";
				case ExperimentSituations.FlyingLow: return "flying low";
				case ExperimentSituations.FlyingHigh: return "flying high";
				case ExperimentSituations.InSpaceLow: return "in space near";
				default: return "in space high";
			}
		}

		static string StripTags(string s)
		{
			System.Text.StringBuilder b = new System.Text.StringBuilder();
			bool tag = false;
			foreach (char c in s)
			{
				if (c == '<') tag = true;
				else if (c == '>') tag = false;
				else if (!tag) b.Append(c);
			}
			return b.ToString();
		}

		static void Message(string text)
		{
			ScreenMessages.PostScreenMessage(Mod.NAME + ": " + text, 4f, ScreenMessageStyle.UPPER_LEFT);
		}
	}
}
