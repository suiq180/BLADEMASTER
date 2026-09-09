# Generates short mono PCM WAV placeholders for Unity Resources/BM_Audio.
$ErrorActionPreference = 'Stop'
# This script lives in <repo>/Tools
$repoRoot = Split-Path $PSScriptRoot -Parent
$outDir = Join-Path $repoRoot 'Assets\Resources\BM_Audio'
if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir | Out-Null }

$sr = 44100
$twoPi = [Math]::PI * 2.0

function Write-WavBytes([string]$path, [byte[]]$pcm16le) {
    $dataSize = $pcm16le.Length
    $fs = [System.IO.File]::Create($path)
    $bw = New-Object System.IO.BinaryWriter $fs
    try {
        $bw.Write([char[]]'RIFF')
        $bw.Write([uint32](36 + $dataSize))
        $bw.Write([char[]]'WAVE')
        $bw.Write([char[]]'fmt ')
        $bw.Write([uint32]16)
        $bw.Write([uint16]1)
        $bw.Write([uint16]1)
        $bw.Write([uint32]$sr)
        $bw.Write([uint32]($sr * 2))
        $bw.Write([uint16]2)
        $bw.Write([uint16]16)
        $bw.Write([char[]]'data')
        $bw.Write([uint32]$dataSize)
        $bw.Write($pcm16le)
    }
    finally {
        $bw.Close()
        $fs.Close()
    }
}

function New-Pcm16([int]$numSamples, [scriptblock]$getSample) {
    $bytes = New-Object byte[] ($numSamples * 2)
    for ($i = 0; $i -lt $numSamples; $i++) {
        $t = $i / [double]$sr
        $s = [double](& $getSample $t $i)
        if ($s -gt 1.0) { $s = 1.0 }
        if ($s -lt -1.0) { $s = -1.0 }
        $i16 = [int16][Math]::Round($s * 26000.0)
        $bytes[$i * 2]     = [byte]($i16 -band 0xFF)
        $bytes[$i * 2 + 1] = [byte](($i16 -shr 8) -band 0xFF)
    }
    return $bytes
}

$rndF = [System.Random]::new(44100)
$footSamples = [int][Math]::Ceiling($sr * 0.11)
$footBytes = New-Pcm16 $footSamples {
    param($t, $i)
    $env = [Math]::Exp(-$t * 24.0)
    $thud = [Math]::Sin($twoPi * 78.0 * $t) * 0.5
    $grain = ($rndF.NextDouble() * 2.0 - 1.0) * 0.42
    return ($thud + $grain) * $env
}
Write-WavBytes (Join-Path $outDir 'FootstepDirt.wav') $footBytes

$rndS = [System.Random]::new(88200)
$slashSamples = [int][Math]::Ceiling($sr * 0.13)
$slashBytes = New-Pcm16 $slashSamples {
    param($t, $i)
    $env = [Math]::Exp(-$t * 32.0)
    $f = 420.0 + 900.0 * $t / 0.12
    $body = [Math]::Sin($twoPi * $f * $t) * 0.55
    $air = ($rndS.NextDouble() * 2.0 - 1.0) * 0.22
    return ($body + $air) * $env * 1.05
}
Write-WavBytes (Join-Path $outDir 'SkillCrossSlash.wav') $slashBytes

Write-Host "OK: $outDir"
