# Writes art/preview.html: the toolbar icon animating as it will in game (10 frames a second), with an on/off switch.
# Run after make_icons.ps1: powershell -File art\make_preview.ps1
$ErrorActionPreference = "Stop"
$icons = Join-Path $PSScriptRoot "..\GameData\SudosPseudoScience\Icons"
function Get-Uri([string]$name) { "data:image/png;base64," + [Convert]::ToBase64String([IO.File]::ReadAllBytes((Join-Path $icons "$name.png"))) }
$frames = @{}
foreach ($size in 38, 24) {
	$frames["on$size"] = (0..11 | ForEach-Object { '"' + (Get-Uri ("on_{0}_{1:D2}" -f $size, $_)) + '"' }) -join ","
	$frames["off$size"] = '"' + (Get-Uri "off_$size") + '"'
}
$html = @"
<!DOCTYPE html>
<html><head><meta charset="utf-8"><title>Sudo's Pseudo Science: toolbar icon</title>
<style>
body { background: #1b1d22; color: #ddd; font: 14px "Segoe UI", sans-serif; margin: 24px; }
h1 { font-size: 18px; margin: 0 0 4px; }
p { margin: 0 0 18px; color: #aaa; }
.row { display: flex; gap: 36px; align-items: flex-end; flex-wrap: wrap; }
.cell { text-align: center; }
.cell span { display: block; margin-top: 8px; color: #999; font-size: 12px; }
.bar { background: #2e3136; border: 1px solid #44484f; border-radius: 4px; padding: 6px; display: inline-block; }
img { image-rendering: pixelated; display: block; }
button { margin: 20px 0; font: inherit; padding: 6px 16px; background: #3a3f47; color: #eee; border: 1px solid #555; border-radius: 4px; cursor: pointer; }
</style></head><body>
<h1>Sudo's Pseudo Science: toolbar icon</h1>
<p>The real frames at the mod's speed. Right-clicking the button in game flips it the same way as this switch.</p>
<button id="flip">Switch off</button>
<div class="row">
  <div class="cell"><div class="bar"><img id="a" width="38" height="38"></div><span>stock, real size</span></div>
  <div class="cell"><div class="bar"><img id="b" width="24" height="24"></div><span>Blizzy's, real size</span></div>
  <div class="cell"><div class="bar"><img id="c" width="228" height="228"></div><span>stock, 6x</span></div>
  <div class="cell"><div class="bar"><img id="d" width="144" height="144"></div><span>Blizzy's, 6x</span></div>
</div>
<script>
const on38 = [$($frames.on38)], on24 = [$($frames.on24)];
const off38 = $($frames.off38), off24 = $($frames.off24);
let on = true, f = 0;
const a = document.getElementById("a"), b = document.getElementById("b"), c = document.getElementById("c"), d = document.getElementById("d");
function show() {
  const big = on ? on38[f] : off38, small = on ? on24[f] : off24;
  a.src = c.src = big; b.src = d.src = small;
}
setInterval(() => { if (on) { f = (f + 1) % 12; show(); } }, 100);
document.getElementById("flip").onclick = (e) => { on = !on; f = 0; e.target.textContent = on ? "Switch off" : "Switch on"; show(); };
show();
</script>
</body></html>
"@
$out = Join-Path $PSScriptRoot "preview.html"
[IO.File]::WriteAllText($out, $html, (New-Object System.Text.UTF8Encoding $false))
$out
