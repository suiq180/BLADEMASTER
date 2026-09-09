$inputPath = "C:\Users\suiq1\.cursor\projects\e-BLADEMASTER-BLADEMASTER\agent-tools\384d9cff-f8d1-41f1-ace0-6708e708cba9.txt"
$outputPath = "e:\BLADEMASTER\BLADEMASTER\GameViewCapture.png"

# The tool output file contains a JSON payload; strip any leading non-JSON lines.
$raw = Get-Content $inputPath -Raw
$jsonStart = $raw.IndexOf("{")
if ($jsonStart -lt 0) { throw "No JSON object found in $inputPath" }
$jsonText = $raw.Substring($jsonStart)

$payload = $jsonText | ConvertFrom-Json
$img = $payload.content | Where-Object { $_.type -eq "image" } | Select-Object -First 1
if (-not $img -or -not $img.data) { throw "No image data found in payload" }

[IO.File]::WriteAllBytes($outputPath, [Convert]::FromBase64String($img.data))
Write-Output $outputPath

