param([ValidatePattern('^0\.1\.\d+$')][string]$Version = '0.1.51')
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$root = Join-Path $PSScriptRoot 'wwwroot\emulators'
New-Item -ItemType Directory -Force $root | Out-Null
$target = Join-Path $root 'swf2es'
$stage = Join-Path $root ('staging-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $stage | Out-Null
try {
    docker run --rm --mount "type=bind,source=$stage,target=/out" -e "SWF_VERSION=$Version" node:22-bookworm-slim sh -ec 'cd /tmp; npm pack swf2es@$SWF_VERSION --silent > /tmp/pkgname; tar -xzf $(cat /tmp/pkgname); test -f package/dist/swf2es.js; cp -R package/. /out/'
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path "$stage\dist\swf2es.js")) { throw 'SWF2ES installation failed; existing engine unchanged.' }
    if ((Get-Content (Join-Path $stage 'package.json') -Raw | ConvertFrom-Json).version -ne $Version) { throw 'Unexpected package version.' }
    if (Test-Path $target) {
        $backup = Join-Path $root ('swf2es-backup-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
        Move-Item $target $backup
    }
    try { Move-Item $stage $target } catch {
        if ($backup -and -not (Test-Path $target)) { Move-Item $backup $target }
        throw
    }
    Write-Host "SWF2ES $Version installed locally. Reload /Game. Use ?engine=cdn to compare."
} finally {
    if (Test-Path $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
}
