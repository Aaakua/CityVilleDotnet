# Read-only diagnostics for the existing classic Docker stack.
param([switch]$SelfTest)
$ErrorActionPreference = 'Stop'
function Test-LoginRedirect([string]$Location) {
    if ([string]::IsNullOrWhiteSpace($Location)) { return $false }
    try {
        $u=[Uri]::new([Uri]'http://localhost:5221/Game',$Location)
        return ($u.Scheme -eq 'http' -and $u.Host -in @('localhost','127.0.0.1') -and
            $u.Port -eq 5221 -and $u.AbsolutePath -eq '/Account/Login')
    } catch { return $false }
}
function Test-Route($Route,[string]$Kind) {
    $type=([string]$Route.Type).Split(';')[0].Trim().ToLowerInvariant()
    switch ($Kind) {
        'game' { return (($Route.Status -eq 200 -and $type -eq 'text/html') -or ($Route.Status -eq 302 -and (Test-LoginRedirect $Route.Location))) }
        'css' { return ($Route.Status -eq 200 -and $type -eq 'text/css') }
        'js' { return ($Route.Status -eq 200 -and $type -in @('text/javascript','application/javascript','application/x-javascript')) }
        'xml' { return ($Route.Status -eq 200 -and $type -in @('application/xml','text/xml')) }
        default { return $false }
    }
}
function Test-ClassicHealth([string]$Sql,[string]$Api,$Game,$Css,$Js,$Xml,[bool]$Assets) {
    return ($Sql -eq 'running|healthy' -and $Api -eq 'running' -and $Assets -and
        (Test-Route $Game 'game') -and (Test-Route $Css 'css') -and
        (Test-Route $Js 'js') -and (Test-Route $Xml 'xml'))
}
if ($SelfTest) {
    $game=@{Status=302;Type='';Location='/Account/Login?ReturnUrl=%2FGame'}
    $css=@{Status=200;Type='text/css; charset=utf-8'}
    $js=@{Status=200;Type='application/javascript'}
    $xml=@{Status=200;Type='application/xml'}
    if (-not (Test-ClassicHealth 'running|healthy' 'running' $game $css $js $xml $true)) { throw 'Healthy stack rejected' }
    foreach ($bad in @('https://example.test/Account/Login','//example.test/Account/Login','http://localhost:5222/Account/Login','/Error','')) {
        if (Test-Route @{Status=302;Location=$bad} 'game') { throw 'Invalid redirect accepted' }
    }
    if (Test-Route @{Status=200;Type='text/html'} 'css') { throw 'HTML accepted as CSS' }
    if (Test-Route @{Status=200;Type='text/html'} 'js') { throw 'HTML accepted as JS' }
    if (Test-Route @{Status=200;Type='text/html'} 'xml') { throw 'HTML accepted as XML' }
    if (Test-ClassicHealth 'running|healthy' 'running' $game $css $js $xml $false) { throw 'Missing originals accepted' }
    if (Test-ClassicHealth 'exited|unhealthy' 'running' $game $css $js $xml $true) { throw 'Stopped SQL accepted' }
    if (Test-ClassicHealth 'running|healthy' 'exited' $game $css $js $xml $true) { throw 'Stopped API accepted' }
    Write-Host 'PASS: classic health classification, redirect, MIME and asset requirements'
    exit 0
}
Add-Type -AssemblyName System.Net.Http
$handler=New-Object System.Net.Http.HttpClientHandler
$handler.AllowAutoRedirect=$false
$client=New-Object System.Net.Http.HttpClient($handler)
$client.Timeout=[TimeSpan]::FromSeconds(20)
function Get-Route([string]$Path) {
    try {
        $response=$client.GetAsync(('http://localhost:5221'+$Path),[System.Net.Http.HttpCompletionOption]::ResponseHeadersRead).GetAwaiter().GetResult()
        try { return @{Status=[int]$response.StatusCode;Type=[string]$response.Content.Headers.ContentType;Location=[string]$response.Headers.Location} }
        finally { $response.Dispose() }
    } catch { return @{Status=0;Type='';Location=''} }
}
try {
    $sql=docker inspect --format '{{.State.Status}}|{{if .State.Health}}{{.State.Health.Status}}{{else}}none{{end}}' cityville-sqlserver
    if ($LASTEXITCODE -ne 0) { throw 'Classic SQL container unavailable' }
    $api=docker inspect --format '{{.State.Status}}' cityville-api
    if ($LASTEXITCODE -ne 0) { throw 'Classic API container unavailable' }
    $assets=$false
    if ($api -eq 'running') {
        docker exec cityville-api sh -c 'for f in Game.2012.swf Preloader.swf EmbeddedArt.swf gameSettings.xml questSettings.xml settings.amf.z; do test -s "/app/wwwroot/$f" || exit 1; done'
        $assets=($LASTEXITCODE -eq 0)
    }
    $game=Get-Route '/Game'; $css=Get-Route '/css/portal-theme.css'; $js=Get-Route '/js/portal-theme.js'; $xml=Get-Route '/gameSettings.compat.xml'
    Write-Host "SQL=$sql API=$api Originals=$assets Game=$($game.Status) CSS=$($css.Status) JS=$($js.Status) XML=$($xml.Status)"
    if (-not (Test-ClassicHealth $sql $api $game $css $js $xml $assets)) { throw 'Classic smoke check failed; inspect logs before updating' }
    Write-Host 'PASS: services, original files and portal routes respond. This does not verify save integrity or gameplay.'
} finally { $client.Dispose(); $handler.Dispose() }
