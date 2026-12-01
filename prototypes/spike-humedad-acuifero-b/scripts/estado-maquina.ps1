# SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-7b (copiado del spike 9 y simplificado) / Fecha: 2026-12-01
# Prints (and appends to -Out) the dotnet / Godot processes that are not this worktree's (another session using the machine).
param([string]$Out = '')
$me = 'spike-humedad-b'
$procs = Get-CimInstance Win32_Process | Where-Object { $_.Name -match '^(dotnet|Godot.*)\.exe$' -and $_.CommandLine -notmatch 'VBCSCompiler|MSBuild\.dll|vstest' -and $_.CommandLine -notmatch $me }
$other = @($procs | ForEach-Object { "$($_.ProcessId):$($_.Name):" + (($_.CommandLine -replace '\s+', ' ') | ForEach-Object { if ($_.Length -gt 160) { $_.Substring(0, 160) } else { $_ } }) })
$line = "MACHINE $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') other_dotnet_godot=$($other.Count) $($other -join ' | ')"
if ($Out) { Add-Content -Path $Out -Value $line }
Write-Output $line
