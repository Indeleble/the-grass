# PostToolUse hook (Edit|Write) for The Grass - bootstrap package section 4, own hook 1.
# After an edit to a C# or build file: dotnet build of the solution with warnings as
# errors, then dotnet format --verify-no-changes on the edited .cs file.
# A failure is fed back to Claude (decision "block"); PostToolUse cannot undo the edit.
# Silent until the solution exists (/setup-engine) and for prototypes/, which are
# outside the solution on purpose.
#
# Format-only mode (GRASS_HOOK_SOLO_FORMATO=1, set by tools/lanzar-sesion.ps1 -SoloFormato):
# only the edited .cs file is formatted (whitespace rules of .editorconfig), without
# loading or building the solution. Compile errors, warnings and analyser rules are left
# to the build the session runs itself. Experiment under measurement, off by default.

$ErrorActionPreference = 'Stop'

function Write-Feedback {
    param([string]$Reason)
    @{ decision = 'block'; reason = $Reason } | ConvertTo-Json -Compress
    exit 0
}

function Get-Summary {
    param([string[]]$Lines, [int]$Max = 40)
    $relevant = $Lines | Where-Object { $_ -match '\b(error|warning)\b' }
    if (-not $relevant) { $relevant = $Lines }
    ($relevant | Select-Object -Unique | Select-Object -First $Max) -join "`n"
}

try {
    $data = [Console]::In.ReadToEnd() | ConvertFrom-Json

    $filePath = $data.tool_input.file_path
    if ([string]::IsNullOrEmpty($filePath)) { exit 0 }

    $projectDir = $env:CLAUDE_PROJECT_DIR
    if ([string]::IsNullOrEmpty($projectDir)) { $projectDir = $data.cwd }
    $projectNorm = ($projectDir -replace '\\', '/').TrimEnd('/')

    # Record the edit for tests-al-terminar.ps1, before any filter below. A failure here
    # must not stop the build.
    try {
        . (Join-Path $PSScriptRoot 'cambios-de-sesion.ps1')
        Add-CambioDeSesion -SessionId $data.session_id -ProjectDir $projectDir -FilePath $filePath
    }
    catch {
        [Console]::Error.WriteLine("compilar-y-formatear.ps1: no se pudo anotar el cambio: $_")
    }

    $normalized = $filePath -replace '\\', '/'
    $name = [IO.Path]::GetFileName($normalized)
    $ext = [IO.Path]::GetExtension($normalized).ToLowerInvariant()

    $buildExtensions = @('.cs', '.csproj', '.props', '.targets', '.sln', '.slnx')
    $buildNames = @('.editorconfig', 'CodeMetricsConfig.txt', 'global.json')
    if (($buildExtensions -notcontains $ext) -and ($buildNames -notcontains $name)) { exit 0 }

    if (-not $normalized.StartsWith($projectNorm + '/', [StringComparison]::OrdinalIgnoreCase)) { exit 0 }
    $relative = $normalized.Substring($projectNorm.Length + 1)
    if ($relative -like 'prototypes/*') { exit 0 }

    $solution = Get-ChildItem -LiteralPath $projectDir -File |
        Where-Object { $_.Extension -in @('.sln', '.slnx') } |
        Select-Object -First 1
    if (-not $solution) { exit 0 }

    Set-Location -LiteralPath $projectDir

    # Native tools write to stderr on normal failures; in Windows PowerShell 5.1 that
    # would become a terminating error under 'Stop'. Exit codes are checked instead.
    $ErrorActionPreference = 'Continue'
    # Stable English output so the summary filter does not depend on the OS language.
    $env:DOTNET_CLI_UI_LANGUAGE = 'en'

    if ($env:GRASS_HOOK_SOLO_FORMATO -eq '1') {
        if ($ext -ne '.cs') { exit 0 }
        $before = (Get-FileHash -LiteralPath $filePath).Hash
        $formatOutput = & dotnet format whitespace . --folder --include $relative 2>&1 | ForEach-Object { "$_" }
        if ($LASTEXITCODE -ne 0) {
            $summary = Get-Summary -Lines $formatOutput
            Write-Feedback "dotnet format whitespace falla en ${relative}:`n$summary"
        }
        # The session has to know the file changed under it, or its next edit fails.
        if ((Get-FileHash -LiteralPath $filePath).Hash -ne $before) {
            @{ hookSpecificOutput = @{
                    hookEventName     = 'PostToolUse'
                    additionalContext = "El hook ha reformateado $relative. Leelo antes de volver a editarlo."
                } } | ConvertTo-Json -Depth 5 -Compress
        }
        exit 0
    }

    $buildOutput = & dotnet build $solution.Name -nologo -v q -warnaserror 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -ne 0) {
        $summary = Get-Summary -Lines $buildOutput
        Write-Feedback "dotnet build falla tras editar $relative (warnings como errores). Corrigelo antes de seguir:`n$summary"
    }

    if ($ext -eq '.cs') {
        $formatOutput = & dotnet format $solution.Name --verify-no-changes --no-restore --include $relative 2>&1 | ForEach-Object { "$_" }
        if ($LASTEXITCODE -ne 0) {
            $summary = Get-Summary -Lines $formatOutput
            Write-Feedback "dotnet format --verify-no-changes falla en $relative. Ejecuta 'dotnet format $($solution.Name) --include $relative' o corrige a mano:`n$summary"
        }
    }

    exit 0
}
catch {
    # Fail open: a broken hook must not brick every edit.
    Write-Error "compilar-y-formatear.ps1 error: $_"
    exit 0
}
