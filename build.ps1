# Builds GameData\SudosPseudoScience\Plugins\SudosPseudoScience.dll against your own KSP install.
# Run: powershell -File build.ps1 [-Ksp "<KSP folder>"] [-Install]
# Without -Ksp it finds KSP in your Steam libraries.
# -Install copies GameData\SudosPseudoScience into the game's GameData afterwards.
param(
	[string]$Ksp,
	[switch]$Install
)
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

# KSP's folder in any of Steam's libraries, or nothing.
function Find-SteamKsp {
	$steam = $null
	foreach ($key in "HKCU:\Software\Valve\Steam", "HKLM:\SOFTWARE\WOW6432Node\Valve\Steam") {
		$p = Get-ItemProperty $key -ErrorAction SilentlyContinue
		if ($p -and $p.SteamPath) { $steam = $p.SteamPath; break }
		if ($p -and $p.InstallPath) { $steam = $p.InstallPath; break }
	}
	if (-not $steam) { return $null }
	$libraries = @($steam)
	$vdf = Join-Path $steam "steamapps\libraryfolders.vdf"
	if (Test-Path $vdf) {
		foreach ($m in [regex]::Matches((Get-Content $vdf -Raw), '"path"\s+"([^"]+)"')) { $libraries += $m.Groups[1].Value.Replace('\\', '\') }
	}
	foreach ($library in $libraries) {
		$dir = Join-Path $library "steamapps\common\Kerbal Space Program"
		if (Test-Path (Join-Path $dir "KSP_x64_Data\Managed")) { return $dir }
	}
	return $null
}

if (-not $Ksp) { $Ksp = Find-SteamKsp }
if (-not $Ksp) { throw "Couldn't find KSP in your Steam libraries: pass -Ksp `"<your KSP folder>`"" }
$managed = Join-Path $Ksp "KSP_x64_Data\Managed"
$gd = Join-Path $Ksp "GameData"
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $managed)) { throw "KSP not found at $Ksp" }
$toolbar = Get-ChildItem $gd -Recurse -Filter ToolbarControl.dll | Select-Object -First 1 -ExpandProperty FullName
$blocker = Get-ChildItem $gd -Recurse -Filter ClickThroughBlocker.dll | Select-Object -First 1 -ExpandProperty FullName
if (-not $toolbar -or -not $blocker) { throw "ToolbarControl and ClickThroughBlocker must be installed in $gd" }

$refs = @("mscorlib", "System", "System.Core", "Assembly-CSharp", "UnityEngine", "UnityEngine.CoreModule",
	"UnityEngine.IMGUIModule", "UnityEngine.TextRenderingModule", "UnityEngine.UI", "UnityEngine.ImageConversionModule", "UnityEngine.InputLegacyModule", "UnityEngine.AudioModule") | ForEach-Object { "/r:" + (Join-Path $managed "$_.dll") }
$refs += "/r:$toolbar", "/r:$blocker"
$out = Join-Path $root "GameData\SudosPseudoScience\Plugins\SudosPseudoScience.dll"
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
$src = Get-ChildItem (Join-Path $root "src") -Filter *.cs | ForEach-Object { $_.FullName }

& $csc /nologo /noconfig /nostdlib+ /target:library /optimize+ /codepage:65001 /warn:4 "/out:$out" $refs $src
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
"Built $out"

if ($Install) {
	$dest = Join-Path $gd "SudosPseudoScience"
	New-Item -ItemType Directory -Force $dest | Out-Null
	# Copy everything but PluginData, so an install never overwrites the player's settings.
	robocopy (Join-Path $root "GameData\SudosPseudoScience") $dest /E /XD PluginData /NFL /NDL /NJH /NJS /NP | Out-Null
	if ($LASTEXITCODE -ge 8) { throw "Install failed" }
	"Installed to $dest"
}
