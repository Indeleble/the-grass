# Lo que un revisor no deberia tener que buscar (sin modelo). Se pasa en la rama, antes de pedir la revision:
#   using sin uso, premisas, deuda, fichas, tests aflojados, archivos y test antes por historia,
#   manifiesto atrasado, recorridos de diccionarios, documentos y evidencias anteriores al ultimo cambio de codigo.
# Solo avisa (codigo 0); codigo 1 si no ha podido comprobar algo.
# -SinCompilar salta los using. -Proyecto compila solo ese proyecto o solucion.
param(
    [string]$Raiz = '',
    [string]$Proyecto = '',
    [switch]$SinCompilar
)
$ErrorActionPreference = 'Continue'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
if (-not $Raiz) { $Raiz = Split-Path -Parent $PSScriptRoot }
if (-not $Proyecto) { $Proyecto = Join-Path $Raiz 'TheGrass.sln' }
$rama = (git -C $Raiz branch --show-current)
$cambiados = @(git -C $Raiz diff --name-only main...HEAD)
$avisos = 0
$fallos = 0

# 1. using sin uso: el build normal no los ve; hacen falta el archivo de documentacion y la regla como aviso.
if (-not $SinCompilar) {
    # La regla solo existe mientras dura esta compilacion (un globalconfig inyectado no la activa).
    $editorconfig = Join-Path $Raiz '.editorconfig'
    $original = [System.IO.File]::ReadAllBytes($editorconfig)
    try {
        [System.IO.File]::AppendAllText($editorconfig, "`n[*.cs]`ndotnet_diagnostic.IDE0005.severity = warning`n")
        $salida = dotnet build $Proyecto --no-incremental -m:1 -p:UseSharedCompilation=false -p:GenerateDocumentationFile=true -p:TreatWarningsAsErrors=false 2>&1
        $codigo = $LASTEXITCODE
    }
    finally {
        [System.IO.File]::WriteAllBytes($editorconfig, $original)
    }
    if ($codigo -ne 0) {
        Write-Host 'FALLO: no se pudo compilar para buscar using sin uso.'
        $salida | Select-String -Pattern ': error ' | Select-Object -First 5 | ForEach-Object { Write-Host "  $_" }
        $fallos++
    }
    else {
        $sobran = @($salida | Select-String -Pattern '^\s*(.+?\.cs)\((\d+),\d+\): warning IDE0005' | ForEach-Object {
                '{0}:{1}' -f $_.Matches[0].Groups[1].Value.Replace('\', '/').Replace($Raiz.Replace('\', '/') + '/', ''), $_.Matches[0].Groups[2].Value
            } | Sort-Object -Unique)
        $mios = @($sobran | Where-Object { $cambiados -contains ($_ -replace ':\d+$', '') })
        Write-Host ("using sin uso en archivos de la rama: {0} (en total: {1})" -f $mios.Count, $sobran.Count)
        $mios | ForEach-Object { Write-Host "  AVISO $_" }
        $avisos += $mios.Count
    }
}

# 2. Lo que ya tiene script.
& (Join-Path $PSScriptRoot 'comprobar-premisas.ps1') -Raiz $Raiz
if ($LASTEXITCODE -ne 0) { $avisos++ }
if ($rama -like 'sesion/*') {
    & (Join-Path $PSScriptRoot 'comprobar-deuda.ps1') -Rama $rama -Raiz $Raiz
    & (Join-Path $PSScriptRoot 'comprobar-historia.ps1') -Rama $rama -Raiz $Raiz
    if ($LASTEXITCODE -ne 0) { $avisos++ }
}
# Tests aflojados: el informe del revisor tiene que explicar cada linea (AI-09).
& (Join-Path $PSScriptRoot 'comprobar-tests-aflojados.ps1') -Raiz $Raiz
if ($LASTEXITCODE -eq 2) { $fallos++ } elseif ($LASTEXITCODE -ne 0) { $avisos++ }
# Quality warnings that never block (calidad-de-codigo, P6): size and order per story, manifest, traversals.
& (Join-Path $PSScriptRoot 'comprobar-archivos-y-orden.ps1') -Raiz $Raiz
if ($LASTEXITCODE -ne 0) { $avisos++ }
& (Join-Path $PSScriptRoot 'comprobar-manifiesto.ps1') -Raiz $Raiz
if ($LASTEXITCODE -ne 0) { $avisos++ }
# Only what the branch touches: the traversals that were already there are not its business.
$simulacion = @($cambiados | Where-Object { $_ -match '^src/Simulation/.+\.cs$' })
if ($simulacion.Count -gt 0) {
    & (Join-Path $PSScriptRoot 'comprobar-recorridos.ps1') -Archivos $simulacion -Raiz $Raiz
    if ($LASTEXITCODE -ne 0) { $avisos++ }
}
# validar-docs solo fija el codigo de salida si hay errores: sin esto se hereda el del comprobador anterior.
$global:LASTEXITCODE = 0
& (Join-Path $PSScriptRoot 'validar-docs.ps1')
if ($LASTEXITCODE -ne 0) { $avisos++ }

# 3. Evidencias: la ficha debe haberse escrito despues del ultimo cambio de codigo.
$codigoRama = git -C $Raiz log -1 --format=%ct main..HEAD -- src tests data
$fichaRama = git -C $Raiz log -1 --format=%ct main..HEAD -- production/stories
if ($codigoRama -and (-not $fichaRama -or [long]$fichaRama -lt [long]$codigoRama)) {
    Write-Host 'AVISO: el codigo cambio despues de la ultima ficha: revisa sus evidencias, cifras y comentarios.'
    $avisos++
}

Write-Host "comprobar-antes-de-revisar: $avisos aviso(s), $fallos comprobacion(es) sin hacer."
if ($fallos -gt 0) { exit 1 }
exit 0
