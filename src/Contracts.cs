using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Contracts;
using Contracts.Parameters;
using FinePrint;
using FinePrint.Contracts.Parameters;
using FinePrint.Utilities;
using UnityEngine;

namespace SudosPseudoScience
{
	// Something an active contract asks for that an experiment here could give.
	public class Want
	{
		// The contract's title, for the row.
		public string Contract;
		// The experiment it wants, by id; empty for any.
		public string Experiment;
		// It's done the moment the experiment runs (a survey): a second copy of a result counts.
		// Otherwise it's done once a result reaches home, so one result aboard is enough.
		public bool EvenCopies;
		// Whether a result filed under this subject is what it asks for.
		public Func<ScienceSubject, bool> Fits;
		// Already being run for this look.
		public bool Used;
	}

	// "Run what contracts need": the game's own science contracts (surveys and "collect science"), and Contract
	// Configurator's, found by name so it doesn't need to be installed. Each is matched the way its own code checks it.
	public static class ContractWants
	{
		const BindingFlags ANY = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

		static bool looked;
		static FieldInfo surveyExperiment;  // string experiment
		static FieldInfo surveyBand;        // FlightBand band
		static FieldInfo surveyAltitude;    // double thresholdAltitude
		static FieldInfo surveyBody;        // CelestialBody targetBody
		static FieldInfo surveySubmitted;   // bool submittedWaypoint: its waypoint is on the map

		static Type custom;                 // ContractConfigurator.Parameters.CollectScienceCustom
		static PropertyInfo customBiome;    // string biome
		static PropertyInfo customSituation; // ExperimentSituations? situation
		static PropertyInfo customLocation; // BodyLocation? location
		static PropertyInfo customExperiments; // List<string> experiment
		static PropertyInfo customRecovery; // ScienceRecoveryMethod recoveryMethod: None (0) is done when it runs
		static FieldInfo customDone;        // Dictionary<string, bool> recoveryDone, by experiment id
		static MemberInfo customBody;       // CelestialBody targetBody, from its base class

		static void Look()
		{
			if (looked)
				return;
			looked = true;
			Type s = typeof(SurveyWaypointParameter);
			surveyExperiment = s.GetField("experiment", ANY);
			surveyBand = s.GetField("band", ANY);
			surveyAltitude = s.GetField("thresholdAltitude", ANY);
			surveyBody = s.GetField("targetBody", ANY);
			surveySubmitted = s.GetField("submittedWaypoint", ANY);
			foreach (AssemblyLoader.LoadedAssembly a in AssemblyLoader.loadedAssemblies)
			{
				Type t = a.assembly.GetType("ContractConfigurator.Parameters.CollectScienceCustom", false);
				if (t == null)
					continue;
				customBiome = t.GetProperty("biome", ANY);
				customSituation = t.GetProperty("situation", ANY);
				customLocation = t.GetProperty("location", ANY);
				customExperiments = t.GetProperty("experiment", ANY);
				customRecovery = t.GetProperty("recoveryMethod", ANY);
				customDone = t.GetField("recoveryDone", ANY);
				customBody = Inherited(t, "targetBody");
				if (customExperiments != null && customRecovery != null && customDone != null)
					custom = t;
				break;
			}
		}

		// A field or property of the type or any type it's built on, private ones included.
		static MemberInfo Inherited(Type t, string name)
		{
			for (; t != null; t = t.BaseType)
			{
				FieldInfo f = t.GetField(name, ANY | BindingFlags.DeclaredOnly);
				if (f != null)
					return f;
				PropertyInfo p = t.GetProperty(name, ANY | BindingFlags.DeclaredOnly);
				if (p != null)
					return p;
			}
			return null;
		}

		static object Get(MemberInfo m, object from)
		{
			FieldInfo f = m as FieldInfo;
			if (f != null)
				return f.GetValue(from);
			PropertyInfo p = m as PropertyInfo;
			return p != null ? p.GetValue(from, null) : null;
		}

		// Everything unfinished in active contracts that this vessel, here and now, could give.
		public static List<Want> Find(Vessel v, ExperimentSituations sit)
		{
			List<Want> wants = new List<Want>();
			if (ContractSystem.Instance == null || ContractSystem.Instance.Contracts == null)
				return wants;
			Look();
			foreach (Contract c in ContractSystem.Instance.Contracts)
			{
				if (c == null || c.ContractState != Contract.State.Active)
					continue;
				foreach (ContractParameter p in c.AllParameters)
				{
					if (p == null || p.State != ParameterState.Incomplete)
						continue;
					try
					{
						if (p is SurveyWaypointParameter)
							Survey((SurveyWaypointParameter)p, c, v, wants);
						else if (p is CollectScience)
							Collect((CollectScience)p, c, v, sit, wants);
						else if (custom != null && custom.IsInstanceOfType(p))
							Custom(p, c, wants);
					}
					catch (Exception e)
					{
						Debug.LogWarning("[SudosPseudoScience] Couldn't read a contract (" + p.GetType().Name + "): " + e.Message);
					}
				}
			}
			return wants;
		}

		// A survey is done when its experiment runs in the waypoint's range and height band, the checks its own code makes
		// (SurveyWaypointParameter.CheckExperimentResults).
		static void Survey(SurveyWaypointParameter p, Contract c, Vessel v, List<Want> wants)
		{
			if (surveyExperiment == null || surveyBand == null || surveyAltitude == null || surveyBody == null || surveySubmitted == null)
				return;
			if (p.wp == null || !(bool)surveySubmitted.GetValue(p) || WaypointManager.Instance() == null)
				return;
			if (surveyBody.GetValue(p) as CelestialBody != v.mainBody)
				return;
			FlightBand band = (FlightBand)surveyBand.GetValue(p);
			if (VesselUtilities.GetFlightBand((double)surveyAltitude.GetValue(p), v) != band)
				return;
			if (WaypointManager.Instance().LateralDistanceToVessel(p.wp, v) >= SurveyWaypointParameter.TriggerRange(band))
				return;
			string id = surveyExperiment.GetValue(p) as string;
			if (string.IsNullOrEmpty(id))
				return;
			Want w = new Want();
			w.Contract = c.Title;
			w.Experiment = id;
			w.EvenCopies = true;
			w.Fits = delegate(ScienceSubject s) { return s.id.StartsWith(id + "@"); };
			wants.Add(w);
		}

		// The game's "collect science" is done once any result from the body, on its surface or in space above it,
		// reaches home.
		static void Collect(CollectScience p, Contract c, Vessel v, ExperimentSituations sit, List<Want> wants)
		{
			CelestialBody body = p.TargetBody;
			BodyLocation where = p.TargetLocation;
			if (body == null || body != v.mainBody || !At(where, sit))
				return;
			Want w = new Want();
			w.Contract = c.Title;
			w.Experiment = "";
			w.Fits = delegate(ScienceSubject s) { return s.IsFromBody(body) && From(where, s); };
			wants.Add(w);
		}

		// Contract Configurator's "collect science": one result for each experiment it lists, from the body, biome,
		// situation and location it names. With no way of bringing it home asked for, it's done when the experiment runs.
		static void Custom(ContractParameter p, Contract c, List<Want> wants)
		{
			IList listed = customExperiments.GetValue(p, null) as IList;
			IDictionary done = customDone.GetValue(p) as IDictionary;
			bool onRun = Convert.ToInt32(customRecovery.GetValue(p, null)) == 0;
			CelestialBody body = customBody != null ? Get(customBody, p) as CelestialBody : null;
			string biome = customBiome != null ? customBiome.GetValue(p, null) as string : null;
			object situation = customSituation != null ? customSituation.GetValue(p, null) : null;
			object location = customLocation != null ? customLocation.GetValue(p, null) : null;
			if (listed == null || listed.Count == 0)
				listed = new List<string> { "" };
			string place = string.IsNullOrEmpty(biome) ? null : biome.Replace(" ", "");
			foreach (object o in listed)
			{
				string id = o as string ?? "";
				if (done != null && done.Contains(id))
					continue;
				Want w = new Want();
				w.Contract = c.Title;
				w.Experiment = id;
				w.EvenCopies = onRun;
				w.Fits = delegate(ScienceSubject s)
				{
					if (id.Length > 0 && !s.id.StartsWith(id + "@")) return false;
					if (body != null && !s.IsFromBody(body)) return false;
					if (place != null && !s.id.EndsWith(place)) return false;
					if (situation != null && !s.IsFromSituation((ExperimentSituations)situation)) return false;
					if (location != null && !From((BodyLocation)location, s)) return false;
					return true;
				};
				wants.Add(w);
			}
		}

		static bool At(BodyLocation where, ExperimentSituations sit)
		{
			if (where == BodyLocation.Surface)
				return sit == ExperimentSituations.SrfLanded || sit == ExperimentSituations.SrfSplashed;
			return sit == ExperimentSituations.InSpaceLow || sit == ExperimentSituations.InSpaceHigh;
		}

		static bool From(BodyLocation where, ScienceSubject s)
		{
			if (where == BodyLocation.Surface)
				return s.IsFromSituation(ExperimentSituations.SrfLanded) || s.IsFromSituation(ExperimentSituations.SrfSplashed);
			return s.IsFromSituation(ExperimentSituations.InSpaceLow) || s.IsFromSituation(ExperimentSituations.InSpaceHigh);
		}
	}
}
