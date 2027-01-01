# Prepares the git worktree of a parallel session of The Grass (see .claude/rules/sesiones.md).
# Called by tools\claude-grass.cmd <nombre>. Creates .claude/worktrees/<nombre> on branch
# sesion/<nombre>, branched from the local main (not origin/main, which `claude -w` would use).
# Reuses the worktree if it already exists; stops if the folder is there but is not a worktree of this
# repository (git would answer from the main checkout). Copies settings.local.json, which git does not track.

param([Parameter(Mandatory = $true)][string]$Nombre)

# Native git writes progress to stderr; exit codes are checked instead.
$ErrorActionPreference = 'Continue'

if ($Nombre -notmatch '^[a-z0-9]+(-[a-z0-9]+)*$') {
    Write-Host "Nombre de sesion no valido: '$Nombre'. Usa kebab-case sin tildes (por ejemplo, tiempo-r16)."
    exit 1
}
if ($Nombre -eq 'main') {
    Write-Host "'main' es la sesion principal: lanzala sin nombre."
    exit 1
}

. (Join-Path $PSScriptRoot 'reclamos-comun.ps1')

$root = Split-Path -Parent $PSScriptRoot
$worktree = Join-Path $root ".claude\worktrees\$Nombre"
$branch = "sesion/$Nombre"

function Test-EsWorktree {
    # Inside a leftover folder git climbs to the main checkout, so the root it reports is another one.
    if ((Get-RaizDelWorktree $worktree) -ne (ConvertTo-RutaNormalizada $worktree)) { return $false }
    return (Get-DirectorioComunDeGit $worktree) -eq (Get-DirectorioComunDeGit $root)
}

if (-not (Test-Path -LiteralPath $worktree)) {
    & git -C $root show-ref --verify --quiet "refs/heads/$branch"
    if ($LASTEXITCODE -eq 0) {
        & git -C $root worktree add $worktree $branch
    }
    else {
        & git -C $root worktree add -b $branch $worktree main
    }
    if ($LASTEXITCODE -ne 0) {
        Write-Host "No se pudo crear el worktree de la sesion '$Nombre'."
        exit 1
    }
    Write-Host "Sesion '$Nombre': worktree creado en $worktree, rama $branch desde main."
}
elseif (-not (Test-EsWorktree)) {
    Write-Host "PARADO: $worktree existe pero no es un worktree valido de este repositorio. Mira que contiene y retirala, o usa otro nombre."
    exit 1
}
else {
    Write-Host "Sesion '$Nombre': se reutiliza el worktree existente."
}

$localSettings = Join-Path $root '.claude\settings.local.json'
if (Test-Path -LiteralPath $localSettings) {
    Copy-Item -LiteralPath $localSettings -Destination (Join-Path $worktree '.claude\settings.local.json') -Force
}

exit 0
