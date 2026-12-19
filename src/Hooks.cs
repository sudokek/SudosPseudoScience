using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SudosPseudoScience
{
	public enum Kind
	{
		// The game's own ModuleScienceExperiment.
		Stock,
		// DMagic Orbital Science, and the part packs built on DMagic's ModuleScienceAnimateGeneric: they share their
		// own checks (canConduct) and their own quiet run (gatherScienceData).
		DMagic,
		// Station Science: experiments that fill up with eurekas, kuarqs or bioproducts first, then run.
		Station,
		// Any other mod's experiment. Only run with "Run unsupported mod experiments" on, by pressing its own button.
		Unsupported
	}

	// How to run one type of experiment module. Other mods are recognised by name and by the methods they have,
	// through reflection, so none of them has to be installed.
	public class Hooks
	{
		public Kind Kind;

		// DMagic
		public MethodInfo CanConduct;      // bool canConduct()
		public MethodInfo Gather;          // void gatherScienceData(bool silent)
		public MethodInfo Situation;       // ExperimentSituations getSituation()
		public MethodInfo Biome;           // string getBiome(ExperimentSituations)
		public MethodInfo PrepareBiome;    // DMAnomalyScanner's getAnomValues(), which DMagic's own API calls first
		public FieldInfo AsteroidReports;  // bool: files its results under a nearby asteroid when there is one
		public FieldInfo OneShotField;     // bool: DMagic's own one-shot flag
		public MethodInfo AsteroidNear;    // DMAPI.isAsteroidNear()
		public MethodInfo AsteroidGrappled; // DMAPI.isAsteroidGrappled()
		public MethodInfo AsteroidSubject; // DMAPI.getAsteroidSubject(ModuleScienceExperiment)

		// Station Science
		public MethodInfo Finished;        // bool Finished(): everything it needs has been collected
		public MethodInfo DeployChecks;    // bool DeployChecks(): what its own button checks before running
		public FieldInfo Status;           // currentStatus, set to Storage once it has run
		public object Storage;

		static readonly Hooks stock = new Hooks { Kind = Kind.Stock };
		static readonly Hooks unsupported = new Hooks { Kind = Kind.Unsupported };
		static readonly Dictionary<Type, Hooks> known = new Dictionary<Type, Hooks>();
		static readonly HashSet<Type> warned = new HashSet<Type>();

		const BindingFlags PUBLIC = BindingFlags.Public | BindingFlags.Instance;
		const BindingFlags ANY = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
		const BindingFlags STATIC = BindingFlags.Public | BindingFlags.Static;

		public static Hooks Of(ModuleScienceExperiment exp)
		{
			Type t = exp.GetType();
			if (t == typeof(ModuleScienceExperiment))
				return stock;
			Hooks h;
			if (known.TryGetValue(t, out h))
				return h;
			try
			{
				h = Station(t);
				if (h == null)
					h = DMagic(t);
			}
			catch (Exception e)
			{
				Debug.LogWarning("[SudosPseudoScience] Couldn't look at " + t.FullName + ": " + e.Message);
				h = null;
			}
			if (h == null)
				h = unsupported;
			known[t] = h;
			return h;
		}

		// Once per type, so a mod that changed doesn't fill the log.
		public static void Warn(object module, Exception e)
		{
			Type t = module.GetType();
			if (warned.Add(t))
				Debug.LogWarning("[SudosPseudoScience] " + t.FullName + " didn't answer as expected: " +
					(e.InnerException != null ? e.InnerException.Message : e.Message));
		}

		static Hooks Station(Type t)
		{
			bool station = false;
			for (Type b = t; b != null && b != typeof(ModuleScienceExperiment); b = b.BaseType)
			{
				if (b.FullName == "StationScience.StationExperiment")
					station = true;
			}
			if (!station)
				return null;
			Hooks h = new Hooks();
			h.Kind = Kind.Station;
			h.Finished = Method(t, "Finished", PUBLIC, typeof(bool));
			h.DeployChecks = Method(t, "DeployChecks", PUBLIC, typeof(bool));
			if (h.Finished == null)
				return null;
			h.Status = t.GetField("currentStatus", PUBLIC);
			if (h.Status != null && h.Status.FieldType.IsEnum)
			{
				try
				{
					h.Storage = Enum.Parse(h.Status.FieldType, "Storage");
				}
				catch (ArgumentException)
				{
					h.Status = null;
				}
			}
			else
			{
				h.Status = null;
			}
			return h;
		}

		static Hooks DMagic(Type t)
		{
			MethodInfo can = Method(t, "canConduct", PUBLIC, typeof(bool));
			MethodInfo gather = t.GetMethod("gatherScienceData", PUBLIC, null, new Type[] { typeof(bool) }, null);
			MethodInfo sit = Method(t, "getSituation", PUBLIC, typeof(ExperimentSituations));
			MethodInfo biome = t.GetMethod("getBiome", PUBLIC, null, new Type[] { typeof(ExperimentSituations) }, null);
			if (can == null || gather == null || sit == null || biome == null || biome.ReturnType != typeof(string))
				return null;
			Hooks h = new Hooks();
			h.Kind = Kind.DMagic;
			h.CanConduct = can;
			h.Gather = gather;
			h.Situation = sit;
			h.Biome = biome;
			h.PrepareBiome = t.GetMethod("getAnomValues", ANY, null, Type.EmptyTypes, null);
			h.AsteroidReports = Flag(t, "asteroidReports");
			h.OneShotField = Flag(t, "oneShot");
			if (h.AsteroidReports != null)
			{
				// DMagic's own API, in the same assembly as the module or one it's built on.
				for (Type b = t; b != null && b != typeof(ModuleScienceExperiment); b = b.BaseType)
				{
					Type api = b.Assembly.GetType("DMagic.DMAPI", false);
					if (api == null)
						api = b.Assembly.GetType("DMModuleScienceAnimateGeneric.DMSciAnimAPI", false);
					if (api == null)
						continue;
					h.AsteroidNear = api.GetMethod("isAsteroidNear", STATIC, null, Type.EmptyTypes, null);
					h.AsteroidGrappled = api.GetMethod("isAsteroidGrappled", STATIC, null, Type.EmptyTypes, null);
					h.AsteroidSubject = api.GetMethod("getAsteroidSubject", STATIC, null, new Type[] { typeof(ModuleScienceExperiment) }, null);
					break;
				}
			}
			return h;
		}

		static MethodInfo Method(Type t, string name, BindingFlags flags, Type returns)
		{
			MethodInfo m = t.GetMethod(name, flags, null, Type.EmptyTypes, null);
			return m != null && m.ReturnType == returns ? m : null;
		}

		static FieldInfo Flag(Type t, string name)
		{
			FieldInfo f = t.GetField(name, PUBLIC);
			return f != null && f.FieldType == typeof(bool) ? f : null;
		}

		public bool OneShot(ModuleScienceExperiment exp)
		{
			if (!exp.rerunnable)
				return true;
			return OneShotField != null && (bool)OneShotField.GetValue(exp);
		}

		// True when a DMagic experiment would file its result under a nearby asteroid instead of the body below.
		public bool AtAsteroid(ModuleScienceExperiment exp)
		{
			if (AsteroidReports == null || !(bool)AsteroidReports.GetValue(exp))
				return false;
			bool near = AsteroidNear != null && (bool)AsteroidNear.Invoke(null, null);
			bool held = AsteroidGrappled != null && (bool)AsteroidGrappled.Invoke(null, null);
			return near || held;
		}
	}

	// SCANsat's science module. It isn't a stock experiment: it turns the map its scanners have covered into a result,
	// worth more as more of the body is mapped.
	public class ScanHooks
	{
		public const string TYPE = "SCANsat.SCAN_PartModules.SCANexperiment";

		public MethodInfo Available;   // ScienceData getAvailableScience(): what analysing now would give
		public MethodInfo Gather;      // void gatherScienceData(bool silent)
		public FieldInfo ExperimentType; // string, the experiment's id

		static readonly Dictionary<Type, ScanHooks> known = new Dictionary<Type, ScanHooks>();
		static readonly Dictionary<string, string> titles = new Dictionary<string, string>();
		static int installed = -1;

		// False without SCANsat, so the vessel's parts aren't looked through for nothing.
		public static bool Installed
		{
			get
			{
				if (installed < 0)
				{
					installed = 0;
					foreach (AssemblyLoader.LoadedAssembly a in AssemblyLoader.loadedAssemblies)
					{
						if (a.assembly != null && a.assembly.GetType(TYPE, false) != null)
							installed = 1;
					}
				}
				return installed == 1;
			}
		}

		public static ScanHooks Of(PartModule m)
		{
			Type t = m.GetType();
			ScanHooks h;
			if (known.TryGetValue(t, out h))
				return h;
			h = null;
			if (t.FullName == TYPE && m is IScienceDataContainer)
			{
				const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
				h = new ScanHooks();
				h.Available = t.GetMethod("getAvailableScience", any, null, Type.EmptyTypes, null);
				h.Gather = t.GetMethod("gatherScienceData", BindingFlags.Public | BindingFlags.Instance, null, new Type[] { typeof(bool) }, null);
				h.ExperimentType = t.GetField("experimentType", any);
				if (h.Available == null || h.Available.ReturnType != typeof(ScienceData) || h.Gather == null ||
					h.ExperimentType == null || h.ExperimentType.FieldType != typeof(string))
				{
					Debug.LogWarning("[SudosPseudoScience] This SCANsat is different from the one it knows: its analysis is left to you.");
					h = null;
				}
			}
			known[t] = h;
			return h;
		}

		public string Id(PartModule m)
		{
			string id = ExperimentType.GetValue(m) as string;
			return id != null ? id : "";
		}

		public static string Title(string id)
		{
			string title;
			if (titles.TryGetValue(id, out title))
				return title;
			title = id;
			foreach (string listed in ResearchAndDevelopment.GetExperimentIDs())
			{
				if (listed == id)
				{
					ScienceExperiment e = ResearchAndDevelopment.GetExperiment(id);
					if (e != null && !string.IsNullOrEmpty(e.experimentTitle))
						title = e.experimentTitle;
				}
			}
			titles[id] = title;
			return title;
		}
	}
}
