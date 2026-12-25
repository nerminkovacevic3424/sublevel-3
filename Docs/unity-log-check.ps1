# Copies the tail of Unity's Editor.log (and the list of Unity processes) next to this script, so Claude can read it.
$out = Join-Path $PSScriptRoot 'unity-log-tail.txt'
$log = Join-Path $env:LOCALAPPDATA 'Unity\Editor\Editor.log'
$lines = @()
$lines += "Log: $log  (last write: $((Get-Item $log -ErrorAction SilentlyContinue).LastWriteTime))"
$lines += Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | ForEach-Object { "PROC $($_.ProcessId): $($_.CommandLine.Substring(0, [Math]::Min(220, $_.CommandLine.Length)))" }
$lines += '---- matches ----'
$lines += Select-String -Path $log -Pattern 'error|Exception|Phase1|_Project|Domain Reload|Reloading assemblies|Safe Mode' -ErrorAction SilentlyContinue | Select-Object -Last 60 | ForEach-Object Line
$lines += '---- tail ----'
$lines += Get-Content $log -Tail 60 -ErrorAction SilentlyContinue
Set-Content -Path $out -Value $lines -Encoding UTF8
"Wrote $out"
