# Warnings per STORY, not per branch (Q-T3; calidad-de-codigo, P6). Never blocks anything.
#   powershell -NoProfile -File tools/comprobar-archivos-y-orden.ps1 [-Desde main] [-Hasta HEAD]
# Commits are grouped by their scope: "feat(caminos-043): ..." belongs to story 043 of caminos.
#  1) More than -Maximo production files (src/, data/, tools/) and no written permission in the story card:
#     a line naming "archivos" together with "permiso" or "autoriz...".
#  2) A feat/fix of C# outside src/Game with no test(...) commit of the same story before it
#     (Datos and Visual stories are left out).
# Exit code: 0 nothing to say, 1 warnings. ASCII only (Windows PowerShell 5.1).
param(
    [string]$Desde = 'main',
    [string]$Hasta = 'HEAD',
    [int]$Maximo = 6,
    [string]$Raiz = ''
)
$ErrorActionPreference = 'Continue'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
if (-not $Raiz) { $Raiz = Split-Path -Parent $PSScriptRoot }

$lineas = @(git -C $Raiz -c core.quotepath=off log --reverse --no-merges -M --name-status "--format=@@%s" "$Desde..$Hasta")
if ($LASTEXITCODE -ne 0) { Write-Host "AVISO: no se pudo leer $Desde..$Hasta."; exit 1 }

$commits = @()
$actual = $null
foreach ($l in $lineas) {
    if ($l.StartsWith('@@')) {
        $actual = [pscustomobject]@{ Asunto = $l.Substring(2); Archivos = New-Object System.Collections.ArrayList }
        $commits += $actual
        continue
    }
    $partes = $l -split "`t"
    # A move with no change inside is not a touched file.
    if ($partes.Count -ge 2 -and $partes[0] -ne 'R100') { [void]$actual.Archivos.Add($partes[-1]) }
}

$fichas = @(git -C $Raiz -c core.quotepath=off ls-tree -r --name-only $Hasta -- production/stories |
    Where-Object { $_ -match '/historia-[^/]+\.md$' })
$tocadas = @($commits | ForEach-Object { $_.Archivos } | Where-Object { $fichas -contains $_ } | Sort-Object -Unique)

function Find-Ficha([string]$Ambito) {
    $m = [regex]::Match($Ambito, '^([a-z-]+?)-(\d{2,}[a-z]?(?:-\d+[a-z]?)?)$')
    if (-not $m.Success) { return $null }
    $epica = $m.Groups[1].Value
    $nombre = '/historia-' + $m.Groups[2].Value + '-\D'
    $todas = @($fichas | Where-Object { $_ -match $nombre })
    # Scopes are sometimes shortened ("obras-" for obras-hidraulicas) or translated.
    $candidatas = @($todas | Where-Object { $_ -match "^production/stories/$epica/" })
    if ($candidatas.Count -ne 1) { $candidatas = @($todas | Where-Object { $_ -match "^production/stories/$epica" }) }
    if ($candidatas.Count -ne 1) { $candidatas = @($todas | Where-Object { $tocadas -contains $_ }) }
    if ($candidatas.Count -eq 1) { return $candidatas[0] }
    return $null
}

$grupos = [ordered]@{}
foreach ($c in $commits) {
    $m = [regex]::Match($c.Asunto, '^(test|feat|fix|refactor|perf|chore|build)(?:\(([^)]*)\))?!?:')
    if (-not $m.Success) { continue }
    $ambito = $m.Groups[2].Value.Trim()
    $ficha = Find-Ficha $ambito
    $clave = if ($ficha) { $ficha } elseif ($ambito) { "sin ficha ($ambito)" } else { 'sin ficha' }
    if (-not $grupos.Contains($clave)) {
        $grupos[$clave] = @{ Ficha = $ficha; Nombre = $(if ($ambito) { $ambito } else { 'sin ambito' }); Archivos = @{}; Test = $false; SinTest = '' }
    }
    $g = $grupos[$clave]
    $tipo = $m.Groups[1].Value
    foreach ($a in $c.Archivos) {
        if ($a -match '^(src|data|tools)/' -and $a -notmatch '\.Tests/|\.(uid|import)$') { $g.Archivos[$a] = $true }
    }
    if ($tipo -eq 'test') { $g.Test = $true }
    $conCodigo = @($c.Archivos | Where-Object { $_ -match '^(src|tools)/.+\.cs$' -and $_ -notmatch '^src/Game/|\.Tests/' }).Count -gt 0
    if ($tipo -in @('feat', 'fix') -and $conCodigo -and -not $g.Test -and -not $g.SinTest) { $g.SinTest = $c.Asunto }
}

$avisos = 0
foreach ($g in $grupos.Values) {
    $texto = ''
    if ($g.Ficha) { $texto = (git -C $Raiz show "${Hasta}:$($g.Ficha)") -join "`n" }
    if ($g.Archivos.Count -gt $Maximo) {
        $permiso = @($texto -split "`n" | Where-Object {
                $_ -match '(?i)archivos' -and $_ -match '(?i)permiso|autoriz|consultad' -and
                $_ -notmatch '(?i)hace falta|sin (el|permiso)|pedir|pide |parar'
            }).Count -gt 0
        if (-not $permiso) {
            Write-Host ("AVISO: {0}: {1} archivos de produccion (maximo {2}) sin permiso escrito en la ficha." -f $g.Nombre, $g.Archivos.Count, $Maximo)
            $avisos++
        }
    }
    if ($g.SinTest -and $texto -notmatch '(?m)^>[^\r\n]*?\*\*Tipo\*\*:\s*(Datos|Visual)') {
        Write-Host ("AVISO: {0}: codigo sin un test(...) de la misma historia antes: {1}" -f $g.Nombre, $g.SinTest)
        $avisos++
    }
}
Write-Host ("Archivos y orden por historia ({0}..{1}): {2} grupo(s), {3} aviso(s)." -f $Desde, $Hasta, $grupos.Count, $avisos)
if ($avisos -gt 0) { exit 1 }
exit 0
