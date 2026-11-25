# Claims registry of the parallel sessions of The Grass (see .claude/rules/sesiones.md).
# Run it from the session's own worktree; the session name comes from the worktree path.
#   reclamar: tools/reclamos.ps1 -Accion reclamar -Tarea "<texto>" -Rutas 'docs/10-sistemas/partida/tiempo/*'
#             [-Sesion <nombre>]   (en nombre de otra sesion: solo la principal)
#   liberar:  tools/reclamos.ps1 -Accion liberar [-Sesion <nombre>]   (otra sesion: solo la principal)
#   listar:   tools/reclamos.ps1 -Accion listar

param(
    [Parameter(Mandatory = $true)][ValidateSet('reclamar', 'liberar', 'listar')][string]$Accion,
    [string[]]$Rutas = @(),
    [string]$Tarea = '',
    [string]$Sesion = ''
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'reclamos-comun.ps1')

$raiz = Get-RaizDelWorktree (Get-Location).Path
if ($null -eq $raiz) { Write-Host 'No estas dentro del repositorio de The Grass.'; exit 1 }
$sesionActual = Get-NombreDeSesion $raiz
$comun = Get-DirectorioComunDeGit $raiz

function Invoke-Reclamar {
    # The main session may claim on behalf of a session it is about to launch (/repartir).
    if (-not [string]::IsNullOrEmpty($Sesion)) {
        if ($sesionActual -ne $script:SesionPrincipal) {
            Write-Host 'Solo la sesion principal reclama en nombre de otra sesion.'; exit 1
        }
        $script:sesionActual = $Sesion
    }
    if ($Rutas.Count -eq 0 -or [string]::IsNullOrWhiteSpace($Tarea)) {
        Write-Host 'reclamar necesita -Tarea y al menos una ruta en -Rutas.'; exit 1
    }
    # With -File, PowerShell passes "a,b" as one string: split it here.
    $rutasNormalizadas = @($Rutas | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } |
        Where-Object { $_ } | ForEach-Object { ConvertTo-RutaNormalizada $_ })
    if ($sesionActual -ne $script:SesionPrincipal) {
        $reservadas = @($rutasNormalizadas | Where-Object { Test-RutaDeLaPrincipal $_ })
        if ($reservadas.Count -gt 0) {
            Write-Host "Solo la sesion principal escribe en: $($reservadas -join ', '). Deja la propuesta en tu informe final."
            exit 1
        }
    }
    $resultado = Invoke-ConCerrojo $comun {
        $reclamos = @(Read-Reclamos $comun)
        foreach ($otro in @($reclamos | Where-Object { $_.sesion -ne $sesionActual })) {
            foreach ($ruta in $rutasNormalizadas) {
                foreach ($suya in @($otro.rutas)) {
                    if (Test-PatronesSeSolapan $ruta $suya) {
                        return "Conflicto: '$ruta' se solapa con '$suya', reclamada por la sesion '$($otro.sesion)' ($($otro.tarea)). Avisa al usuario."
                    }
                }
            }
        }
        $propio = $reclamos | Where-Object { $_.sesion -eq $sesionActual } | Select-Object -First 1
        if ($null -ne $propio) {
            $propio.rutas = @(@($propio.rutas) + $rutasNormalizadas | Select-Object -Unique)
            $propio.tarea = $Tarea
        }
        else {
            $reclamos += [pscustomobject]@{
                sesion = $sesionActual; tarea = $Tarea; rutas = $rutasNormalizadas
                desde  = (Get-Date).ToString('yyyy-MM-dd HH:mm')
            }
        }
        Save-Reclamos $comun $reclamos
        return $null
    }
    if ($null -ne $resultado) { Write-Host $resultado; exit 1 }
    Write-Host "Sesion '$sesionActual' reclama: $($rutasNormalizadas -join ', ')"
}

function Invoke-Liberar {
    $objetivo = if ([string]::IsNullOrEmpty($Sesion)) { $sesionActual } else { $Sesion }
    if ($objetivo -ne $sesionActual -and $sesionActual -ne $script:SesionPrincipal) {
        Write-Host 'Solo la sesion principal libera los reclamos de otra sesion.'; exit 1
    }
    Invoke-ConCerrojo $comun {
        $restantes = @(Read-Reclamos $comun | Where-Object { $_.sesion -ne $objetivo })
        Save-Reclamos $comun $restantes
    } | Out-Null
    Write-Host "Reclamos de la sesion '$objetivo' liberados."
}

function Invoke-Listar {
    $reclamos = @(Read-Reclamos $comun)
    if ($reclamos.Count -eq 0) { Write-Host 'No hay reclamos.' }
    foreach ($reclamo in $reclamos) {
        Write-Host "- $($reclamo.sesion) (desde $($reclamo.desde)): $($reclamo.tarea)"
        foreach ($ruta in @($reclamo.rutas)) { Write-Host "    $ruta" }
    }
    Write-Host 'Worktrees:'
    & git -C $raiz worktree list
}

switch ($Accion) {
    'reclamar' { Invoke-Reclamar }
    'liberar' { Invoke-Liberar }
    'listar' { Invoke-Listar }
}
exit 0
