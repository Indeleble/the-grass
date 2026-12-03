# SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7 (copiado de spike-humedad-acuifero-b) / Fecha: 2026-12-03
# Prints the dotnet / Godot processes that are not this worktree's (another session using the machine).
$me = 'spike-esquina'
$procs = Get-CimInstance Win32_Process | Where-Object { $_.Name -match '^(dotnet|Godot.*)\.exe$' -and $_.CommandLine -notmatch 'VBCSCompiler|MSBuild\.dll|vstest' -and $_.CommandLine -notmatch $me }
$other = @($procs | ForEach-Object { "$($_.ProcessId):$($_.Name)" })
Write-Output "MACHINE $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') other_dotnet_godot=$($other.Count) $($other -join ' | ')"
