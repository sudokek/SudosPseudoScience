namespace SudosPseudoScience
{
	// Keeps a save's own settings in its save file (persistent.sfs and quicksaves), when the player wants that.
	// Saves without it use the shared settings. Since it's in the save, reverting a flight or loading an older save
	// brings back the settings it had then. Sandbox games have no science, so they don't get one.
	// It also keeps what each craft remembers (see Craft): its discarded results and its "ask again" choices.
	// Saves record this class by name, so renaming it would lose every save's own settings.
	[KSPScenario(ScenarioCreationOptions.AddToNewCareerGames | ScenarioCreationOptions.AddToExistingCareerGames |
		ScenarioCreationOptions.AddToNewScienceSandboxGames | ScenarioCreationOptions.AddToExistingScienceSandboxGames,
		GameScenes.FLIGHT)]
	public class SudosPseudoScienceSave : ScenarioModule
	{
		public static SudosPseudoScienceSave Instance;

		public override void OnAwake()
		{
			Instance = this;
		}

		// Everything the mod writes into a save starts with sps_, and anything without it is ignored: a save from
		// before that rule uses the shared settings.
		const string OWN = "sps_ownSettings";
		const string RULES = "sps_settings";

		public override void OnLoad(ConfigNode node)
		{
			Instance = this;
			bool own = false;
			node.TryGetValue(OWN, ref own);
			ConfigNode rules = node.GetNode(RULES);
			if (own && rules != null)
				Settings.UseSave(rules);
			else
				Settings.UseShared();
			Craft.Load(node);
			if (Sampler.Instance != null)
				Sampler.Instance.ScanSoon();
		}

		public override void OnSave(ConfigNode node)
		{
			node.AddValue(OWN, Settings.PerSave);
			if (Settings.PerSave)
				Settings.WriteRules(node.AddNode(RULES));
			Craft.Save(node);
		}

		void OnDestroy()
		{
			if (Instance != this)
				return;
			Instance = null;
			// Leaving this save: the next one starts from the shared settings until it says otherwise.
			if (Settings.PerSave)
				Settings.UseShared();
		}
	}
}
