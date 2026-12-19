# Builds the toolbar icons from the wizard flask in art/source (made with PixelLab).
#   on_38_00..11, on_24_00..11: the animation while the mod is on. Sparkles twinkle around the flask and bubbles rise in it.
#   off_38, off_24: the same flask, still. No sparkles, no bubbles.
# 38px is for the stock toolbar, 24px for Blizzy's.
# Run: powershell -File art\make_icons.ps1
param(
	[string]$Out = (Join-Path $PSScriptRoot "..\GameData\SudosPseudoScience\Icons")
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$Frames = 12
# How bright each sparkle is in each frame, from its own start: dot, small plus, big plus, then gone.
$Twinkle = 1, 2, 3, 3, 2, 1, 0, 0, 0, 0, 0, 0

function C([string]$hex) { [System.Drawing.ColorTranslator]::FromHtml($hex) }

$Spark = @{
	yellow = @{ core = (C "#FFFFFF"); mid = (C "#FFF3B0"); arm = (C "#F5D547"); tip = (C "#C99A1E") }
	green  = @{ core = (C "#F2FFEC"); mid = (C "#B8FFA0"); arm = (C "#67E75B"); tip = (C "#2CA144") }
}
$BubbleLow = C "#B8F5B0"
$BubbleHigh = C "#F0FFF4"

$Specs = @(
	@{
		Size = 38; Source = "wizard_38.png"
		# The sparkle PixelLab drew beside the neck: removed so the off icon is still.
		Erase = @((26, 16), (25, 17), (26, 17), (27, 17), (26, 18), (27, 18), (26, 19))
		# The label PixelLab stuck on the flask, and its shadow: painted over with liquid.
		Sticker = @{ X0 = 15; X1 = 22; Y0 = 25; Y1 = 29; Extra = @((23, 27), (23, 28)) }
		Sparks = @(
			@{ X = 30; Y = 9; Colour = "yellow"; At = 0 },
			@{ X = 8; Y = 17; Colour = "green"; At = 3 },
			@{ X = 31; Y = 25; Colour = "yellow"; At = 6 },
			@{ X = 6; Y = 29; Colour = "green"; At = 9 }
		)
		# Each bubble's path from the bottom up, one step a frame, by its top-left pixel.
		# A big bubble is one pixel low down and 2x2 from row GrowAt up. It's drawn only over liquid, and pops at Pop.
		Bubbles = @(
			@{ At = 0; Big = $true; Path = @((13, 30), (13, 29), (13, 28), (13, 27), (13, 26), (14, 25), (15, 24), (16, 23)); Pop = (16, 22) },
			@{ At = 4; Big = $true; Path = @((24, 30), (24, 29), (24, 28), (23, 27), (23, 26), (22, 25), (21, 24), (20, 23)); Pop = (20, 22) },
			@{ At = 8; Big = $true; Path = @((18, 31), (18, 30), (18, 29), (18, 28), (18, 27), (18, 26), (18, 25), (18, 24), (18, 23)); Pop = (18, 22) },
			@{ At = 6; Big = $false; Path = @((14, 30), (14, 29), (13, 28), (14, 27), (13, 26), (14, 25), (15, 24), (15, 23)); Pop = (15, 22) }
		)
		GrowAt = 28
		Surface = 22
		MaxPhase = 3
	},
	@{
		# A nearest-pixel shrink of the 38px flask with its sparkle already gone, so nothing to erase.
		Size = 24; Source = "wizard_24.png"
		Erase = @()
		Sticker = @{ X0 = 9; X1 = 13; Y0 = 16; Y1 = 19; Extra = @((14, 17), (14, 18), (14, 19)) }
		Sparks = @(
			@{ X = 20; Y = 3; Colour = "yellow"; At = 0 },
			@{ X = 5; Y = 10; Colour = "green"; At = 3 },
			@{ X = 20; Y = 15; Colour = "yellow"; At = 6 },
			@{ X = 2; Y = 19; Colour = "green"; At = 9 }
		)
		Bubbles = @(
			@{ At = 0; Big = $false; Path = @((7, 20), (7, 19), (7, 18), (7, 17), (8, 16), (8, 15)); Pop = (9, 14) },
			@{ At = 4; Big = $false; Path = @((15, 20), (15, 19), (15, 18), (15, 17), (14, 16), (13, 15)); Pop = (12, 14) },
			@{ At = 8; Big = $false; Path = @((11, 20), (11, 19), (11, 18), (11, 17), (11, 16), (11, 15)); Pop = (11, 14) }
		)
		GrowAt = 0
		Surface = 14
		MaxPhase = 2   # sparkles stop at the small plus, so they don't swamp the flask
	}
)

function Read-Art([string]$path) {
	$src = New-Object System.Drawing.Bitmap $path
	$bmp = New-Object System.Drawing.Bitmap $src.Width, $src.Height, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
	for ($y = 0; $y -lt $src.Height; $y++) { for ($x = 0; $x -lt $src.Width; $x++) { $bmp.SetPixel($x, $y, $src.GetPixel($x, $y)) } }
	$src.Dispose()
	$bmp
}

function Set-Px($bmp, [int]$x, [int]$y, $colour) {
	if ($x -ge 0 -and $y -ge 0 -and $x -lt $bmp.Width -and $y -lt $bmp.Height) { $bmp.SetPixel($x, $y, $colour) }
}

function Copy-Art($bmp) {
	$bmp.Clone((New-Object System.Drawing.Rectangle 0, 0, $bmp.Width, $bmp.Height), [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
}

# Liquid is green: not the glass (bluer), the label (tan) or the outline (dark).
function Test-Liquid($c) {
	$c.A -eq 255 -and $c.G -ge 100 -and $c.G -ge 1.3 * $c.R -and $c.G -ge 1.15 * $c.B
}

# Paints liquid where the label was: each pixel blends the liquid around it, side to side and top to bottom, so it
# darkens with depth like the rest. Only the flask's clearly green liquid colours are used, not its teal edges.
function Remove-Sticker($bmp, $sticker) {
	$gone = @{}
	for ($y = $sticker.Y0; $y -le $sticker.Y1; $y++) { for ($x = $sticker.X0; $x -le $sticker.X1; $x++) { $gone["$x,$y"] = $true } }
	foreach ($p in $sticker.Extra) { $gone["$($p[0]),$($p[1])"] = $true }
	$palette = @{}
	for ($y = 0; $y -lt $bmp.Height; $y++) {
		for ($x = 0; $x -lt $bmp.Width; $x++) {
			$c = $bmp.GetPixel($x, $y)
			if (-not $gone["$x,$y"] -and (Test-Liquid $c) -and $c.G -ge 1.5 * $c.B) { $palette["$($c.R),$($c.G),$($c.B)"] = $c }
		}
	}
	$colours = @($palette.Values)
	# The nearest liquid that stays, stepping from (x, y) by (dx, dy).
	function Find-Kept([int]$x, [int]$y, [int]$dx, [int]$dy) {
		do { $x += $dx; $y += $dy } while ($x -gt 0 -and $y -gt 0 -and $x -lt $bmp.Width - 1 -and $y -lt $bmp.Height - 1 -and
			($gone["$x,$y"] -or -not (Test-Liquid $bmp.GetPixel($x, $y))))
		@($x, $y)
	}
	$fill = @{}
	foreach ($key in $gone.Keys) {
		$x = [int]$key.Split(",")[0]; $y = [int]$key.Split(",")[1]
		$sum = @(0.0, 0.0, 0.0)
		foreach ($axis in @(@(1, 0), @(0, 1))) {
			$a = Find-Kept $x $y (-$axis[0]) (-$axis[1]); $b = Find-Kept $x $y $axis[0] $axis[1]
			$ca = $bmp.GetPixel($a[0], $a[1]); $cb = $bmp.GetPixel($b[0], $b[1])
			$span = [math]::Max(1, ($b[0] - $a[0]) + ($b[1] - $a[1]))
			$t = (($x - $a[0]) + ($y - $a[1])) / $span
			$sum[0] += $ca.R + ($cb.R - $ca.R) * $t; $sum[1] += $ca.G + ($cb.G - $ca.G) * $t; $sum[2] += $ca.B + ($cb.B - $ca.B) * $t
		}
		$cr = $sum[0] / 2; $cg = $sum[1] / 2; $cbl = $sum[2] / 2
		$best = $null; $bd = [double]::MaxValue
		foreach ($p in $colours) {
			$d = ($p.R - $cr) * ($p.R - $cr) + ($p.G - $cg) * ($p.G - $cg) + ($p.B - $cbl) * ($p.B - $cbl)
			if ($d -lt $bd) { $bd = $d; $best = $p }
		}
		$fill[$key] = $best
	}
	foreach ($key in $fill.Keys) { Set-Px $bmp ([int]$key.Split(",")[0]) ([int]$key.Split(",")[1]) $fill[$key] }
}

function New-Base($spec) {
	$bmp = Read-Art (Join-Path $PSScriptRoot ("source\" + $spec.Source))
	foreach ($p in $spec.Erase) { Set-Px $bmp $p[0] $p[1] ([System.Drawing.Color]::Transparent) }
	if ($spec.Sticker) { Remove-Sticker $bmp $spec.Sticker }
	$bmp
}

function Add-Spark($bmp, [int]$x, [int]$y, [int]$phase, $col) {
	$arms = @((-1, 0), (1, 0), (0, -1), (0, 1))
	switch ($phase) {
		1 { Set-Px $bmp $x $y $col.mid }
		2 { Set-Px $bmp $x $y $col.core; foreach ($d in $arms) { Set-Px $bmp ($x + $d[0]) ($y + $d[1]) $col.arm } }
		3 {
			Set-Px $bmp $x $y $col.core
			foreach ($d in $arms) {
				Set-Px $bmp ($x + $d[0]) ($y + $d[1]) $col.mid
				Set-Px $bmp ($x + 2 * $d[0]) ($y + 2 * $d[1]) $col.tip
			}
		}
	}
}

# Which pixels are liquid, from the surface down: bubbles are drawn only there.
function Get-Liquid($bmp, [int]$top) {
	$mask = New-Object 'bool[,]' $bmp.Width, $bmp.Height
	for ($y = $top; $y -lt $bmp.Height; $y++) {
		for ($x = 0; $x -lt $bmp.Width; $x++) { $mask[$x, $y] = Test-Liquid $bmp.GetPixel($x, $y) }
	}
	, $mask
}

function Add-Bubble($bmp, $liquid, [int]$x, [int]$y, [bool]$big) {
	if (-not $big) { if ($liquid[$x, $y]) { Set-Px $bmp $x $y $BubbleHigh }; return }
	foreach ($d in @((0, 0), (1, 0), (0, 1), (1, 1))) {
		$px = $x + $d[0]; $py = $y + $d[1]
		if ($liquid[$px, $py]) { Set-Px $bmp $px $py $(if ($d[0] -eq 0 -and $d[1] -eq 0) { $BubbleHigh } else { $BubbleLow }) }
	}
}

function New-Frame($spec, $base, $liquid, [int]$frame) {
	$bmp = Copy-Art $base
	foreach ($s in $spec.Sparks) {
		$phase = [math]::Min($Twinkle[($frame - $s.At + $Frames) % $Frames], $spec.MaxPhase)
		Add-Spark $bmp $s.X $s.Y $phase $Spark[$s.Colour]
	}
	foreach ($b in $spec.Bubbles) {
		$t = ($frame - $b.At + $Frames) % $Frames
		if ($t -lt $b.Path.Count) {
			$p = $b.Path[$t]
			if ($p) { Add-Bubble $bmp $liquid $p[0] $p[1] ($b.Big -and $p[1] -lt $spec.GrowAt) }
		} elseif ($t -eq $b.Path.Count) {
			# The pop: a splash either side of where it broke the surface.
			$w = $(if ($b.Big) { 2 } else { 1 })
			Set-Px $bmp ($b.Pop[0] - 1) $b.Pop[1] $BubbleHigh
			Set-Px $bmp ($b.Pop[0] + $w) $b.Pop[1] $BubbleHigh
		}
	}
	$bmp
}

New-Item -ItemType Directory -Force $Out | Out-Null
Get-ChildItem $Out -Filter *.png | Where-Object { $_.Name -match "^(on|off)_" } | Remove-Item
foreach ($spec in $Specs) {
	$base = New-Base $spec
	$liquid = Get-Liquid $base $spec.Surface
	$base.Save((Join-Path $Out ("off_{0}.png" -f $spec.Size)), [System.Drawing.Imaging.ImageFormat]::Png)
	for ($f = 0; $f -lt $Frames; $f++) {
		$frame = New-Frame $spec $base $liquid $f
		$frame.Save((Join-Path $Out ("on_{0}_{1:D2}.png" -f $spec.Size, $f)), [System.Drawing.Imaging.ImageFormat]::Png)
		$frame.Dispose()
	}
	$base.Dispose()
	"Made off_{0} and {1} frames of on_{0}" -f $spec.Size, $Frames
}
