# Traversals of dictionaries and hash sets in the simulation, whose order is not guaranteed
# (M8, determinism; calidad-de-codigo, P6). Never blocks anything.
#   powershell -NoProfile -File tools/comprobar-recorridos.ps1 [-Archivos a.cs,b.cs]
# A text scan, not a compiler: it knows the names declared as Dictionary or HashSet in the same class
# (all its partial files) and flags foreach, LINQ and spreads over them. A traversal that is sorted in the
# same statement is left out. A line, or the one above, with "order-ok: <why>" is skipped.
# Exit code: 0 clean, 1 warnings. ASCII only (Windows PowerShell 5.1).
param(
    [string[]]$Archivos = @(),
    [string]$Raiz = ''
)
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
if (-not $Raiz) { $Raiz = Split-Path -Parent $PSScriptRoot }
$carpeta = Join-Path $Raiz 'src\Simulation'
$pedidos = @($Archivos | ForEach-Object { $_ -split ',' } | Where-Object { $_ } | ForEach-Object { $_.Replace('\', '/') })

$tipos = '(?:Dictionary|HashSet|IDictionary|IReadOnlyDictionary|ISet|IReadOnlySet|FrozenDictionary|FrozenSet)'
$generico = '<(?>[^<>;{}]+|<(?<d>)|>(?<-d>))*(?(d)(?!))>'
$declaraciones = @(
    "\b$tipos$generico\??\s+(?<n>\w+)\b(?!\s*[(<.])",
    "\bvar\s+(?<n>\w+)\s*=\s*new\s+$tipos\b",
    "\bvar\s+(?<n>\w+)\s*=[^;]*?\.To(?:Frozen)?(?:Dictionary|HashSet|Set)\([^;]*?\);"
)

$grupos = Get-ChildItem $carpeta -Recurse -Filter '*.cs' |
    Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' } |
    Group-Object { Join-Path $_.DirectoryName ($_.Name.Split('.')[0]) }

$miembro = '^ {4}(private|public|internal|protected)\b'
$metodos = '(?:Select|SelectMany|Where|Aggregate|ToArray|ToList|ToImmutableArray|First|FirstOrDefault|Last|Zip)\s*(?:<[^()]*>)?\('
function Get-Patron([string[]]$Nombres) {
    $n = '(?<![\w.])(?:this\.)?(?:' + (($Nombres | ForEach-Object { [regex]::Escape($_) }) -join '|') + ')(?:\.Keys|\.Values)?'
    return "\bforeach\s*\(.*\sin\s+$n\s*\)|$n\.$metodos|\[\s*\.\.\s*$n\s*[\],]"
}

$hallazgos = 0
foreach ($grupo in $grupos) {
    # Fields are seen by the whole class; locals and parameters only by the member that declares them.
    $campos = @{}
    foreach ($a in $grupo.Group) {
        foreach ($linea in [System.IO.File]::ReadAllLines($a.FullName)) {
            if ($linea -cnotmatch $miembro) { continue }
            # Only up to the first bracket that is not generic: what follows "(" are parameters.
            $campo = [regex]::Match($linea, "^[^(=]*?\b$tipos$generico\??\s+(?<n>\w+)\s*(?:[;={]|$)")
            if ($campo.Success) { $campos[$campo.Groups['n'].Value] = $true }
        }
    }

    foreach ($a in $grupo.Group) {
        $relativa = $a.FullName.Substring($Raiz.TrimEnd('\').Length + 1).Replace('\', '/')
        if ($pedidos.Count -gt 0 -and $pedidos -notcontains $relativa) { continue }
        $lineas = [System.IO.File]::ReadAllLines($a.FullName)
        $patron = $null
        for ($i = 0; $i -lt $lineas.Count; $i++) {
            if ($i -eq 0 -or $lineas[$i] -cmatch $miembro) {
                $fin = $i + 1
                while ($fin -lt $lineas.Count -and $lineas[$fin] -cnotmatch $miembro) { $fin++ }
                $bloque = $lineas[$i..($fin - 1)] -join "`n"
                $nombres = $campos.Clone()
                foreach ($d in $declaraciones) {
                    foreach ($m in [regex]::Matches($bloque, $d)) { $nombres[$m.Groups['n'].Value] = $true }
                }
                $patron = if ($nombres.Count -gt 0) { Get-Patron @($nombres.Keys) } else { $null }
            }
            if (-not $patron) { continue }
            $linea = $lineas[$i]
            if ($linea.TrimStart().StartsWith('//') -or $linea -cnotmatch $patron) { continue }
            $anterior = if ($i -gt 0) { $lineas[$i - 1] } else { '' }
            if ("$anterior $linea" -match 'order-ok:') { continue }
            # The statement may go on in the next lines; a sort there makes the order irrelevant.
            $sentencia = $linea
            for ($j = $i + 1; $j -lt $lineas.Count -and $j -le $i + 3 -and $sentencia -notmatch '[;{]\s*$' -and $linea -notmatch 'foreach'; $j++) {
                $sentencia += ' ' + $lineas[$j]
            }
            if ($sentencia -cmatch '\.(Order|OrderBy|OrderDescending|OrderByDescending|ToImmutableSorted\w+)\(') { continue }
            $hallazgos++
            Write-Host "AVISO: ${relativa}:$($i + 1): recorre un diccionario o conjunto: $($linea.Trim())"
        }
    }
}
Write-Host "Recorridos sin orden fijo en src/Simulation: $hallazgos."
if ($hallazgos -gt 0) { exit 1 }
exit 0
