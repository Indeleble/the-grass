<#
.SYNOPSIS
  Checks that every prototype or spike reaches a story (.claude/rules/spikes.md). No model involved.
.DESCRIPTION
  1. Every folder of prototypes/ (except base) has a row in prototypes/indice.md.
  2. A folder whose report has an adopted verdict (PROCEED, CONCLUYENTE, SUFICIENTE, PARCIAL) has a "## Destino" section.
  3. Every row of a Destino table has no empty cell; a row in state B names an existing deferred epic.
  4. Every "(épica <name>)" mentioned in "Fuera de esta épica" of an epic exists in production/epics.
  By default it lists the findings and exits 0 (the legacy has gaps listed in the audit); with -Estricto it exits 1 on any finding.
#>
param([switch]$Estricto)

$root = Split-Path -Parent $PSScriptRoot
$findings = New-Object System.Collections.Generic.List[string]
$index = Get-Content -Raw -Encoding UTF8 (Join-Path $root 'prototypes/indice.md')
$verdicts = 'PROCEED|CONCLUYENTE|SUFICIENTE|PARCIAL'

foreach ($dir in Get-ChildItem (Join-Path $root 'prototypes') -Directory | Where-Object { $_.Name -ne 'base' }) {
    $name = $dir.Name
    if ($index -notmatch [regex]::Escape($name)) { $findings.Add("indice: la carpeta '$name' no tiene fila en prototypes/indice.md") }

    $candidates = @((Join-Path $dir.FullName 'INFORME.md'), (Join-Path $dir.FullName 'README.md'), (Join-Path $root "docs/30-investigacion/$name.md"))
    $report = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $report) { $findings.Add("informe: '$name' no tiene INFORME.md, README.md ni ficha en docs/30-investigacion"); continue }
    $text = Get-Content -Raw -Encoding UTF8 $report
    if ($text -notmatch "(?i)veredicto[^\n]{0,80}($verdicts)") { continue }

    if ($text -notmatch '(?m)^## Destino') { $findings.Add("destino: '$name' tiene un veredicto adoptado y ninguna seccion '## Destino'"); continue }
    $section = ($text -split '(?m)^## Destino')[1] -split '(?m)^## ' | Select-Object -First 1
    foreach ($row in ($section -split "`n" | Where-Object { $_ -match '^\|' -and $_ -notmatch '^\|\s*-' -and $_ -notmatch '^\|\s*Id\s*\|' })) {
        $cells = ($row.Trim().Trim('|') -split '\|') | ForEach-Object { $_.Trim() }
        if ($cells | Where-Object { $_ -eq '' }) { $findings.Add("destino: '$name' tiene una fila con una celda vacia: $row"); continue }
        $state = $cells[-1]
        if ($state -match '^B' -and $row -match 'epica aplazada:\s*([\w\-./]+)') {
            if (-not (Test-Path (Join-Path $root "production/epics/$($Matches[1]).md"))) { $findings.Add("destino: '$name' fila B apunta a una epica aplazada que no existe: $($Matches[1])") }
        }
        elseif ($state -match '^B') { $findings.Add("destino: '$name' fila B sin 'epica aplazada: <archivo>': $row") }
        if ($state -match '^D' -and $row -notmatch '(?i)motivo\s*:') { $findings.Add("destino: '$name' fila D sin 'motivo: ...': $row") }
    }
}

foreach ($epic in Get-ChildItem (Join-Path $root 'production/epics') -Filter *.md) {
    $text = Get-Content -Raw -Encoding UTF8 $epic.FullName
    foreach ($m in [regex]::Matches($text, 'Fuera de esta [eé]pica:[^\n]*')) {
        foreach ($ref in [regex]::Matches($m.Value, '\([eé]pica ([a-z0-9\-]+)\)')) {
            $target = $ref.Groups[1].Value
            if (-not (Test-Path (Join-Path $root "production/epics/$target.md"))) { $findings.Add("epica: '$($epic.Name)' manda trabajo a la epica '$target' y no existe") }
        }
    }
}

$findings | ForEach-Object { Write-Output $_ }
Write-Output "comprobar-spikes: $($findings.Count) hallazgo(s)."
if ($Estricto -and $findings.Count -gt 0) { exit 1 }
exit 0
