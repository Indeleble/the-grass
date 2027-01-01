# Signs that a branch has loosened a test (AI-09, 2027-01-01), against its merge base with main:
#   fewer assertions or cases in a file, deleted test files, new Skip or Explicit, tolerances and ranges
#   with other numbers, and changed baselines (baseline files, golden lists, state hashes).
# It only warns: a moved test, or a hash the story changes on purpose, also shows up. The reviewer checks
# each line and says so in the review report.
#   powershell -NoProfile -File tools/comprobar-tests-aflojados.ps1 [-Desde main] [-Hasta HEAD]
# Exit code: 0 nothing, 1 warnings, 2 git failed. ASCII only: Windows PowerShell 5.1 reads ANSI.

param(
    [string]$Desde = 'main',
    [string]$Hasta = 'HEAD',
    [string]$Raiz = ''
)

$ErrorActionPreference = 'Continue'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
if ([string]::IsNullOrEmpty($Raiz)) { $Raiz = Split-Path $PSScriptRoot -Parent }

$asercion = '\bAssert\.\w+|\bAssert[A-Z]\w*\('
$caso = '\[(Fact|Theory|InlineData|MemberData|ClassData)\b'
$saltado = '\bSkip\w*\s*=\s*"|\bExplicit\s*=\s*true|\bAssert\.Skip'
$holgura = '(?i)toleranc|epsilon|precision|Assert\.InRange'
$hash = '\b(0x)?[0-9a-fA-F]{16}\b'
$lineaBase = '(?i)baseline|golden|modapi-surface|snapshot'

$base = & git -C $Raiz merge-base $Desde $Hasta 2>$null
if ($LASTEXITCODE -ne 0) { Write-Host "tests aflojados: no se pudo comparar '$Desde' con '$Hasta'."; exit 2 }

$avisos = New-Object System.Collections.Generic.List[string]
$neto = @{ aserciones = 0; casos = 0 }

# Compares the removed and added lines of one file.
function Add-AvisosDeArchivo {
    param([string]$Archivo, [string[]]$Quitadas, [string[]]$Puestas)
    if ($Archivo -match $lineaBase -and $Archivo -notmatch '\.cs$') {
        $avisos.Add("$Archivo`: linea base cambiada (-$($Quitadas.Count) +$($Puestas.Count) lineas)")
        return
    }
    if ($Archivo -notmatch '\.cs$') { return }
    $a = [regex]::Matches($Puestas -join "`n", $asercion).Count - [regex]::Matches($Quitadas -join "`n", $asercion).Count
    $c = [regex]::Matches($Puestas -join "`n", $caso).Count - [regex]::Matches($Quitadas -join "`n", $caso).Count
    $neto.aserciones += $a
    $neto.casos += $c
    if ($a -lt 0 -or $c -lt 0) { $avisos.Add("$Archivo`: aserciones $('{0:+0;-0;0}' -f $a), casos $('{0:+0;-0;0}' -f $c)") }

    $antes = @($Quitadas | Where-Object { $_ -match $saltado } | ForEach-Object { $_.Trim() })
    foreach ($l in @($Puestas | Where-Object { $_ -match $saltado } | ForEach-Object { $_.Trim() })) {
        if ($antes -notcontains $l) { $avisos.Add("$Archivo`: test que se salta: $l") }
    }
    # The same line with other numbers.
    foreach ($regla in @(@($holgura, '-?\d[\d_.]*([eE][-+]?\d+)?', 'tolerancia o rango'), @($hash, $hash, 'hash esperado'))) {
        $viejas = @{}
        foreach ($l in @($Quitadas | Where-Object { $_ -match $regla[0] })) { $viejas[[regex]::Replace($l.Trim(), $regla[1], '#')] = $l.Trim() }
        foreach ($l in @($Puestas | Where-Object { $_ -match $regla[0] })) {
            $forma = [regex]::Replace($l.Trim(), $regla[1], '#')
            if ($viejas.ContainsKey($forma) -and $viejas[$forma] -cne $l.Trim()) {
                $avisos.Add("$Archivo`: $($regla[2]): $($viejas[$forma])  ->  $($l.Trim())")
            }
        }
    }
}

$diff = @(& git -C $Raiz -c core.quotepath=off diff --no-color --no-ext-diff -M -U0 $base $Hasta -- tests)
if ($LASTEXITCODE -ne 0) { Write-Host 'tests aflojados: git diff ha fallado.'; exit 2 }

$archivo = ''; $enTrozo = $false
$quitadas = New-Object System.Collections.Generic.List[string]
$puestas = New-Object System.Collections.Generic.List[string]
foreach ($linea in $diff + 'diff --git fin') {
    if ($linea.StartsWith('diff --git ')) {
        if ($archivo) { Add-AvisosDeArchivo $archivo $quitadas.ToArray() $puestas.ToArray() }
        $quitadas.Clear(); $puestas.Clear(); $enTrozo = $false
        $archivo = $linea -replace '^diff --git a/.* b/', ''
    }
    elseif ($linea.StartsWith('deleted file') -and -not $enTrozo) { $avisos.Add("$archivo`: archivo borrado") }
    elseif ($linea.StartsWith('@@')) { $enTrozo = $true }
    elseif ($enTrozo -and $linea.StartsWith('-')) { $quitadas.Add($linea.Substring(1)) }
    elseif ($enTrozo -and $linea.StartsWith('+')) { $puestas.Add($linea.Substring(1)) }
}

if ($avisos.Count -eq 0) { Write-Host 'tests aflojados: sin indicios.'; exit 0 }
Write-Host ("tests aflojados: {0} indicio(s) que explicar en la revision; neto de la rama: aserciones {1:+0;-0;0}, casos {2:+0;-0;0}" -f $avisos.Count, $neto.aserciones, $neto.casos)
$avisos | ForEach-Object { Write-Host "  AVISO $(if ($_.Length -gt 260) { $_.Substring(0, 260) + '...' } else { $_ })" }
exit 1
