# PreToolUse hook (Edit|Write) for The Grass.
# Blocks edits to docs/ files whose frontmatter has "estado: aprobado",
# since that can't be expressed as a static path-based permission rule.
# GRASS_ADMIN=1 (set by tools\claude-grass.cmd admin) allows the edit through,
# matching the fallback described in the bootstrap package section 14.

$ErrorActionPreference = 'Stop'

function Write-Decision {
    param([string]$Decision, [string]$Reason)
    $output = @{
        hookSpecificOutput = @{
            hookEventName         = 'PreToolUse'
            permissionDecision    = $Decision
            permissionDecisionReason = $Reason
        }
    }
    $output | ConvertTo-Json -Depth 5 -Compress
    exit 0
}

try {
    $inputJson = [Console]::In.ReadToEnd()
    $data = $inputJson | ConvertFrom-Json

    $filePath = $data.tool_input.file_path
    if ([string]::IsNullOrEmpty($filePath)) {
        exit 0
    }

    $normalized = $filePath -replace '\\', '/'
    if ($normalized -notmatch '/docs/' -or -not $normalized.EndsWith('.md')) {
        exit 0
    }

    if (-not (Test-Path -LiteralPath $filePath)) {
        # New file: nothing approved yet.
        exit 0
    }

    $header = Get-Content -LiteralPath $filePath -TotalCount 20 -ErrorAction Stop
    $isApproved = $header | Where-Object { $_ -match '^\s*estado\s*:\s*aprobado\s*$' }

    if (-not $isApproved) {
        exit 0
    }

    if ($env:GRASS_ADMIN -eq '1') {
        Write-Decision -Decision 'allow' -Reason "GRASS_ADMIN=1: edicion de documento aprobado permitida en modo admin ($filePath)."
    }

    Write-Decision -Decision 'deny' -Reason "Documento con estado: aprobado. No se edita sin aprobacion explicita del usuario (usa /propagate-design-change o relanza con 'tools\claude-grass.cmd admin' tras su OK)."
}
catch {
    # Fail open: a broken hook must not silently brick every edit.
    Write-Error "proteger-documentos-aprobados.ps1 error: $_"
    exit 0
}
