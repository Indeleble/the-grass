# SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7f estabilidad del agua (copiado de spike-compuerta) / Fecha: 2026-12-03
# Prints the dotnet / Godot processes that are not this worktree's (another session using the machine), the CPU load and the GPU load.
$me = 'spike-remedio-agua' # S-7g (2026-12-04): copied from spike-estabilidad-agua
$procs = Get-CimInstance Win32_Process | Where-Object { $_.Name -match '^(dotnet|Godot.*)\.exe$' -and $_.CommandLine -notmatch 'VBCSCompiler|MSBuild\.dll|vstest' -and $_.CommandLine -notmatch $me }
$other = @($procs | ForEach-Object { "$($_.ProcessId):$($_.Name)" })
$cpu = (Get-CimInstance Win32_Processor | Measure-Object -Property LoadPercentage -Average).Average
$gpu = (& nvidia-smi --query-gpu=utilization.gpu,clocks.sm,temperature.gpu --format=csv,noheader) -join ' '
Write-Output "MACHINE $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') cpu_load=$cpu% gpu=[$gpu] other_dotnet_godot=$($other.Count) $($other -join ' | ')"
