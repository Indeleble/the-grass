<#
Dice qué leer para ejecutar una historia, sin leer enteros los documentos grandes.

Uso:
  powershell -NoProfile -File "C:\GameDev\The Grass\tools\contexto-historia.ps1" -Historia <ruta de la historia> [-Raiz <carpeta del repositorio o worktree>]

Salida (determinista, sin modelo; no modifica nada):
  - Cabecera de la historia (épica, estado, capa, tipo, ensamblado, versión del manifiesto).
  - Especificación y pruebas citadas, con su tamaño.
  - Filas del registro TR citadas, con su línea en requisitos-tecnicos.md.
  - Cada ADR citado: su archivo y los rangos de líneas de Decisión, Pautas de implementación y Notas posteriores.
  - Secciones del manifiesto de control que le tocan (Globales y las de su ensamblado), con su rango de líneas.
  - Archivos de la sección «Archivos» de la historia y si existen.
Se lee con Read indicando offset y limit. El tamaño en tokens es una estimación (caracteres / 4).
#>
param(
    [Parameter(Mandatory = $true)][string]$Historia,
    [string]$Raiz
)

if (-not $Raiz) { $Raiz = Split-Path -Parent $PSScriptRoot }
$utf8 = New-Object System.Text.UTF8Encoding($false)
[Console]::OutputEncoding = $utf8

function Resolver([string]$ruta) {
    if ([System.IO.Path]::IsPathRooted($ruta)) { return $ruta }
    return (Join-Path $Raiz $ruta)
}
function Tokens([string]$ruta) {
    $n = (Get-Item -LiteralPath $ruta).Length
    return [math]::Round($n / 4 / 100) * 100
}
# Devuelve @{ Inicio; Fin } (1-based) de las secciones cuyo encabezado casa con $regex.
function Secciones([string[]]$lineas, [string]$regex) {
    $res = @()
    for ($i = 0; $i -lt $lineas.Length; $i++) {
        if ($lineas[$i] -match '^(#{1,6})\s+(.*)$') {
            $nivel = $Matches[1].Length
            if ($lineas[$i] -notmatch $regex) { continue }
            $fin = $lineas.Length
            for ($j = $i + 1; $j -lt $lineas.Length; $j++) {
                if ($lineas[$j] -match '^(#{1,6})\s') {
                    if ($Matches[1].Length -le $nivel) { $fin = $j; break }
                }
            }
            $res += @{ Inicio = $i + 1; Fin = $fin; Titulo = $lineas[$i].Trim() }
        }
    }
    return $res
}

$ruta = Resolver $Historia
if (-not (Test-Path -LiteralPath $ruta)) { Write-Output "No existe la historia: $ruta"; exit 1 }
$lineas = [System.IO.File]::ReadAllLines($ruta)
$texto = [string]::Join("`n", $lineas)

Write-Output ("# Contexto de " + $Historia)
Write-Output ("La historia: {0} lineas, ~{1} tokens. Leela entera." -f $lineas.Length, (Tokens $ruta))
foreach ($l in $lineas) {
    if ($l -match '^# ') { Write-Output $l }
    # Sin tildes en los patrones: PowerShell 5.1 lee el script como ANSI.
    if ($l -match '^> \*\*(.pica|Estado|Capa|Tipo|Estimaci.n|Versi.n del manifiesto)\*\*') { Write-Output $l }
}

$ensamblado = ''
foreach ($l in $lineas) { if ($l -match '^\*\*Ensamblado\*\*:\s*(.+)$') { $ensamblado = $Matches[1]; break } }

# Especificación y pruebas
Write-Output "`n## Especificacion y pruebas"
foreach ($l in $lineas) {
    if ($l -match '^\*\*(Especificaci.n|Pruebas)\*\*:') {
        foreach ($m in [regex]::Matches($l, '`([^`]+\.md)`')) {
            $p = Resolver $m.Groups[1].Value
            if (Test-Path -LiteralPath $p) { Write-Output ("- {0} (~{1} tokens; busca sus secciones con Grep de encabezados)" -f $m.Groups[1].Value, (Tokens $p)) }
            else { Write-Output ("- {0}  <-- NO EXISTE" -f $m.Groups[1].Value) }
        }
    }
}

# TR
$tabla = Resolver 'docs\20-arquitectura\requisitos-tecnicos.md'
$ids = [regex]::Matches($texto, 'TR-[a-z0-9]+-\d{3}') | ForEach-Object { $_.Value } | Sort-Object -Unique
if ($ids.Count -gt 0 -and (Test-Path -LiteralPath $tabla)) {
    Write-Output "`n## Filas del registro TR (docs/20-arquitectura/requisitos-tecnicos.md; ~$(Tokens $tabla) tokens enteras: no la leas entera)"
    $trl = [System.IO.File]::ReadAllLines($tabla)
    foreach ($id in $ids) {
        $n = 0; $hallada = $false
        foreach ($l in $trl) { $n++; if ($l.StartsWith("| $id |")) { Write-Output ("- {0}: linea {1}" -f $id, $n); $hallada = $true; break } }
        if (-not $hallada) { Write-Output ("- {0}: NO esta en el registro" -f $id) }
    }
}

# ADR
$adrNums = [regex]::Matches($texto, 'ADR-(\d{4})') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique
if ($adrNums.Count -gt 0) {
    Write-Output "`n## ADR citados (lee solo estos rangos)"
    foreach ($num in $adrNums) {
        $f = Get-ChildItem -LiteralPath (Resolver 'docs\40-decisiones') -Filter "adr-$num-*.md" -File -ErrorAction SilentlyContinue | Select-Object -First 1
        if (-not $f) { Write-Output ("- ADR-{0}: NO EXISTE" -f $num); continue }
        $al = [System.IO.File]::ReadAllLines($f.FullName)
        $estado = ''
        foreach ($l in $al) { if ($l -match '^estado:\s*(.+)$') { $estado = $Matches[1]; break } }
        Write-Output ("- ADR-{0} ({1}, ~{2} tokens): docs/40-decisiones/{3}" -f $num, $estado, (Tokens $f.FullName), $f.Name)
        $rangos = @()
        $rangos += Secciones $al '^##\s+Decisi.n'
        $rangos += Secciones $al 'Pautas de implementaci.n'
        $rangos += Secciones $al '^##\s+(Notas posteriores|Nota posterior)'
        foreach ($r in $rangos) { Write-Output ("    lineas {0}-{1}: {2}" -f $r.Inicio, $r.Fin, $r.Titulo) }
    }
}

# Manifiesto
$man = Resolver 'docs\20-arquitectura\manifiesto-de-control.md'
if (Test-Path -LiteralPath $man) {
    $ml = [System.IO.File]::ReadAllLines($man)
    Write-Output "`n## Manifiesto de control (~$(Tokens $man) tokens enteros: lee solo estas secciones)"
    $patrones = @('^##\s+Globales')
    if ($ensamblado -match 'Simulation') { $patrones += '^##\s+TheGrass\.Simulation' }
    if ($ensamblado -match 'Content') { $patrones += '^##\s+TheGrass\.Content' }
    if ($ensamblado -match 'ModApi') { $patrones += '^##\s+TheGrass\.ModApi' }
    if ($ensamblado -match 'Presentation') { $patrones += '^##\s+TheGrass\.Presentation' }
    if ($ensamblado -match 'Game') { $patrones += '^##\s+TheGrass\.Game' }
    if ($ensamblado -match 'tools|SimCli') { $patrones += '^##\s+tools' }
    if ($ensamblado -match 'test') { $patrones += '^##\s+tests' }
    foreach ($p in $patrones) {
        foreach ($r in (Secciones $ml $p)) { Write-Output ("- lineas {0}-{1}: {2}" -f $r.Inicio, $r.Fin, $r.Titulo) }
    }
    if ($patrones.Count -eq 1) { Write-Output "- (Ensamblado '$ensamblado' sin seccion propia: solo Globales; mira la tabla de ensamblados.)" }
}

# Archivos
$enArchivos = $false
$salida = @()
foreach ($l in $lineas) {
    if ($l -match '^##\s+Archivos') { $enArchivos = $true; continue }
    if ($enArchivos -and $l -match '^##\s') { break }
    if ($enArchivos -and $l -match '^-\s+`?([A-Za-z0-9_./\\-]+\.[A-Za-z]+)`?') {
        $p = Resolver $Matches[1]
        if (Test-Path -LiteralPath $p -PathType Leaf) { $salida += ("- {0} ({1} lineas)" -f $Matches[1], ([System.IO.File]::ReadAllLines($p)).Length) }
        elseif (Test-Path -LiteralPath $p -PathType Container) { $salida += ("- {0} (carpeta)" -f $Matches[1]) }
        else { $salida += ("- {0} (no existe todavia)" -f $Matches[1]) }
    }
}
if ($salida.Count -gt 0) { Write-Output "`n## Archivos de la historia"; $salida | ForEach-Object { Write-Output $_ } }
