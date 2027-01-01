# Shared functions for the parallel sessions of The Grass (see .claude/rules/sesiones.md).
# Dot-sourced by tools/reclamos.ps1 and .claude/hooks/reclamos.ps1.
# A session is identified by its worktree: .claude/worktrees/<nombre> is session <nombre>;
# the main checkout is the main (integrator) session. The claims registry lives in the git
# common dir, which all worktrees share and git never tracks.

$script:SesionPrincipal = 'main'
$script:NombreRegistro = 'grass-reclamos.json'
$script:NombreCerrojo = 'grass-reclamos.lock'

# Shared files only the main session writes: indexes, aggregates, vision, configuration and
# design-change reports. '*' also matches '/' (-like).
$script:RutasDeLaPrincipal = @(
    'CLAUDE.md', '.mcp.json', '.gitignore', '.claude/*', 'tools/*',
    'docs/*README.md', 'docs/00-vision/*',
    'docs/10-sistemas/mapa-de-sistemas.md', 'docs/10-sistemas/trazabilidad-borradores.md',
    'docs/20-arquitectura/requisitos-tecnicos.md', 'docs/20-arquitectura/manifiesto-de-control*',
    'production/informes/cambios-de-diseno/*'
)

function ConvertTo-RutaNormalizada {
    param([string]$Ruta)
    $limpia = ($Ruta -replace '\\', '/').TrimEnd('/')
    # "src/Simulation/../../CLAUDE.md" must count as CLAUDE.md (AI-06).
    if ($limpia -match '^[a-zA-Z]:/' -and $limpia -match '/\.{1,2}(/|$)') {
        $limpia = ([System.IO.Path]::GetFullPath($limpia) -replace '\\', '/').TrimEnd('/')
    }
    return $limpia
}

function Get-RaizDelWorktree {
    param([string]$Directorio)
    $raiz = & git -C $Directorio rev-parse --show-toplevel 2>$null
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrEmpty($raiz)) { return $null }
    return ConvertTo-RutaNormalizada $raiz
}

function Get-NombreDeSesion {
    param([string]$RaizDelWorktree)
    if ($RaizDelWorktree -match '/\.claude/worktrees/([^/]+)$') { return $Matches[1] }
    return $script:SesionPrincipal
}

function Get-DirectorioComunDeGit {
    param([string]$Directorio)
    $comun = & git -C $Directorio rev-parse --git-common-dir 2>$null
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrEmpty($comun)) { return $null }
    # Combine returns the second path when it is already absolute.
    return [System.IO.Path]::GetFullPath([System.IO.Path]::Combine($Directorio, $comun))
}

function Read-Reclamos {
    param([string]$DirectorioComun)
    $registro = Join-Path $DirectorioComun $script:NombreRegistro
    if (-not (Test-Path -LiteralPath $registro)) { return @() }
    $texto = [System.IO.File]::ReadAllText($registro)
    if ([string]::IsNullOrWhiteSpace($texto)) { return @() }
    # PowerShell 5.1 returns a JSON array as one object (an empty one for "[]"): iterate it.
    $reclamos = @()
    foreach ($reclamo in ($texto | ConvertFrom-Json)) {
        if ($null -ne $reclamo.sesion) { $reclamos += $reclamo }
    }
    return $reclamos
}

function Save-Reclamos {
    param([string]$DirectorioComun, [object[]]$Reclamos)
    $registro = Join-Path $DirectorioComun $script:NombreRegistro
    $json = ConvertTo-Json -InputObject @($Reclamos) -Depth 5
    [System.IO.File]::WriteAllText($registro, $json, (New-Object System.Text.UTF8Encoding($false)))
}

# Runs $Accion while holding an exclusive lock file, so two sessions never rewrite the
# registry at the same time.
function Invoke-ConCerrojo {
    param([string]$DirectorioComun, [scriptblock]$Accion)
    $cerrojo = Join-Path $DirectorioComun $script:NombreCerrojo
    $flujo = $null
    for ($intento = 0; $intento -lt 50 -and $null -eq $flujo; $intento++) {
        try { $flujo = [System.IO.File]::Open($cerrojo, 'CreateNew', 'Write', 'None') }
        catch { Start-Sleep -Milliseconds 100 }
    }
    if ($null -eq $flujo) { throw "No se pudo tomar el cerrojo $cerrojo (si no hay otra sesion usandolo, borralo)." }
    try { return & $Accion }
    finally {
        $flujo.Dispose()
        Remove-Item -LiteralPath $cerrojo -Force -ErrorAction SilentlyContinue
    }
}

function Test-RutaCoincide {
    param([string]$RutaRelativa, [string[]]$Patrones)
    foreach ($patron in $Patrones) {
        if ($RutaRelativa -like $patron) { return $true }
    }
    return $false
}

function Test-RutaDeLaPrincipal {
    param([string]$RutaRelativa)
    return Test-RutaCoincide $RutaRelativa $script:RutasDeLaPrincipal
}

# Two patterns overlap if the literal part before the first '*' of one is a prefix of the
# other's. Conservative: it may report an overlap that no real file shares.
function Test-PatronesSeSolapan {
    param([string]$A, [string]$B)
    $prefijoA = $A.Split('*')[0]
    $prefijoB = $B.Split('*')[0]
    return $prefijoA.StartsWith($prefijoB, [StringComparison]::OrdinalIgnoreCase) -or
           $prefijoB.StartsWith($prefijoA, [StringComparison]::OrdinalIgnoreCase)
}
