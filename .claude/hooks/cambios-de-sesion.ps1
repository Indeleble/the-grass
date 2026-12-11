# Which code files each session has edited, so that in the main checkout, shared by several
# sessions, tests-al-terminar.ps1 only holds a session to its own changes.
# Dot-sourced by compilar-y-formatear.ps1 (records) and tests-al-terminar.ps1 (reads).
# One file per session id in <git common dir>/grass-sesiones/. Only its owner reads it, so a
# session that dies without cleaning up affects nobody. Edits made from the shell (dotnet
# format, git merge, scripts) are not recorded.

. (Join-Path $PSScriptRoot '..\..\tools\reclamos-comun.ps1')

$script:CarpetasConTests = @('src', 'tests', 'tools', 'data')
$script:CarpetaDeCambios = 'grass-sesiones'
$script:DiasDeRegistro = 7

function Get-CarpetaDeCambios {
    param([string]$ProjectDir)
    $comun = Get-DirectorioComunDeGit $ProjectDir
    if ($null -eq $comun) { return $null }
    return Join-Path $comun $script:CarpetaDeCambios
}

function Get-ArchivoDeCambios {
    param([string]$SessionId, [string]$ProjectDir)
    # The id becomes a file name: anything unexpected is rejected.
    if ($SessionId -notmatch '^[\w-]+$') { return $null }
    $carpeta = Get-CarpetaDeCambios $ProjectDir
    if ($null -eq $carpeta) { return $null }
    return Join-Path $carpeta "$SessionId.txt"
}

function Add-CambioDeSesion {
    param([string]$SessionId, [string]$ProjectDir, [string]$FilePath)
    $raiz = ConvertTo-RutaNormalizada $ProjectDir
    $ruta = ConvertTo-RutaNormalizada $FilePath
    if (-not $ruta.StartsWith($raiz + '/', [StringComparison]::OrdinalIgnoreCase)) { return }
    $relativa = $ruta.Substring($raiz.Length + 1)
    if ($script:CarpetasConTests -notcontains $relativa.Split('/')[0]) { return }

    $archivo = Get-ArchivoDeCambios $SessionId $ProjectDir
    if ($null -eq $archivo) { return }
    [System.IO.Directory]::CreateDirectory((Split-Path -Parent $archivo)) | Out-Null
    # Subagents share the session id, so two hooks may append at once.
    for ($intento = 1; $intento -le 10; $intento++) {
        try { [System.IO.File]::AppendAllText($archivo, "$relativa`n"); return }
        catch { if ($intento -eq 10) { throw }; Start-Sleep -Milliseconds 50 }
    }
}

function Get-CambiosDeSesion {
    param([string]$SessionId, [string]$ProjectDir)
    $archivo = Get-ArchivoDeCambios $SessionId $ProjectDir
    if (($null -eq $archivo) -or -not (Test-Path -LiteralPath $archivo)) { return @() }
    return @([System.IO.File]::ReadAllLines($archivo) | Select-Object -Unique)
}

function Remove-CambiosAntiguos {
    param([string]$ProjectDir)
    $carpeta = Get-CarpetaDeCambios $ProjectDir
    if (($null -eq $carpeta) -or -not (Test-Path -LiteralPath $carpeta)) { return }
    $limite = (Get-Date).AddDays(-$script:DiasDeRegistro)
    Get-ChildItem -LiteralPath $carpeta -Filter '*.txt' -File |
        Where-Object { $_.LastWriteTime -lt $limite } |
        Remove-Item -Force -ErrorAction SilentlyContinue
}
