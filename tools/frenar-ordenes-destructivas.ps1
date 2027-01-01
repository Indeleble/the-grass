# PreToolUse hook (Bash|PowerShell|Monitor) for The Grass (AI-06, 2027-01-01).
# Denies, never asks, the shell orders that lose work of this project for good:
# - git: reset --hard, a clean or a checkout/restore of the whole tree, forced or deleting push, any push
#   from a parallel session, branch -D, stash clear, worktree remove --force with uncommitted work, and
#   deleting references or the reflog;
# - deleting .git, a whole checkout, a live worktree, anything outside the worktree of a parallel session
#   inside the project, and folders of C:\GameDev or the user's home that are not temporary.
# It reads the text of the order, not what scripts do inside. When in doubt (a path it cannot work out) it
# lets the order through and notes it in <git common dir>/grass-freno-dudas.log.
# Repositories outside the project (probes in the temporary folder) are free.
# -SoloFunciones: only defines the functions, to try them without standard input.
# ASCII only: Windows PowerShell 5.1 reads a script without BOM as ANSI.

param([switch]$SoloFunciones)

$ErrorActionPreference = 'Stop'

# Cheap filter: most orders never get past it.
$script:PuedeDestruir = '(?i)\bgit\b[\s\S]*\b(reset|clean|checkout|switch|restore|push|branch|stash|worktree|update-ref|reflog|gc|filter-branch)\b|\b(rm|rmdir|rd|del|erase|ri|Remove-Item)\b|\bfind\b[\s\S]*-delete'
$script:Borrados = @('rm', 'rmdir', 'rd', 'del', 'erase', 'ri', 'remove-item')
$script:Dudas = @()

function ConvertTo-RutaAbsoluta {
    # $null when the path depends on something only the shell knows.
    param([string]$Ruta, [string]$Directorio)
    $r = $Ruta -replace '\\', '/'
    $r = $r -replace '^(\$\{?TEMP\}?|\$\{?TMPDIR\}?|\$env:TEMP|\$env:TMP)(?=/|$)', $script:Temporal
    $r = $r -replace '^/tmp(?=/|$)', $script:Temporal
    $r = $r -replace '^(~|\$\{?HOME\}?|\$env:USERPROFILE)(?=/|$)', $script:Casa
    $r = $r -replace '^/([a-zA-Z])(?=/|$)', '$1:'
    $r = $r -replace '^/(?=\*?$)', 'C:/'
    if ($r -match '[$`]') { return $null }
    if ($r -match '^[a-zA-Z]:$') { $r += '/' }
    if ($r -notmatch '^([a-zA-Z]:/|//)') {
        if ($r.StartsWith('/') -or [string]::IsNullOrEmpty($Directorio)) { return $null }
        $r = "$Directorio/$r"
    }
    # .NET rejects wildcards in a path: swap them while it resolves "..".
    $r = $r.Replace('*', [string][char]0xE000).Replace('?', [string][char]0xE001)
    try { $r = [System.IO.Path]::GetFullPath($r) } catch { return $null }
    $r = $r.Replace([string][char]0xE000, '*').Replace([string][char]0xE001, '?')
    return ($r -replace '\\', '/').TrimEnd('/')
}

function Test-Dentro {
    param([string]$Ruta, [string]$Carpeta)
    return $Ruta -eq $Carpeta -or $Ruta.StartsWith($Carpeta + '/', [StringComparison]::OrdinalIgnoreCase)
}

# Splits an order into statements, each a list of words without quotes. Text inside quotes stays in one
# word, so a commit message that mentions "git push" is not an order.
function Split-Orden {
    param([string]$Texto, [bool]$EsPowerShell)
    if ($EsPowerShell) {
        $Texto = [regex]::Replace($Texto, '(?s)@([''"])\r?\n.*?\r?\n\1@', "''")
    }
    else {
        $Texto = [regex]::Replace($Texto, '(?s)<<-?[ \t]*([''"]?)(\w+)\1([^\n]*)\n(?:.*?\n)??[ \t]*\2(?=\r?\n|$)', '$3')
    }
    $escape = if ($EsPowerShell) { '`' } else { '\' }
    $sentencias = New-Object System.Collections.Generic.List[object]
    $palabras = New-Object System.Collections.Generic.List[string]
    $palabra = New-Object System.Text.StringBuilder
    $hay = $false
    $comilla = ''
    for ($i = 0; $i -lt $Texto.Length; $i++) {
        $c = [string]$Texto[$i]
        if ($comilla) {
            if ($c -eq $comilla) { $comilla = ''; continue }
            if ($c -eq $escape -and $comilla -eq '"' -and $i + 1 -lt $Texto.Length -and ($EsPowerShell -or '"\$`'.Contains([string]$Texto[$i + 1]))) {
                $i++; $c = [string]$Texto[$i]
            }
            [void]$palabra.Append($c)
            continue
        }
        if ($c -eq '"' -or $c -eq "'") { $comilla = $c; $hay = $true; continue }
        if ($c -eq $escape -and $i + 1 -lt $Texto.Length) {
            $i++
            if ($Texto[$i] -eq "`r" -and $i + 1 -lt $Texto.Length) { $i++ }
            if ($Texto[$i] -ne "`n") { [void]$palabra.Append($Texto[$i]); $hay = $true }
            continue
        }
        if ($c -eq '#' -and -not $hay) {
            while ($i + 1 -lt $Texto.Length -and $Texto[$i + 1] -ne "`n") { $i++ }
            continue
        }
        $separa = ";|&(){}`n".Contains($c)
        # ${VAR} belongs to the word; 2>&1 is a redirection, not a separator.
        if ($separa -and $c -eq '{' -and $palabra.ToString().EndsWith('$')) {
            while ($i -lt $Texto.Length -and $Texto[$i] -ne '}') { [void]$palabra.Append($Texto[$i]); $i++ }
            [void]$palabra.Append('}')
            continue
        }
        if ($c -eq '&' -and $palabra.ToString().EndsWith('>')) { [void]$palabra.Append($c); continue }
        if ($separa -or $c -match '\s' -or ($EsPowerShell -and $c -eq ',')) {
            if ($hay) { $palabras.Add($palabra.ToString()) }
            [void]$palabra.Clear(); $hay = $false
            if ($separa -and $palabras.Count -gt 0) {
                $sentencias.Add($palabras.ToArray()); $palabras.Clear()
            }
            continue
        }
        [void]$palabra.Append($c); $hay = $true
    }
    if ($hay) { $palabras.Add($palabra.ToString()) }
    if ($palabras.Count -gt 0) { $sentencias.Add($palabras.ToArray()) }
    return , $sentencias
}

function Get-MotivoDeGit {
    param([string[]]$Palabras, [string]$Directorio)
    $i = 0
    while ($i -lt $Palabras.Count -and $Palabras[$i].StartsWith('-')) {
        if ($Palabras[$i] -ceq '-C' -and $i + 1 -lt $Palabras.Count) {
            $i++
            $Directorio = ConvertTo-RutaAbsoluta $Palabras[$i] $Directorio
        }
        elseif ($Palabras[$i] -ceq '-c') { $i++ }
        $i++
    }
    if ($i -ge $Palabras.Count) { return }
    $orden = $Palabras[$i]
    $argumentos = @($Palabras | Select-Object -Skip ($i + 1))
    $opciones = @($argumentos | Where-Object { $_ -match '^-.' -and $_ -ne '--' })
    $resto = @($argumentos | Where-Object { $_ -notmatch '^-.' -and $_ -notmatch '^\d?[<>]' })
    $cortas = @($opciones | Where-Object { $_ -notmatch '^--' }) -join ''
    $forzado = $opciones -contains '--force' -or $cortas -cmatch 'f'
    $todo = @($resto | Where-Object { $_ -match '^(\.|\./|:/|\*|:\(top\)\.?)$' }).Count -gt 0

    $motivo = switch -CaseSensitive ($orden) {
        'reset' { if ($opciones -contains '--hard') { "'git reset --hard' borra lo que no esta en un commit. Para deshacer archivos concretos: git checkout -- <ruta>." } }
        'clean' {
            if ($forzado -and $cortas -cnotmatch 'n' -and $opciones -notcontains '--dry-run' -and ($resto.Count -eq 0 -or $todo)) {
                "'git clean' de todo el arbol borra archivos que git no guarda. Limpia rutas concretas: git clean -fd -- <ruta>."
            }
        }
        { $_ -cin 'checkout', 'switch' } {
            if ($forzado -or $opciones -contains '--discard-changes' -or ($orden -ceq 'checkout' -and $todo)) {
                "'git $orden' de todo el arbol (o forzado) borra lo que no esta en un commit. Nombra las rutas: git checkout -- <ruta>."
            }
        }
        'restore' {
            $soloIndice = ($opciones -contains '--staged' -or $cortas -cmatch 'S') -and $opciones -notcontains '--worktree' -and $cortas -cnotmatch 'W'
            if ($todo -and -not $soloIndice) { "'git restore' de todo el arbol borra lo que no esta en un commit. Nombra las rutas." }
        }
        'push' {
            if ($script:Sesion) { 'una sesion en paralelo no hace push (.claude/rules/sesiones.md).' }
            elseif ($forzado -or $cortas -cmatch 'd' -or @($opciones | Where-Object { $_ -match '^--(force|delete|mirror|prune)' }).Count -gt 0 -or
                @($resto | Where-Object { $_ -match '^[+:]' }).Count -gt 0) {
                'un push forzado o que borra ramas reescribe la copia de GitHub.'
            }
        }
        'branch' {
            if ($cortas -cmatch 'D' -or ($forzado -and ($cortas -cmatch 'd' -or $opciones -contains '--delete'))) {
                "'git branch -D' pierde los commits sin integrar. Con -d git comprueba que esten en main."
            }
        }
        'stash' { if ($resto -contains 'clear') { "'git stash clear' borra lo apartado por todas las sesiones." } }
        'update-ref' { if ($cortas -cmatch 'd') { 'borrar una referencia a mano pierde sus commits.' } }
        'reflog' { if ($resto -contains 'expire' -or $resto -contains 'delete') { 'el reflog es lo que permite recuperar commits perdidos.' } }
        'gc' { if (@($opciones | Where-Object { $_ -match '^--prune=(now|all)' }).Count -gt 0) { "'git gc --prune=now' borra lo que aun se podria recuperar." } }
        'filter-branch' { 'reescribe la historia de las ramas.' }
        'worktree' {
            if ($resto -contains 'remove' -and $forzado) {
                $destino = ConvertTo-RutaAbsoluta $resto[-1] $Directorio
                if ($destino -and (Test-Dentro $destino "$script:Principal/.claude/worktrees") -and (Test-Path -LiteralPath "$destino/.git")) {
                    $pendiente = @(& git -C $destino status --porcelain 2>$null)
                    if ($pendiente.Count -gt 0) { "ese worktree tiene $($pendiente.Count) cambios sin commit. Mira que son y limpia esas rutas antes de retirarlo sin --force." }
                }
            }
        }
    }
    if (-not $motivo) { return }
    if ([string]::IsNullOrEmpty($Directorio)) { $script:Dudas += "git $($Palabras -join ' ')"; return }
    if (Test-Dentro $Directorio $script:Principal) { return $motivo }
}

function Get-MotivoDeBorrado {
    param([string[]]$Palabras, [string]$Directorio, [bool]$Recursivo)
    foreach ($palabra in $Palabras) {
        $ruta = ConvertTo-RutaAbsoluta $palabra $Directorio
        if ($null -eq $ruta) { $script:Dudas += "borrar $palabra"; continue }
        # "folder/*" empties the folder.
        $base = $ruta -replace '/(\*|\.\*|\*\.\*)$', ''
        $entera = $base -eq $ruta -or $Recursivo
        if (Test-Dentro $base $script:Temporal) { continue }
        if (Test-Dentro $script:Principal $base) {
            if ($entera) { return "'$palabra' es la carpeta del proyecto o una que la contiene." }
            continue
        }
        if (Test-Dentro $base $script:Principal) {
            if ($base -match '/\.git(/|$)' -and $ruta -notmatch '\.lock$') { return "'$palabra' es de git: guarda los commits de todas las sesiones." }
            if ($script:Sesion) {
                if ($base -eq $script:Raiz) {
                    if ($entera) { return "'$palabra' es el worktree entero." }
                }
                # Sessions leave scratch files next to their worktree: only what belongs to a live one counts.
                elseif ($base -match '^(.+/\.claude/worktrees/[^/]+)' -and -not (Test-Path -LiteralPath "$($Matches[1])/.git")) { continue }
                elseif (-not (Test-Dentro $base $script:Raiz)) { return "'$palabra' esta fuera del worktree de la sesion '$script:Sesion'." }
            }
            elseif ($base -match '/\.claude/worktrees(/[^/]+)?$') {
                $viva = if ($Matches[1]) { Test-Path -LiteralPath "$base/.git" } else { $true }
                if ($viva) { return "'$palabra' es de sesiones en paralelo. Retiralo con 'git worktree remove', que comprueba que no quede nada sin commit." }
            }
            continue
        }
        if (-not $Recursivo) { continue }
        if ($ruta -match '(?i)/[^/]*(tmp|temp)[^/]*(/|$)') { continue }
        if (Test-Dentro $script:Casa $base) { return "'$palabra' es la carpeta del usuario o una que la contiene." }
        if ((Test-Dentro $base $script:Casa) -or (Test-Dentro $base ($script:Principal -replace '/[^/]+$', ''))) {
            return "'$palabra' esta fuera del proyecto y no es una carpeta temporal."
        }
    }
}

function Get-MotivoDeFreno {
    param([string]$Texto, [bool]$EsPowerShell, [string]$Directorio, [int]$Nivel = 0)
    if ($Texto -notmatch $script:PuedeDestruir -or $Nivel -gt 2) { return }
    $variables = @{}
    foreach ($sentencia in (Split-Orden $Texto $EsPowerShell)) {
        $p = @($sentencia)
        # Plain assignments of a literal: W=/tmp/x, $w='C:\x'.
        if ($EsPowerShell -and $p.Count -eq 1 -and $p[0] -match '^\$(\w+)=(.+)$') { $variables[$Matches[1]] = $Matches[2]; continue }
        if ($EsPowerShell -and $p.Count -eq 3 -and $p[0] -match '^\$\w+$' -and $p[1] -eq '=') { $variables[$p[0].Substring(1)] = $p[2]; continue }
        $inicio = 0
        while ($inicio -lt $p.Count) {
            if (-not $EsPowerShell -and $p[$inicio] -match '^(\w+)=(.*)$') { $variables[$Matches[1]] = $Matches[2] }
            elseif ($p[$inicio] -notin 'do', 'then', 'else', 'time', 'command', 'sudo', 'exec', '!', 'if', 'while', 'xargs') { break }
            $inicio++
        }
        $p = @($p | Select-Object -Skip $inicio | ForEach-Object {
                $palabra = $_
                foreach ($nombre in $variables.Keys) {
                    $valor = [string]$variables[$nombre]
                    $palabra = [regex]::Replace($palabra, "\`$(\{$nombre\}|$nombre\b)", { param($m) $valor })
                }
                $palabra
            })
        if ($p.Count -eq 0) { continue }
        $orden = ($p[0] -replace '^.*[\\/]', '') -replace '\.exe$', ''
        $resto = @($p | Select-Object -Skip 1)
        $motivo = $null

        if ($orden -in 'cd', 'chdir', 'pushd', 'Set-Location', 'Push-Location', 'sl') {
            $destino = @($resto | Where-Object { $_ -notmatch '^-' -and $_ -notmatch '^\d?[<>]' })
            if ($destino.Count -gt 0) { $Directorio = ConvertTo-RutaAbsoluta $destino[0] $Directorio }
        }
        elseif ($orden -eq 'git') { $motivo = Get-MotivoDeGit $resto $Directorio }
        elseif ($orden -in 'bash', 'sh', 'powershell', 'pwsh') {
            for ($i = 0; $i + 1 -lt $resto.Count; $i++) {
                if ($resto[$i] -match '^-(l?c|Command)$') {
                    $dentro = if ($orden -in 'bash', 'sh') { $resto[$i + 1] } else { ($resto | Select-Object -Skip ($i + 1)) -join ' ' }
                    $motivo = Get-MotivoDeFreno $dentro ($orden -in 'powershell', 'pwsh') $Directorio ($Nivel + 1)
                    break
                }
            }
        }
        elseif ($orden -in $script:Borrados) {
            $rutas = @(); $recursivo = $false
            for ($i = 0; $i -lt $resto.Count; $i++) {
                $w = $resto[$i]
                if ($w -match '^\d?[<>]') { if ($w -match '[<>]$') { $i++ }; continue }
                if ($w -match '^-(ErrorAction|ea|Filter|Include|Exclude)$') { $i++; continue }
                if ($w -match '^-r' -or $w -eq '--recursive' -or $w -cmatch '^-[fivdI]*[rR][fivdIrR]*$') { $recursivo = $true }
                if ($w -match '^-' -or ($orden -in 'rd', 'rmdir', 'del' -and $w -match '^/[a-zA-Z]$')) { continue }
                $rutas += $w
            }
            # A plain rmdir only removes empty folders, so it does not count as recursive.
            $motivo = Get-MotivoDeBorrado $rutas $Directorio $recursivo
        }
        elseif ($orden -eq 'find' -and $resto -contains '-delete') {
            $rutas = @()
            foreach ($w in $resto) { if ($w -match '^[-!]') { break }; $rutas += $w }
            # find with filters over the own tree is a normal clean-up.
            $rutas = @($rutas | Where-Object { (ConvertTo-RutaAbsoluta $_ $Directorio) -ne $script:Raiz })
            $motivo = Get-MotivoDeBorrado $rutas $Directorio $true
        }
        if ($motivo) { return $motivo }
    }
}

function Set-Contexto {
    param([string]$Proyecto)
    $script:Raiz = [System.IO.Path]::GetFullPath($Proyecto).Replace('\', '/').TrimEnd('/')
    $script:Principal = $script:Raiz
    $script:Sesion = ''
    if ($script:Raiz -match '^(.+)/\.claude/worktrees/([^/]+)$') { $script:Principal = $Matches[1]; $script:Sesion = $Matches[2] }
    $script:Casa = $env:USERPROFILE.Replace('\', '/').TrimEnd('/')
    $script:Temporal = "$script:Casa/AppData/Local/Temp"
}

if ($SoloFunciones) { return }

try {
    $entrada = New-Object System.IO.StreamReader([Console]::OpenStandardInput(), [System.Text.Encoding]::UTF8)
    $datos = $entrada.ReadToEnd() | ConvertFrom-Json
    $texto = [string]$datos.tool_input.command
    if ($texto -notmatch $script:PuedeDestruir) { exit 0 }

    $proyecto = $env:CLAUDE_PROJECT_DIR
    if ([string]::IsNullOrEmpty($proyecto)) { $proyecto = $datos.cwd }
    Set-Contexto $proyecto
    $motivo = Get-MotivoDeFreno $texto ($datos.tool_name -eq 'PowerShell') ([string]$datos.cwd).Replace('\', '/')
    if ($motivo) {
        @{ hookSpecificOutput = @{
                hookEventName            = 'PreToolUse'
                permissionDecision       = 'deny'
                permissionDecisionReason = "Orden destructiva frenada: $motivo No la rodees: si de verdad hace falta, dilo en el informe y la ejecuta el usuario."
            } } | ConvertTo-Json -Depth 5 -Compress
        exit 0
    }
    if ($script:Dudas.Count -gt 0 -and (Test-Path -LiteralPath "$script:Principal/.git" -PathType Container)) {
        $linea = '{0} {1}: {2}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm'), $(if ($script:Sesion) { $script:Sesion } else { 'main' }), ($script:Dudas -join ' | ')
        [System.IO.File]::AppendAllText("$script:Principal/.git/grass-freno-dudas.log", "$linea`n")
    }
    exit 0
}
catch {
    # Fail open: a broken hook must not stop every order of every session.
    [Console]::Error.WriteLine("frenar-ordenes-destructivas.ps1 error: $_")
    exit 0
}
