using System.Collections.Generic;
using System.Globalization;

namespace SudosPseudoScience
{
	// What each craft remembers: results the player discarded in the game's results window while on it, and whether
	// it may offer them again. Kept in the save by SudosPseudoScienceSave as short lines, and only for craft that have
	// something to remember:
	//   sps_askAgain = <craft id>,<ask again>,<after a wait>,<minutes>,<when worth more>    (only if changed)
	//   sps_discarded = <craft id>,<subject>,<worth then>,<game time then>
	public class Craft
	{
		public class Discard
		{
			public float Value;
			public double Time;
		}

		// Everything the mod writes into a save starts with sps_.
		const string ASK_AGAIN = "sps_askAgain";
		const string DISCARDED = "sps_discarded";
		// The wait before asking again: 5 minutes of game time to start with, up to an hour, in 5-minute steps.
		public const float WAIT_LEAST = 5f;
		public const float WAIT_MOST = 60f;
		const float WAIT = WAIT_LEAST;
		static readonly CultureInfo plain = CultureInfo.InvariantCulture;
		static readonly Dictionary<uint, Craft> all = new Dictionary<uint, Craft>();

		// Off: a result discarded on this craft is never run again on it. On: it can be, by the two choices below.
		public bool AskAgain;
		// Offer it again once this much game time has passed, if it's still worth at least what it was.
		public bool AfterWait = true;
		public float WaitMinutes = WAIT;
		// Offer it again as soon as it's worth more than it was.
		public bool WhenWorthMore = true;
		// By subject id.
		public readonly Dictionary<string, Discard> Discarded = new Dictionary<string, Discard>();

		public static Craft Of(Vessel v)
		{
			return v != null ? Get(v.persistentId) : null;
		}

		static Craft Get(uint id)
		{
			Craft c;
			if (!all.TryGetValue(id, out c))
			{
				c = new Craft();
				all[id] = c;
			}
			return c;
		}

		bool Changed
		{
			get { return AskAgain || !AfterWait || WaitMinutes != WAIT || !WhenWorthMore; }
		}

		public void Remember(string subject, float value)
		{
			Discard d;
			if (!Discarded.TryGetValue(subject, out d))
			{
				d = new Discard();
				Discarded[subject] = d;
			}
			d.Value = value;
			d.Time = Planetarium.GetUniversalTime();
		}

		// Why this craft holds back a result the player discarded on it, or null if it may offer it again.
		// 'value' is what the result would be worth now, counted the same way as when it was discarded.
		public string HeldBack(string subject, float value)
		{
			Discard d;
			if (!Discarded.TryGetValue(subject, out d))
				return null;
			if (!AskAgain)
				return "You discarded this";
			bool more = value > d.Value + 0.01f;
			bool asMuch = value >= d.Value - 0.01f;
			if (WhenWorthMore && more)
				return null;
			if (AfterWait && asMuch)
			{
				double left = d.Time + WaitMinutes * 60.0 - Planetarium.GetUniversalTime();
				if (left <= 0.0)
					return null;
				return "Discarded: asks again in " + Duration(left);
			}
			if (WhenWorthMore)
				return "Discarded: asks again if worth more";
			return "Discarded: worth less now";
		}

		public static string Duration(double seconds)
		{
			int minutes = (int)System.Math.Ceiling(seconds / 60.0);
			if (minutes < 60)
				return minutes + " min";
			int hours = minutes / 60;
			minutes %= 60;
			return minutes == 0 ? hours + " h" : hours + " h " + minutes + " min";
		}

		public static void Load(ConfigNode node)
		{
			all.Clear();
			foreach (string line in node.GetValues(ASK_AGAIN))
			{
				string[] p = line.Split(',');
				uint id;
				if (p.Length < 5 || !uint.TryParse(p[0], out id))
					continue;
				Craft c = Get(id);
				c.AskAgain = p[1] == "1";
				c.AfterWait = p[2] == "1";
				if (!float.TryParse(p[3], NumberStyles.Float, plain, out c.WaitMinutes))
					c.WaitMinutes = WAIT;
				c.WaitMinutes = UnityEngine.Mathf.Clamp(UnityEngine.Mathf.Round(c.WaitMinutes), WAIT_LEAST, WAIT_MOST);
				c.WhenWorthMore = p[4] == "1";
			}
			foreach (string line in node.GetValues(DISCARDED))
			{
				string[] p = line.Split(',');
				uint id;
				Discard d = new Discard();
				if (p.Length < 4 || !uint.TryParse(p[0], out id) || p[1].Length == 0 ||
					!float.TryParse(p[2], NumberStyles.Float, plain, out d.Value) ||
					!double.TryParse(p[3], NumberStyles.Float, plain, out d.Time))
					continue;
				Get(id).Discarded[p[1]] = d;
			}
		}

		// Craft that no longer exist are left out, so the lines don't pile up.
		public static void Save(ConfigNode node)
		{
			HashSet<uint> alive = null;
			if (FlightGlobals.Vessels != null && FlightGlobals.Vessels.Count > 0)
			{
				alive = new HashSet<uint>();
				foreach (Vessel v in FlightGlobals.Vessels)
				{
					if (v != null)
						alive.Add(v.persistentId);
				}
			}
			foreach (KeyValuePair<uint, Craft> kv in all)
			{
				if (alive != null && !alive.Contains(kv.Key))
					continue;
				Craft c = kv.Value;
				string id = kv.Key.ToString(plain);
				if (c.Changed)
					node.AddValue(ASK_AGAIN, id + "," + Bit(c.AskAgain) + "," + Bit(c.AfterWait) + "," +
						c.WaitMinutes.ToString("0", plain) + "," + Bit(c.WhenWorthMore));
				foreach (KeyValuePair<string, Discard> d in c.Discarded)
					node.AddValue(DISCARDED, id + "," + d.Key + "," + d.Value.Value.ToString("0.###", plain) + "," +
						d.Value.Time.ToString("0.#", plain));
			}
		}

		static string Bit(bool b)
		{
			return b ? "1" : "0";
		}
	}
}
