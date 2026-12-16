# Static scan of the architecture rules that need no judgement (CLAUDE.md, .claude/rules/simulation.md).
#   powershell -NoProfile -File tools/comprobar-premisas.ps1 [-Ruta src/Simulation/Roads,src/Simulation/World]
# Without -Ruta it scans src/Simulation and src/ModApi. Looks for: Godot in Simulation or ModApi, DateTime.Now/UtcNow,
# Random.Shared, new Random( without a seed, string.GetHashCode. A line with the marker "premisas-ok:" is skipped
# (the comment must say why). Exit code: 0 clean, 1 hits. ASCII only (Windows PowerShell 5.1).

param(
    [string[]]$Ruta = @(),
    [string]$Raiz = ''
)

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
if ([string]::IsNullOrEmpty($Raiz)) { $Raiz = Split-Path $PSScriptRoot -Parent }
$rutas = @($Ruta | ForEach-Object { $_ -split ',' } | Where-Object { $_ })
if ($rutas.Count -eq 0) { $rutas = @('src/Simulation', 'src/ModApi') }
$reglas = @(
    @{ Nombre = 'Godot en Simulation o ModApi'; Patron = '^\s*using\s+Godot|\bGodot\.[A-Z]'; Solo = '^src/(Simulation|ModApi)/' },
    @{ Nombre = 'DateTime.Now o UtcNow'; Patron = '\bDateTime\.(Utc)?Now\b'; Solo = '^src/(Simulation|ModApi)/' },
    @{ Nombre = 'Random.Shared'; Patron = '\bRandom\.Shared\b'; Solo = '^src/(Simulation|ModApi)/' },
    @{ Nombre = 'new Random() sin semilla'; Patron = '\bnew\s+Random\(\s*\)'; Solo = '^src/(Simulation|ModApi)/' },
    @{ Nombre = 'string.GetHashCode'; Patron = '\.GetHashCode\(\)'; Solo = '^src/(Simulation|ModApi)/' }
)
$hallazgos = 0
foreach ($r in $rutas) {
    $ruta = Join-Path $Raiz $r
    if (-not (Test-Path -LiteralPath $ruta)) { Write-Host "AVISO: no existe $r"; continue }
    $archivos = if ((Get-Item -LiteralPath $ruta).PSIsContainer) { Get-ChildItem $ruta -Recurse -Filter '*.cs' } else { Get-Item -LiteralPath $ruta }
    foreach ($a in $archivos) {
        if ($a.FullName -match '\\(obj|bin)\\') { continue }
        $relativa = $a.FullName.Substring($Raiz.TrimEnd('\').Length + 1).Replace('\', '/')
        foreach ($regla in $reglas) {
            if ($relativa -notmatch $regla.Solo) { continue }
            foreach ($hit in (Select-String -Path $a.FullName -Pattern $regla.Patron)) {
                # Implementing GetHashCode of a type on top of a stable hash is the allowed pattern.
                if ($hit.Line -match 'premisas-ok:|override\s+int\s+GetHashCode' -or $hit.Line.TrimStart().StartsWith('//')) { continue }
                $hallazgos++
                Write-Host "${relativa}:$($hit.LineNumber): $($regla.Nombre): $($hit.Line.Trim())"
            }
        }
    }
}
if ($hallazgos -eq 0) { Write-Host 'Premisas: sin hallazgos.'; exit 0 }
Write-Host "Premisas: $hallazgos hallazgos."
exit 1
