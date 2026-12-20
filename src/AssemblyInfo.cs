using System.Reflection;

[assembly: AssemblyTitle("SudosPseudoScience")]
[assembly: AssemblyDescription("Run pseudo science with Sudo's Pseudo Science techniques!")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion(SudosPseudoScience.Mod.VERSION)]

[assembly: KSPAssembly("SudosPseudoScience", 1, 0)]
// ToolbarController and ClickThroughBlocker aren't listed as dependencies: with one listed and missing, the game
// wouldn't load the mod at all. They're optional instead (see Optional.cs).
