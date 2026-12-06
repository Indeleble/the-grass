<#
Valida los documentos del repositorio sin gastar tokens de un modelo.

Uso:
  powershell -NoProfile -File "C:\GameDev\The Grass\tools\validar-docs.ps1" [-Max 40] [-Todo]

Comprueba, sobre docs\**\*.md, production\epics\*.md y production\stories\**\*.md:
  1. Cabecera YAML de docs\ (titulo, sistema, estado, fecha, relacionados) y valores de estado válidos;
     un ADR sustituido lleva sustituido_por, y esa ruta existe. Los README no llevan cabecera.
  2. Enlaces Markdown relativos: el archivo existe (los anclas #... no se comprueban).
  3. Rutas de «relacionados» que existen.
  4. Referencias ADR-NNNN: el ADR existe (los huecos hasta el último ADR son avisos: pueden ser ADR previstos).
  5. Referencias TR-<dominio>-NNN: la fila existe en docs\20-arquitectura\requisitos-tecnicos.md.
Salida compacta: recuentos y los primeros -Max problemas (todos con -Todo). Código de salida 1 si hay errores.
No modifica nada.
#>
param(
    [int]$Max = 40,
    [switch]$Todo
)

$raiz = Split-Path -Parent $PSScriptRoot
$errores = New-Object System.Collections.Generic.List[string]
$avisos = New-Object System.Collections.Generic.List[string]

function Rel([string]$ruta) { return $ruta.Substring($raiz.Length + 1).Replace('\', '/') }

$archivos = @()
$archivos += Get-ChildItem -LiteralPath (Join-Path $raiz 'docs') -Recurse -Filter '*.md' -File
foreach ($c in @('production\epics', 'production\stories')) {
    $p = Join-Path $raiz $c
    if (Test-Path -LiteralPath $p) { $archivos += Get-ChildItem -LiteralPath $p -Recurse -Filter '*.md' -File }
}

# ADR existentes y TR existentes
$adrs = @{}
$maxAdr = 0
Get-ChildItem -LiteralPath (Join-Path $raiz 'docs\40-decisiones') -Filter 'adr-*.md' -File | ForEach-Object {
    if ($_.Name -match '^adr-(\d{4})-') { $adrs[$Matches[1]] = $_.Name; if ([int]$Matches[1] -gt $maxAdr) { $maxAdr = [int]$Matches[1] } }
}
$trs = @{}
$tabla = Join-Path $raiz 'docs\20-arquitectura\requisitos-tecnicos.md'
if (Test-Path -LiteralPath $tabla) {
    foreach ($l in [System.IO.File]::ReadLines($tabla)) {
        if ($l -match '^\|\s*(TR-[a-z0-9]+-\d{3})\s*\|') { $trs[$Matches[1]] = $true }
    }
}

$estadosValidos = @('borrador', 'en-revision', 'aprobado', 'sustituido')
$camposObligatorios = @('titulo', 'sistema', 'estado', 'fecha', 'relacionados')
$adrHuecos = @{}

foreach ($f in $archivos) {
    $rel = Rel $f.FullName
    $texto = [System.IO.File]::ReadAllText($f.FullName)
    $lineas = $texto -split "`r?`n"
    $enDocs = $rel.StartsWith('docs/')
    $esReadme = $f.Name -eq 'README.md'

    # 1. Cabecera
    $cabecera = @{}
    $relacionados = @()
    $tieneCabecera = $lineas.Length -gt 0 -and $lineas[0].Trim() -eq '---'
    if ($tieneCabecera) {
        $fin = -1
        for ($i = 1; $i -lt $lineas.Length; $i++) { if ($lineas[$i].Trim() -eq '---') { $fin = $i; break } }
        if ($fin -lt 0) { $errores.Add("${rel}: cabecera YAML sin cerrar") }
        else {
            $clave = ''
            for ($i = 1; $i -lt $fin; $i++) {
                $l = $lineas[$i]
                if ($l -match '^([A-Za-z_]+):\s*(.*)$') { $clave = $Matches[1]; $cabecera[$clave] = $Matches[2].Trim() }
                elseif ($l -match '^\s+-\s+(.+)$' -and $clave -eq 'relacionados') { $relacionados += $Matches[1].Trim().Trim('"').Trim("'") }
            }
        }
    }
    # Sin cabecera por diseño: README, borradores originales del usuario y registros de revisiones.
    $sinCabeceraPorDiseno = $esReadme -or $rel.Contains('/borradores/') -or $f.Name -eq 'revisiones.md'
    if ($enDocs -and -not $sinCabeceraPorDiseno) {
        if (-not $tieneCabecera) { $errores.Add("${rel}: falta la cabecera YAML") }
        else {
            foreach ($c in $camposObligatorios) { if (-not $cabecera.ContainsKey($c)) { $errores.Add("${rel}: falta el campo '$c' de la cabecera") } }
            if ($cabecera.ContainsKey('estado') -and ($estadosValidos -notcontains $cabecera['estado'])) { $errores.Add("${rel}: estado no valido '$($cabecera['estado'])'") }
            if ($cabecera['estado'] -eq 'sustituido') {
                if (-not $cabecera.ContainsKey('sustituido_por')) { $errores.Add("${rel}: sustituido sin sustituido_por") }
                elseif (-not (Test-Path -LiteralPath (Join-Path $raiz $cabecera['sustituido_por']))) { $errores.Add("${rel}: sustituido_por apunta a algo que no existe: $($cabecera['sustituido_por'])") }
            }
        }
    }

    # 3. relacionados
    foreach ($r in $relacionados) {
        if ($r -match '[/\\]' -or $r -match '\.md$') {
            $a = Join-Path $raiz $r
            $b = Join-Path $f.DirectoryName $r
            if (-not (Test-Path -LiteralPath $a) -and -not (Test-Path -LiteralPath $b)) { $errores.Add("${rel}: 'relacionados' apunta a algo que no existe: $r") }
        }
    }

    # 2, 4, 5. Cuerpo sin bloques de código
    $enBloque = $false
    $n = 0
    foreach ($l in $lineas) {
        $n++
        if ($l.TrimStart().StartsWith('```')) { $enBloque = -not $enBloque; continue }
        if ($enBloque) { continue }
        foreach ($m in [regex]::Matches($l, '\[[^\]]*\]\(([^)\s]+)(?:\s+"[^"]*")?\)')) {
            $dest = $m.Groups[1].Value
            if ($dest -match '^(https?:|mailto:|#)') { continue }
            $ruta = ($dest -split '#')[0]
            if ($ruta -eq '') { continue }
            $ruta = [uri]::UnescapeDataString($ruta)
            $abs = Join-Path $f.DirectoryName $ruta
            if (-not (Test-Path -LiteralPath $abs)) { $errores.Add("${rel}:${n}: enlace roto -> $dest") }
        }
        foreach ($m in [regex]::Matches($l, 'ADR-(\d{4})')) {
            $num = $m.Groups[1].Value
            if (-not $adrs.ContainsKey($num)) {
                if ([int]$num -gt $maxAdr) { $errores.Add("${rel}:${n}: ADR-$num no existe (el ultimo es ADR-$('{0:D4}' -f $maxAdr))") }
                else { $adrHuecos[$num] = $true }
            }
        }
        foreach ($m in [regex]::Matches($l, 'TR-[a-z0-9]+-\d{3}')) {
            if (-not $trs.ContainsKey($m.Value)) { $avisos.Add("${rel}:${n}: $($m.Value) no esta en el registro TR") }
        }
    }
}

if ($adrHuecos.Count -gt 0) {
    $avisos.Add("ADR citados que no existen y estan por debajo del ultimo (previstos o sin escribir): " + (($adrHuecos.Keys | Sort-Object | ForEach-Object { "ADR-$_" }) -join ', '))
}

$limite = if ($Todo) { [int]::MaxValue } else { $Max }
Write-Output ("Archivos revisados: {0} | errores: {1} | avisos: {2}" -f $archivos.Count, $errores.Count, $avisos.Count)
if ($errores.Count -gt 0) {
    Write-Output "== Errores =="
    $errores | Select-Object -First $limite | ForEach-Object { Write-Output $_ }
    if (-not $Todo -and $errores.Count -gt $limite) { Write-Output ("... y {0} mas (use -Todo)" -f ($errores.Count - $limite)) }
}
if ($avisos.Count -gt 0) {
    Write-Output "== Avisos =="
    $avisos | Select-Object -First $limite | ForEach-Object { Write-Output $_ }
    if (-not $Todo -and $avisos.Count -gt $limite) { Write-Output ("... y {0} mas (use -Todo)" -f ($avisos.Count - $limite)) }
}
if ($errores.Count -gt 0) { exit 1 }
