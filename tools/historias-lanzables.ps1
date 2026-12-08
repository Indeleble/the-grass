# Lists the stories whose state is "Lista" and whose dependencies are all "Hecha".
# Understands the three ways a "Depende de" line names a dependency:
#   1. a path: production/stories/<epic>/historia-NNN-<slug>.md
#   2. a file name: historia-NNN-<slug>.md (same epic as the story)
#   3. a bare number: 004 (same epic), or "<epic> 004" (another epic)
# Prints, for each story that is not launchable, the dependencies that are still pending.
# Usage: powershell -NoProfile -File tools\historias-lanzables.ps1 [-Pendientes]
param(
    [switch]$Pendientes
)

$raiz = Split-Path -Parent $PSScriptRoot
$historias = Join-Path $raiz 'production\stories'
$ficheros = Get-ChildItem $historias -Recurse -Filter 'historia-*.md'

$estado = @{}
$porNumero = @{}
foreach ($f in $ficheros) {
    $rel = $f.FullName.Substring($raiz.Length + 1).Replace('\', '/')
    $linea = (Select-String -Path $f.FullName -Pattern '^> \*\*Estado\*\*:' -List).Line
    $valor = if ($linea) { (($linea -replace '^> \*\*Estado\*\*:\s*', '') -replace '\s*[—-].*$', '').Trim() } else { '?' }
    $estado[$rel] = $valor
    $epica = Split-Path (Split-Path $rel -Parent) -Leaf
    if ($f.Name -match '^historia-(\d+)-') {
        $porNumero["$epica/$([int]$Matches[1])"] = $rel
    }
}

function Resolve-Dependencies([string]$rel, [string]$texto) {
    $epica = Split-Path (Split-Path $rel -Parent) -Leaf
    $dir = Split-Path $rel -Parent
    $resueltas = New-Object System.Collections.Generic.List[string]
    foreach ($trozo in ($texto -split ';')) {
        $t = $trozo.Trim()
        $encontradas = $false
        foreach ($m in [regex]::Matches($t, 'production/stories/[^\s;,`)]+\.md')) {
            $resueltas.Add($m.Value); $encontradas = $true
        }
        foreach ($m in [regex]::Matches($t, '(?<![/\w])(historia-\d+-[^\s;,`)]+\.md)')) {
            $resueltas.Add("$dir/$($m.Groups[1].Value)"); $encontradas = $true
        }
        if (-not $encontradas) {
            # "<epic> 004, 006" or bare "004, 006" (same epic)
            $otra = $epica
            if ($t -match '^([a-z][a-z-]+)\s+(\d.*)$') { $otra = $Matches[1]; $t = $Matches[2] }
            foreach ($m in [regex]::Matches($t, '\b(\d{3})\b')) {
                $clave = "$otra/$([int]$m.Groups[1].Value)"
                if ($porNumero.ContainsKey($clave)) { $resueltas.Add($porNumero[$clave]) }
            }
        }
    }
    return $resueltas | Select-Object -Unique
}

foreach ($rel in ($estado.Keys | Sort-Object)) {
    if ($estado[$rel] -ne 'Lista') { continue }
    $linea = (Select-String -Path (Join-Path $raiz $rel) -Pattern '^- Depende de:' -List).Line
    $deps = @()
    if ($linea) { $deps = @(Resolve-Dependencies $rel ($linea -replace '^- Depende de:\s*', '')) }
    $sinHacer = @($deps | Where-Object { $estado.ContainsKey($_) -and $estado[$_] -ne 'Hecha' })
    $nombre = $rel.Replace('production/stories/', '')
    if ($sinHacer.Count -eq 0) { Write-Output "LANZABLE  $nombre" }
    elseif ($Pendientes) {
        $lista = ($sinHacer | ForEach-Object { $_.Replace('production/stories/', '') -replace '/historia-(\d+)-.*', '/$1' }) -join ', '
        Write-Output "BLOQUEADA $nombre  <- $lista"
    }
}
