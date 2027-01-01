# Is the control manifest behind? (M9; calidad-de-codigo, P6). Never blocks anything.
#   powershell -NoProfile -File tools/comprobar-manifiesto.ps1
# Warns when an approved ADR carries a date (header or later note) after the last manifest version,
# when a project of src/ or tools/ is not named in it, or when it says that an existing one does not exist.
# Exit code: 0 up to date, 1 warnings. ASCII only (Windows PowerShell 5.1).
param([string]$Raiz = '')
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
if (-not $Raiz) { $Raiz = Split-Path -Parent $PSScriptRoot }
$ruta = Join-Path $Raiz 'docs\20-arquitectura\manifiesto-de-control.md'
if (-not (Test-Path -LiteralPath $ruta)) { Write-Host 'AVISO: no existe el manifiesto de control.'; exit 1 }
$manifiesto = [System.IO.File]::ReadAllText($ruta, [System.Text.Encoding]::UTF8)
$version = [regex]::Match($manifiesto, 'del manifiesto:\*\*\s*(\d{4}-\d\d-\d\d)').Groups[1].Value
if (-not $version) { $version = [regex]::Match($manifiesto, '(?m)^fecha:\s*(\d{4}-\d\d-\d\d)').Groups[1].Value }
$avisos = 0

$posteriores = @()
foreach ($adr in Get-ChildItem (Join-Path $Raiz 'docs\40-decisiones') -Filter 'adr-*.md') {
    $texto = [System.IO.File]::ReadAllText($adr.FullName, [System.Text.Encoding]::UTF8)
    if ($texto -notmatch '(?m)^estado:\s*aprobado') { continue }
    # Only dates that open the header field, a note bullet or a heading: dates quoted inside the prose do not count.
    $fechas = @([regex]::Matches($texto, '(?m)^(?:fecha:\s*|[-*>]*\s*\*\*|#{2,4}[^\r\n]*?)(\d{4}-\d\d-\d\d)') |
        ForEach-Object { $_.Groups[1].Value } | Sort-Object)
    if ($fechas.Count -gt 0 -and [string]::CompareOrdinal($fechas[-1], $version) -gt 0) {
        $posteriores += [pscustomobject]@{ Adr = $adr.Name.Substring(0, 8); Fecha = $fechas[-1] }
    }
}
if ($posteriores.Count -gt 0) {
    $ultima = @($posteriores | Sort-Object Fecha)[-1]
    Write-Host ("AVISO: manifiesto del {0} atrasado: {1} ADR aprobado(s) con cambios posteriores (el ultimo, {2} del {3}): {4}" -f
        $version, $posteriores.Count, $ultima.Adr, $ultima.Fecha, (($posteriores | ForEach-Object { $_.Adr }) -join ', '))
    $avisos++
}

$proyectos = @('src', 'tools' | ForEach-Object {
        $raizProyectos = $_
        Get-ChildItem (Join-Path $Raiz $raizProyectos) -Directory -ErrorAction SilentlyContinue |
            Where-Object { Get-ChildItem $_.FullName -Filter '*.csproj' -ErrorAction SilentlyContinue } |
            ForEach-Object { [pscustomobject]@{ Nombre = $_.Name; Ruta = "$raizProyectos/$($_.Name)" } }
    })
foreach ($p in $proyectos) {
    if ($manifiesto -notmatch "\b$($p.Nombre)\b") {
        Write-Host "AVISO: el manifiesto no nombra el proyecto $($p.Ruta)."
        $avisos++
    }
    # "x y z no existen todavia": the claim and the path share the sentence.
    elseif ($manifiesto -match "``$($p.Ruta)``[^.\r\n]*?no existen? todav") {
        Write-Host "AVISO: el manifiesto dice que $($p.Ruta) no existe todavia, y existe."
        $avisos++
    }
}
if ($avisos -eq 0) { Write-Host "Manifiesto ($version): al dia."; exit 0 }
exit 1
