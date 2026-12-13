# Stop hook for The Grass - bootstrap package section 4, own hook 4.
# Before Claude ends a turn: if there are uncommitted changes in src/, tests/, tools/
# or data/, run the solution tests. If they fail, block the stop once and tell
# Claude why. A committed TDD red phase leaves the tree clean, so it does not trigger.
# stop_hook_active prevents a loop: the second attempt to stop always goes through.
# The main checkout is shared by several sessions: there it only runs when some uncommitted
# file was edited by this session (cambios-de-sesion.ps1), and names the others apart.
# A worktree belongs to one session, so every change in it counts.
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

    $changes = & git -c core.quotepath=false status --porcelain --untracked-files=all -- src tests tools data 2>$null
    if (-not $changes) { exit 0 }

    $ownership = ''
    try {
        . (Join-Path $PSScriptRoot 'cambios-de-sesion.ps1')
        Remove-CambiosAntiguos $projectDir
        $isMain = (Get-NombreDeSesion (Get-RaizDelWorktree $projectDir)) -eq $script:SesionPrincipal
        if ($isMain -and $data.session_id) {
            # Porcelain: two status letters, a space, the path ("old -> new" for renames).
            $dirty = @($changes | ForEach-Object { ($_.Substring(3) -split ' -> ')[-1].Trim('"') })
            $recorded = @(Get-CambiosDeSesion $data.session_id $projectDir)
            $own = @($dirty | Where-Object { $recorded -contains $_ })
            if ($own.Count -eq 0) { exit 0 }
            $others = @($dirty | Where-Object { $recorded -notcontains $_ })
            if ($others.Count -gt 0) {
                $ownership = "`nTuyos: " + (($own | Select-Object -First 15) -join ', ') +
                    "`nNo anotados como tuyos (de otra sesion, o hechos desde la shell): " +
                    (($others | Select-Object -First 15) -join ', ') +
                    "`nArregla solo lo tuyo. Si el fallo viene de lo de otra sesion, no lo toques: dilo y termina."
            }
        }
    }
    catch {
        # Unknown ownership: keep the strict behaviour and run the tests.
        [Console]::Error.WriteLine("tests-al-terminar.ps1: no se pudo saber de quien son los cambios: $_")
    }

    # Slow tests are left to the main session, which runs the whole battery when integrating.
    $testOutput = & dotnet test 'TheGrass.sln' --filter 'Category!=Slow' -nologo -v q 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -eq 0) { exit 0 }

    $relevant = $testOutput | Where-Object { $_ -match '\[FAIL\]|Assert|Expected|Actual|\berror\b|Failed!' }
    if (-not $relevant) { $relevant = $testOutput }
    $summary = ($relevant | Select-Object -Unique | Select-Object -First 40) -join "`n"

    $reason = "Hay cambios sin commit en src/, tests/, tools/ o data/ y 'dotnet test TheGrass.sln' falla. " +
        "No des la tarea por terminada: arreglalo. Si es la fase roja esperada de TDD (test recien escrito que falla por la razon esperada), dilo explicitamente en tu respuesta y termina.$ownership`n$summary"

    @{ decision = 'block'; reason = $reason } | ConvertTo-Json -Compress
    exit 0
}
catch {
    Write-Error "tests-al-terminar.ps1 error: $_"
    exit 0
}
