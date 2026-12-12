# Read-only diagnostics for the existing classic Docker stack.
param([switch]$SelfTest)
$ErrorActionPreference = 'Stop'
function Test-ClassicHealth([string]$Sql,[string]$Api,[int]$Game,[int]$Css,[int]$Js) {
    return ($Sql -eq 'running|healthy' -and $Api -eq 'running' -and
        $Game -in @(200,302) -and $Css -eq 200 -and $Js -eq 200)
}
if ($SelfTest) {
    if (-not (Test-ClassicHealth 'running|healthy' 'running' 302 200 200)) { throw 'Expected healthy stack' }
    if (Test-ClassicHealth 'exited|unhealthy' 'running' 200 200 200) { throw 'Stopped SQL accepted' }
    if (Test-ClassicHealth 'running|healthy' 'exited' 200 200 200) { throw 'Stopped API accepted' }
    if (Test-ClassicHealth 'running|healthy' 'running' 200 404 200) { throw 'Missing CSS accepted' }
    if (Test-ClassicHealth 'running|healthy' 'running' 500 200 200) { throw 'Game HTTP error accepted' }
    Write-Host 'PASS: classic health classification'
    exit 0
}
function Get-Status([string]$Path) {
    try {
        $result=Invoke-WebRequest -UseBasicParsing -Uri ("http://localhost:5221"+$Path) -MaximumRedirection 0 -TimeoutSec 20 -ErrorAction Stop
        return [int]$result.StatusCode
    } catch {
        if ($null -ne $_.Exception.Response) { return [int]$_.Exception.Response.StatusCode }
        return 0
    }
}
$sql = docker inspect --format '{{.State.Status}}|{{if .State.Health}}{{.State.Health.Status}}{{else}}none{{end}}' cityville-sqlserver
if ($LASTEXITCODE -ne 0) { throw 'Classic SQL container unavailable' }
$api = docker inspect --format '{{.State.Status}}' cityville-api
if ($LASTEXITCODE -ne 0) { throw 'Classic API container unavailable' }
$game=Get-Status '/Game'
$css=Get-Status '/css/portal-theme.css'
$js=Get-Status '/js/portal-theme.js'
Write-Host "SQL=$sql API=$api Game=$game CSS=$css JS=$js"
if (-not (Test-ClassicHealth $sql $api $game $css $js)) { throw 'Classic smoke check failed; inspect logs before updating' }
Write-Host 'PASS: local services and portal routes respond. This does not verify save integrity or gameplay.'
