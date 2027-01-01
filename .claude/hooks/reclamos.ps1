# PreToolUse hook (Edit|Write) for The Grass: parallel sessions (see .claude/rules/sesiones.md).
# - Nobody writes a path claimed by another session.
# - A parallel session (worktree .claude/worktrees/<nombre>) writes only paths it has claimed,
#   never the files reserved to the main session, and never the shared memory.
# - The main session does not write inside the worktrees of the parallel sessions.
# The session comes from the worktree path; the registry from the git common dir.

$ErrorActionPreference = 'Stop'

function Write-Deny {
    param([string]$Reason)
    @{ hookSpecificOutput = @{
            hookEventName            = 'PreToolUse'
            permissionDecision       = 'deny'
            permissionDecisionReason = $Reason
        } } | ConvertTo-Json -Depth 5 -Compress
    exit 0
}

try {
    $data = [Console]::In.ReadToEnd() | ConvertFrom-Json
    $filePath = [string]$data.tool_input.file_path
    if ([string]::IsNullOrEmpty($filePath)) { exit 0 }

    $projectDir = $env:CLAUDE_PROJECT_DIR
    if ([string]::IsNullOrEmpty($projectDir)) { $projectDir = $data.cwd }

    # The common functions live in the main checkout's tools/ and in each worktree's copy.
    . (Join-Path $PSScriptRoot '..\..\tools\reclamos-comun.ps1')

    $ErrorActionPreference = 'Continue'
    $raiz = Get-RaizDelWorktree $projectDir
    if ($null -eq $raiz) { exit 0 }
    $sesion = Get-NombreDeSesion $raiz
    $esPrincipal = $sesion -eq $script:SesionPrincipal
    $ruta = ConvertTo-RutaNormalizada $filePath

    if ($ruta -match '/\.claude-grass/projects/') {
        if ($esPrincipal) { exit 0 }
        Write-Deny "La memoria compartida solo la escribe la sesion principal. Deja lo que haya que recordar en tu informe final."
    }

    if (-not $ruta.StartsWith($raiz + '/', [StringComparison]::OrdinalIgnoreCase)) { exit 0 }
    $relativa = $ruta.Substring($raiz.Length + 1)

    if ($esPrincipal -and $relativa -like '.claude/worktrees/*') {
        Write-Deny "'$relativa' es del worktree de una sesion en paralelo. La principal no escribe ahi: integra su rama con /integrar."
    }

    if (-not $esPrincipal -and (Test-RutaDeLaPrincipal $relativa)) {
        Write-Deny "'$relativa' solo la escribe la sesion principal (indices, agregados, vision, configuracion). Deja la propuesta en tu informe final."
    }

    $comun = Get-DirectorioComunDeGit $raiz
    # Without the registry nobody knows whose the path is: this one fails closed (AI-06).
    try { $reclamos = @(Read-Reclamos $comun) }
    catch { Write-Deny "No se puede leer el registro de reclamos (.git/$script:NombreRegistro): $_ No escribas nada; avisa al usuario para que lo repare." }

    foreach ($otro in @($reclamos | Where-Object { $_.sesion -ne $sesion })) {
        if (Test-RutaCoincide $relativa @($otro.rutas)) {
            Write-Deny "'$relativa' esta reclamada por la sesion '$($otro.sesion)' ($($otro.tarea)). No la toques: avisa al usuario."
        }
    }

    if (-not $esPrincipal) {
        $propio = @($reclamos | Where-Object { $_.sesion -eq $sesion })
        $rutasPropias = @($propio | ForEach-Object { @($_.rutas) })
        if (-not (Test-RutaCoincide $relativa $rutasPropias)) {
            Write-Deny "La sesion '$sesion' no ha reclamado '$relativa'. Reclamala antes: powershell -NoProfile -File tools/reclamos.ps1 -Accion reclamar -Tarea '<tarea>' -Rutas '<patron>'."
        }
    }
    exit 0
}
catch {
    # Fail open: a broken hook must not brick every edit.
    Write-Error "reclamos.ps1 error: $_"
    exit 0
}
