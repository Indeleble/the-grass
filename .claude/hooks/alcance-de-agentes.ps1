# PreToolUse hook (Edit|Write) for The Grass - bootstrap package section 11,
# "Como se hace cumplir el alcance de escritura".
# When the call comes from one of the project's subagents (agent_type in the hook
# input), deny writes outside that agent's "Escribe solo en" column.
# The main session and agents not listed here are not restricted by this hook.
# Paths outside the project are left to blockWritesOutsideWorkingDirectories.

$ErrorActionPreference = 'Stop'

# Patterns are relative to the project root, with forward slashes; -like is
# case-insensitive and '*' also matches '/'.
$scopes = @{
    'creative-director'        = @('docs/00-vision/pilares.md', 'docs/00-vision/glosario.md')
    'technical-director'       = @('docs/20-arquitectura/*', 'docs/40-decisiones/*', 'docs/30-investigacion/*',
                                   'docs/10-sistemas/*/decisiones/*', 'docs/10-sistemas/*/investigacion/*',
                                   'prototypes/spike-*')
    'producer'                 = @('production/*')
    'systems-designer'         = @('docs/10-sistemas/*/especificacion.md', 'docs/10-sistemas/*/pruebas.md', 'data/*')
    'economy-designer'         = @('docs/10-sistemas/produccion/*', 'docs/10-sistemas/logistica/*',
                                   'docs/10-sistemas/construccion/*', 'data/*')
    'world-builder'            = @('docs/10-sistemas/mundo/*', 'docs/10-sistemas/agua/*',
                                   'docs/10-sistemas/ecologia/*', 'docs/10-sistemas/agricultura/*')
    'ux-designer'              = @('docs/10-sistemas/interfaz/*')
    'lead-programmer'          = @('src/*', 'tests/*', 'docs/20-arquitectura/*')
    'godot-csharp-specialist'  = @('src/*', 'tests/*', 'tools/*')
    'ai-programmer'            = @('src/Simulation/*', 'tests/Simulation.Tests/*')
    'ui-programmer'            = @('src/Game/*')
    'godot-shaders-specialist' = @('src/Game/*')
    'art-director'             = @('docs/10-sistemas/arte/*', 'docs/90-referencias/*')
    'technical-artist'         = @('src/Game/*', 'assets/*')
    'sound-designer'           = @('docs/10-sistemas/audio/*')
    'qa-tester'                = @('tests/*', 'production/informes/*')
}

function Write-Deny {
    param([string]$Reason)
    $output = @{
        hookSpecificOutput = @{
            hookEventName            = 'PreToolUse'
            permissionDecision       = 'deny'
            permissionDecisionReason = $Reason
        }
    }
    $output | ConvertTo-Json -Depth 5 -Compress
    exit 0
}

try {
    $data = [Console]::In.ReadToEnd() | ConvertFrom-Json

    $agentType = [string]$data.agent_type
    if ([string]::IsNullOrEmpty($agentType)) { exit 0 }
    if (-not $scopes.ContainsKey($agentType)) { exit 0 }

    $filePath = $data.tool_input.file_path
    if ([string]::IsNullOrEmpty($filePath)) { exit 0 }

    $projectDir = $env:CLAUDE_PROJECT_DIR
    if ([string]::IsNullOrEmpty($projectDir)) { $projectDir = $data.cwd }
    $projectNorm = ($projectDir -replace '\\', '/').TrimEnd('/')
    $normalized = [System.IO.Path]::GetFullPath($filePath) -replace '\\', '/'

    if (-not $normalized.StartsWith($projectNorm + '/', [StringComparison]::OrdinalIgnoreCase)) { exit 0 }
    $relative = $normalized.Substring($projectNorm.Length + 1)

    foreach ($pattern in $scopes[$agentType]) {
        if ($relative -like $pattern) { exit 0 }
    }

    $allowed = $scopes[$agentType] -join ', '
    Write-Deny "El agente $agentType solo escribe en: $allowed (paquete, seccion 11). '$relative' queda fuera de su alcance: devuelve el borrador a quien te llamo y nombra al agente que debe escribirlo."
}
catch {
    Write-Error "alcance-de-agentes.ps1 error: $_"
    exit 0
}
