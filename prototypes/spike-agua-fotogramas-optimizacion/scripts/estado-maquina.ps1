# SPIKE — NO PARA PRODUCCIÓN / Pregunta: CFL local, trozos, fricción implícita, acequias / Fecha: 2026-11-28
# Prints (and appends to -Out) whether another session is using the machine: dotnet / Godot processes that are not this worktree's and
# not the compiler server. spike-agua-6 runs without a clock in parallel; every measurement records this line.
param([string]$Out = '')
$me = 'spike-agua-9'
$procs = Get-CimInstance Win32_Process | Where-Object { $_.Name -match '^(dotnet|Godot.*)\.exe$' -and $_.CommandLine -notmatch 'VBCSCompiler|MSBuild\.dll|vstest' -and $_.CommandLine -notmatch $me }
$other = @($procs | ForEach-Object { "$($_.ProcessId):$($_.Name):" + (($_.CommandLine -replace '\s+', ' ') | ForEach-Object { if ($_.Length -gt 160) { $_.Substring(0, 160) } else { $_ } }) })
$s6 = @($procs | Where-Object { $_.CommandLine -match 'spike-agua-6' }).Count -gt 0
# 2026-11-28 (resumed session): spike-agua-8 is the parallel session now (no clock, <= 4 threads)
#   it launches its bench with a relative path (sim\bin\...\Banco.dll), so a Banco.dll not of this worktree counts as spike-agua-8
#   (this session never runs its CPU bench during a GPU measurement)
$s8 = @($procs | Where-Object { $_.CommandLine -match 'spike-agua-8' -or $_.CommandLine -match 'Banco\.dll' }).Count -gt 0
$line = "MACHINE $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') spike-agua-6_active=$(if ($s6) {'yes'} else {'no'}) spike-agua-8_active=$(if ($s8) {'yes'} else {'no'}) other_dotnet_godot=$($other.Count) $($other -join ' | ')"
if ($Out) { Add-Content -Path $Out -Value $line }
Write-Output $line
