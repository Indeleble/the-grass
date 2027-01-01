# Compares the story table of every epic with the state in the header of each story file.
#   powershell -NoProfile -File tools/comprobar-epicas.ps1 [-Epica <name>]
# Reports: rows whose state differs from the file, rows without a file, story files of the epic folder
# that no row of the epic (or of muros-editables) mentions. Exit code 0 clean, 3 with findings.
# Rule 8 of "Practicas de epica" in .claude/rules/sesiones.md. ASCII only (Windows PowerShell 5.1).

param(
    [string]$Epica = '',
    [string]$Raiz = ''
)

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
if ([string]::IsNullOrEmpty($Raiz)) { $Raiz = Split-Path $PSScriptRoot -Parent }

function Get-Estado {
    param([string]$Texto)
    $t = ($Texto -replace '[*:]', '').Trim()
    if ($t -match '^(Hecha|Implementada|Lista|Bloqueada|Partida|Descartada)') { return $Matches[1] }
    if ($t -match '^En ') { return 'En curso' }
    return 'Otro'
}

$hallazgos = 0
$filtro = if ($Epica) { "$Epica.md" } else { '*.md' }
foreach ($e in Get-ChildItem (Join-Path $Raiz 'production\epics') -Filter $filtro) {
    if ($e.Name -eq 'indice.md') { continue }
    $nombre = $e.BaseName
    $carpeta = Join-Path $Raiz "production\stories\$nombre"
    if ($nombre -eq 'muros-editables') { $carpeta = Join-Path $Raiz 'production\stories\terraformacion' }
    if (-not (Test-Path $carpeta)) { continue }
    $vistos = @{}
    foreach ($linea in Get-Content $e.FullName -Encoding UTF8) {
        if ($linea -notmatch '^\|\s*(\[)?(\d+(?:[a-z]\d*)*(?:-\d+(?:[a-z]\d*)*)*)(\]\([^)]*\))?[^|]*\|') { continue }
        $id = $Matches[2]
        $celdas = $linea.Split('|')
        if ($celdas.Count -lt 6) { continue }
        $estadoFila = 'Otro'
        for ($i = 3; $i -lt $celdas.Count; $i++) {
            $candidato = Get-Estado $celdas[$i]
            if ($candidato -ne 'Otro') { $estadoFila = $candidato; break }
        }
        # "historia-023c-*" also matches 023c-2: a digit right after the id belongs to another story.
        $ficha = Get-ChildItem $carpeta -Filter "historia-$id-*.md" -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -match ('^historia-' + [regex]::Escape($id) + '-(?!\d)') } | Select-Object -First 1
        if (-not $ficha) { Write-Host "$nombre $id : la fila no tiene ficha"; $hallazgos++; continue }
        $vistos[$ficha.Name] = $true
        $cab = Select-String -Path $ficha.FullName -Pattern '^>.*?\*\*Estado\*\*:\s*(.*)' -List | Select-Object -First 1
        if (-not $cab) { continue }
        $estadoFicha = Get-Estado $cab.Matches[0].Groups[1].Value
        if ($estadoFila -in @('Partida','Descartada') -or $estadoFicha -in @('Partida','Descartada')) { continue }
        if ($estadoFila -ne $estadoFicha) {
            Write-Host "$nombre $id : la fila dice $estadoFila y la ficha $estadoFicha"; $hallazgos++
        }
    }
    if ($nombre -ne 'muros-editables') {
        foreach ($f in Get-ChildItem $carpeta -Filter 'historia-*.md') {
            $cabecera = Select-String -Path $f.FullName -Pattern '^>.*?\*\*Estado\*\*:\s*(.*)' -List | Select-Object -First 1
            if ($cabecera -and (Get-Estado $cabecera.Matches[0].Groups[1].Value) -eq 'Partida') { continue }
            if (-not $vistos.ContainsKey($f.Name)) {
                # Stories moved to a deferred epic stay in the folder of their original one.
                $idFicha = [regex]::Match($f.Name, '^historia-(\d+(?:[a-z]\d*)*(?:-\d+(?:[a-z]\d*)*)*)-').Groups[1].Value
                $aplazada = $false
                foreach ($destino in @('muros-editables', 'pasarelas')) {
                    $ruta = Join-Path $Raiz "production\epics\$destino.md"
                    if ((Test-Path $ruta) -and (Select-String -Path $ruta -Pattern ('^\|\s*(\[)?' + [regex]::Escape($idFicha) + '[\]\s|]') -List)) { $aplazada = $true }
                }
                if (-not $aplazada) { Write-Host "$nombre : $($f.Name) no esta en la tabla"; $hallazgos++ }
            }
        }
    }
}
if ($hallazgos -eq 0) { Write-Host 'Epicas: sin desfases.'; exit 0 }
Write-Host "Epicas: $hallazgos desfases."
exit 3
