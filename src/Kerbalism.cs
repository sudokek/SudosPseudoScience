using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SudosPseudoScience
{
	// Kerbalism runs science its own way: its experiments run over time while switched on, keep their results on drives
	// and send them home by themselves. With Kerbalism's science in the game, this mod switches its experiments on the
	// way their own Start button does and leaves the rest to Kerbalism. Found by name, so Kerbalism needn't be installed.
	public static class KerbalismHooks
	{
		const BindingFlags ANY = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

		static int active = -1;
		static Type experiment;          // KERBALISM.Experiment, a PartModule
		static PropertyInfo running;     // bool Running: on, whether or not it's collecting right now
		static PropertyInfo broken;      // bool Broken
		static PropertyInfo status;      // ExpStatus Status: Stopped, Running, Forced, Waiting, Issue, Broken
		static FieldInfo issue;          // string issue: why it can't collect right now
		static FieldInfo experimentId;   // string experiment_id
		static PropertyInfo info;        // ExperimentInfo ExpInfo
		static PropertyInfo infoTitle;   // string Title, on ExperimentInfo
		static MethodInfo toggle;        // RunningState Toggle(bool setForcedRun): its Start and Stop button
		static MethodInfo runningAboard; // static bool IsExperimentRunningOnVessel(Vessel, string)

		// True when Kerbalism is installed with its science switched on.
		public static bool Active
		{
			get
			{
				if (active < 0)
					active = Find() ? 1 : 0;
				return active == 1;
			}
		}

		static bool Find()
		{
			Assembly from = null;
			foreach (AssemblyLoader.LoadedAssembly a in AssemblyLoader.loadedAssemblies)
			{
				if (a.assembly.GetType("KERBALISM.Experiment", false) != null)
				{
					from = a.assembly;
					break;
				}
			}
			// Kerbalism's own loader may load the build for this game version itself.
			if (from == null)
			{
				foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
				{
					try
					{
						if (a.GetType("KERBALISM.Experiment", false) != null)
						{
							from = a;
							break;
						}
					}
					catch (Exception)
					{
					}
				}
			}
			if (from == null)
				return false;
			experiment = from.GetType("KERBALISM.Experiment", false);
			running = experiment.GetProperty("Running", ANY);
			broken = experiment.GetProperty("Broken", ANY);
			status = experiment.GetProperty("Status", ANY);
			issue = experiment.GetField("issue", ANY);
			experimentId = experiment.GetField("experiment_id", ANY);
			info = experiment.GetProperty("ExpInfo", ANY);
			infoTitle = info != null ? info.PropertyType.GetProperty("Title", ANY) : null;
			toggle = experiment.GetMethod("Toggle", ANY, null, new Type[] { typeof(bool) }, null);
			runningAboard = experiment.GetMethod("IsExperimentRunningOnVessel", BindingFlags.Public | BindingFlags.Static,
				null, new Type[] { typeof(Vessel), typeof(string) }, null);
			if (running == null || toggle == null)
			{
				Debug.LogWarning("[SudosPseudoScience] This Kerbalism is different: its experiments are left to you.");
				return false;
			}
			// Kerbalism can be played with its science switched off, and then the game's own science is in use.
			Type features = from.GetType("KERBALISM.Features", false);
			if (features != null)
			{
				FieldInfo f = features.GetField("Science", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
				PropertyInfo p = features.GetProperty("Science", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
				object on = f != null ? f.GetValue(null) : p != null ? p.GetValue(null, null) : null;
				if (on is bool && !(bool)on)
					return false;
			}
			Debug.Log("[SudosPseudoScience] Kerbalism's science is in this game: its experiments are switched on and left to it.");
			return true;
		}

		public static List<PartModule> Experiments(Vessel v)
		{
			List<PartModule> found = new List<PartModule>();
			foreach (Part part in v.parts)
			{
				foreach (PartModule m in part.Modules)
				{
					if (m != null && experiment.IsInstanceOfType(m) && m.enabled && m.isEnabled)
						found.Add(m);
				}
			}
			return found;
		}

		public static bool Running(PartModule m)
		{
			return (bool)running.GetValue(m, null);
		}

		public static bool Broken(PartModule m)
		{
			return broken != null && (bool)broken.GetValue(m, null);
		}

		// "Running", "Waiting" (nothing to collect here), "Issue" and so on.
		public static string Status(PartModule m)
		{
			object s = status != null ? status.GetValue(m, null) : null;
			return s != null ? s.ToString() : "";
		}

		public static string Issue(PartModule m)
		{
			string s = issue != null ? issue.GetValue(m) as string : null;
			return s ?? "";
		}

		public static string Id(PartModule m)
		{
			string s = experimentId != null ? experimentId.GetValue(m) as string : null;
			return string.IsNullOrEmpty(s) ? m.moduleName : s;
		}

		public static string Title(PartModule m)
		{
			object i = info != null ? info.GetValue(m, null) : null;
			string s = i != null && infoTitle != null ? infoTitle.GetValue(i, null) as string : null;
			return string.IsNullOrEmpty(s) ? Id(m) : s;
		}

		// Kerbalism runs one of each experiment on a vessel at a time.
		public static bool RunningAboard(Vessel v, string id)
		{
			return runningAboard != null && (bool)runningAboard.Invoke(null, new object[] { v, id });
		}

		// The same as its Start button.
		public static void Start(PartModule m)
		{
			toggle.Invoke(m, new object[] { false });
		}
	}
}
