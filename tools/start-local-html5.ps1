param([Parameter(Mandatory=$true)][string]$AssetSource)
$ErrorActionPreference = 'Stop'
$Root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$Source = (Resolve-Path $AssetSource).Path
$Target = Join-Path $Root 'wwwroot'
$Compose = Join-Path $Root 'compose.html5.yml'
if ((Split-Path $Root -Leaf) -ne 'CityVille2012-Html5') {
    throw 'Run only from the separate CityVille2012-Html5 worktree.'
}
if ($Source -eq $Target -or $Source.StartsWith($Root + '\', [StringComparison]::OrdinalIgnoreCase)) {
    throw 'The original asset source must be outside the lab worktree.'
}
if (-not (Test-Path $Compose -PathType Leaf)) { throw 'Lab compose missing.' }
if (Test-Path $Target) {
    if ((Get-Item $Target).Attributes -band [IO.FileAttributes]::ReparsePoint) {
        throw 'Lab wwwroot cannot be a symlink or junction.'
    }
}
$required = @('Preloader.swf','gameSettings.xml','questSettings.xml','effectsConfig.xml',
    'FontMapper.swf','lang\locale_en_US.swf','bootstrap.xml','settings.amf.z',
    'EmbeddedArt.swf','Game.2012.swf','assets')
foreach ($file in $required) {
    if (-not (Test-Path (Join-Path $Source $file))) { throw "Missing original resource: $file" }
}
New-Item -ItemType Directory -Path $Target,(Join-Path $Root 'logs') -Force | Out-Null
# Copy original resources, never mirror/delete, never copy player pictures or secrets.
# Exclude reparse points and generated compatibility XML.
& robocopy $Source $Target /E /XJ /R:1 /W:1 /NFL /NDL /NP /XD pictures logs keys data .git /XF gameSettings.compat.xml gameSettings.lab-wilderness.xml .env *.bak *.mdf *.ldf
if ($LASTEXITCODE -ge 8) { throw "Asset copy failed: $LASTEXITCODE" }
foreach ($file in $required) {
    if (-not (Test-Path (Join-Path $Target $file))) { throw "Missing lab resource: $file" }
}
$EnvFile = Join-Path $Root '.env'
if (-not (Test-Path $EnvFile)) {
    $bytes = New-Object byte[] 24
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    $password = 'HtmlAa1!' + ([BitConverter]::ToString($bytes) -replace '-', '')
    Set-Content -Path $EnvFile -Value "CV_HTML5_SQL_PASSWORD=$password" -Encoding ascii
}
Push-Location $Root
try {
    $argsBase = @('compose','-p','cityville2012-html5','-f',$Compose,'--env-file',$EnvFile)
    & docker @argsBase config --quiet
    if ($LASTEXITCODE -ne 0) { throw 'Lab compose configuration invalid.' }
    & docker @argsBase build api
    if ($LASTEXITCODE -ne 0) { throw 'Lab build failed; production unchanged.' }
    & docker @argsBase up -d
    if ($LASTEXITCODE -ne 0) { throw 'Lab startup failed; production unchanged.' }
    & docker @argsBase ps
    Write-Host 'HTML5 starting: http://localhost:5223/Native'
    Write-Host 'Open a separate browser profile and register a NEW test account.'
    Write-Host 'Check startup with: docker compose -p cityville2012-html5 -f compose.html5.yml logs --tail 80 api'
} finally { Pop-Location }
