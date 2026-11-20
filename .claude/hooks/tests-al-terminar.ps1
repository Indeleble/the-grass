# Stop hook for The Grass - bootstrap package section 4, own hook 4.
# Before Claude ends a turn: if there are uncommitted changes in src/, tests/, tools/
# or data/, run the simulation tests. If they fail, block the stop once and tell
# Claude why. A committed TDD red phase leaves the tree clean, so it does not trigger.
# stop_hook_active prevents a loop: the second attempt to stop always goes through.
# Silent until tests/Simulation.Tests exists (/test-setup).

$ErrorActionPreference = 'Stop'

try {
    $data = [Console]::In.ReadToEnd() | ConvertFrom-Json
    if ($data.stop_hook_active -eq $true) { exit 0 }

    $projectDir = $env:CLAUDE_PROJECT_DIR
    if ([string]::IsNullOrEmpty($projectDir)) { $projectDir = $data.cwd }

    $testsProject = Join-Path $projectDir 'tests/Simulation.Tests'
    if (-not (Test-Path -LiteralPath $testsProject)) { exit 0 }

    Set-Location -LiteralPath $projectDir

    # Native tools write to stderr on normal failures; in Windows PowerShell 5.1 that
    # would become a terminating error under 'Stop'. Exit codes are checked instead.
    $ErrorActionPreference = 'Continue'
    # Stable English output so the summary filter does not depend on the OS language.
    $env:DOTNET_CLI_UI_LANGUAGE = 'en'

    $changes = & git status --porcelain -- src tests tools data 2>$null
    if (-not $changes) { exit 0 }

    $testOutput = & dotnet test 'tests/Simulation.Tests' -nologo -v q 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -eq 0) { exit 0 }

    $relevant = $testOutput | Where-Object { $_ -match '\[FAIL\]|Assert|Expected|Actual|\berror\b|Failed!' }
    if (-not $relevant) { $relevant = $testOutput }
    $summary = ($relevant | Select-Object -Unique | Select-Object -First 40) -join "`n"

    $reason = "Hay cambios sin commit en src/, tests/, tools/ o data/ y 'dotnet test tests/Simulation.Tests' falla. " +
        "No des la tarea por terminada: arreglalo. Si es la fase roja esperada de TDD (test recien escrito que falla por la razon esperada), dilo explicitamente en tu respuesta y termina.`n$summary"

    @{ decision = 'block'; reason = $reason } | ConvertTo-Json -Compress
    exit 0
}
catch {
    Write-Error "tests-al-terminar.ps1 error: $_"
    exit 0
}
