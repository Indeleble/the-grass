# PreToolUse hook (Edit|Write) for The Grass - bootstrap package section 4, own hook 2.
# Denies writing Godot references into src/Simulation and src/ModApi (CLAUDE.md:
# Simulation is pure C#; mods only see TheGrass.ModApi, never Godot).
# Checks the text being written (Write: content; Edit: new_string), not the whole file.
# No GRASS_ADMIN bypass: this rule is non-negotiable architecture.
# The architecture test in tests/Simulation.Tests is the second line of defence.

$ErrorActionPreference = 'Stop'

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

    $filePath = $data.tool_input.file_path
    if ([string]::IsNullOrEmpty($filePath)) { exit 0 }

    $normalized = [System.IO.Path]::GetFullPath($filePath) -replace '\\', '/'
    if ($normalized -notmatch '/src/(Simulation|ModApi)/') { exit 0 }

    $texts = @()
    if ($data.tool_input.content) { $texts += [string]$data.tool_input.content }
    if ($data.tool_input.new_string) { $texts += [string]$data.tool_input.new_string }
    if ($data.tool_input.edits) {
        foreach ($edit in $data.tool_input.edits) {
            if ($edit.new_string) { $texts += [string]$edit.new_string }
        }
    }
    if ($texts.Count -eq 0) { exit 0 }
    $text = $texts -join "`n"

    $patterns = [ordered]@{
        'using Godot'                      = '(?m)^\s*(global\s+)?using\s+(static\s+)?Godot[\w.]*'
        'alias de Godot'                   = '(?m)^\s*(global\s+)?using\s+\w+\s*=\s*Godot[\w.]*'
        'SDK Godot.NET.Sdk'                = 'Godot\.NET\.Sdk[\w./]*'
        'paquete GodotSharp'               = '\bGodotSharp\w*'
        'referencia al proyecto de Godot'  = 'ProjectReference[^>]*Game\.csproj'
        'tipo cualificado Godot.*'         = '\bGodot\.[A-Z][\w.]*'
    }

    foreach ($label in $patterns.Keys) {
        if ($text -match $patterns[$label]) {
            $found = $Matches[0].Trim()
            Write-Deny "Prohibido referenciar Godot en src/Simulation y src/ModApi (CLAUDE.md, Arquitectura). Encontrado: $label ($found). La simulacion es C# puro; la presentacion va en src/Game y lee el estado o envia comandos."
        }
    }

    exit 0
}
catch {
    Write-Error "bloquear-godot-en-simulation.ps1 error: $_"
    exit 0
}
