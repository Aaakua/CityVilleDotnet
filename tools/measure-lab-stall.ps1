# Read-only local Lab diagnostic; never executes gameplay or SQL transactions.
param([ValidateRange(1,60)][int]$SinceMinutes=10,[string]$OutputDirectory,[switch]$SelfTest)
$ErrorActionPreference='Stop'
function Get-LogSummary([string[]]$Lines){
    $s=[ordered]@{SlowHttp=0;GatewaySlow=0;LoginSlow=0;MaxHttpMs=0;SqlTimeout=0;DbCommandFailed=0;InvalidHarvest=0;AlreadyOpen=0;AssetMissing=0;Http429=0;Http5xx=0}
    foreach($line in $Lines){
        if($line -match 'Slow HTTP\s+"?(GET|POST|HEAD)"?\s+"?([^"\s]+)"?:\s+(\d{3})\s+in\s+(\d+)\s+ms'){
            $route=$Matches[2];$status=[int]$Matches[3];$ms=[long]$Matches[4]
            $s.SlowHttp++;$s.MaxHttpMs=[Math]::Max([long]$s.MaxHttpMs,$ms)
            if($route -match 'gateway\.php'){$s.GatewaySlow++}
            if($route -match '/Account/Login'){$s.LoginSlow++}
            if($status -eq 429){$s.Http429++}
            if($status -ge 500 -and $status -lt 600){$s.Http5xx++}
        }
        if($line -match 'Execution Timeout Expired|Error Number:\s*-2\b|Timeout expired'){$s.SqlTimeout++}
        if($line -match 'Failed executing DbCommand'){$s.DbCommandFailed++}
        if($line -match 'Building is not harvestable'){$s.InvalidHarvest++}
        if($line -match 'Building is already open'){$s.AlreadyOpen++}
        if($line -match 'Asset not found|Original wilderness simulation data missing'){$s.AssetMissing++}
    }
    [pscustomobject]$s
}
function Get-ProbeKind($Status,[string]$Mime,[string]$Asset,[string]$Expected){
    if($Status -eq 0){return 'unreachable'}
    if($Status -ne 200){return "HTTP-$Status"}
    $type=$Mime.Split(';')[0].Trim().ToLowerInvariant()
    if($type -ne $Expected -and -not ($Expected -eq 'application/javascript' -and $type -in @('text/javascript','application/x-javascript'))){return 'unexpected-content-type'}
    if($Asset -and $Asset -ne 'case-recovered'){return 'adapted'}
    return 'available'
}
if($SelfTest){
    $s=Get-LogSummary @(
        'Slow HTTP "GET" "/Account/Login": 200 in 9149 ms',
        'Slow HTTP "POST" "/gateway.php?secret=not-output": 500 in 125716 ms',
        'Slow HTTP "POST" "/gateway.php": 429 in 800 ms',
        'Execution Timeout Expired','Failed executing DbCommand','Building is not harvestable','Building is already open','Asset not found'
    )
    if($s.SlowHttp -ne 3 -or $s.GatewaySlow -ne 2 -or $s.LoginSlow -ne 1 -or $s.MaxHttpMs -ne 125716 -or $s.SqlTimeout -ne 1 -or $s.DbCommandFailed -ne 1 -or $s.InvalidHarvest -ne 1 -or $s.AlreadyOpen -ne 1 -or $s.AssetMissing -ne 1 -or $s.Http429 -ne 1 -or $s.Http5xx -ne 1){throw 'Log classifier regression'}
    if(($s|ConvertTo-Json) -match 'secret|not-output'){throw 'Unexpected raw URL in report'}
    if((Get-ProbeKind 200 'image/png' 'default-fallback' 'image/png') -ne 'adapted'){throw 'Fallback treated as original'}
    if((Get-ProbeKind 200 'text/html' '' 'image/png') -ne 'unexpected-content-type'){throw 'HTML treated as PNG'}
    if((Get-ProbeKind 0 '' '' 'image/png') -ne 'unreachable'){throw 'Connection failure ignored'}
    if((Get-ProbeKind 404 '' '' 'image/png') -ne 'HTTP-404'){throw 'Missing resource ignored'}
    if((Get-ProbeKind 200 'image/png' 'case-recovered' 'image/png') -ne 'available'){throw 'Case-recovered original rejected'}
    if((Get-ProbeKind 200 'text/javascript' '' 'application/javascript') -ne 'available'){throw 'JS MIME rejected'}
    Write-Host 'PASS: bounded Lab diagnostic classifications and redaction'
    exit 0
}
function Get-DockerState([string]$Name){
    $raw=docker inspect $Name
    if($LASTEXITCODE -ne 0){throw "Missing Lab container: $Name"}
    $data=($raw|Out-String|ConvertFrom-Json)[0]
    [pscustomobject]@{Name=$Name;Id=$data.Id;Status=$data.State.Status;Health=$data.State.Health.Status;OOMKilled=$data.State.OOMKilled;RestartCount=$data.RestartCount;ExitCode=$data.State.ExitCode}
}
Add-Type -AssemblyName System.Net.Http
$handler=[System.Net.Http.HttpClientHandler]::new()
$handler.AllowAutoRedirect=$false
$client=[System.Net.Http.HttpClient]::new($handler)
$client.Timeout=[TimeSpan]::FromSeconds(10)
function Measure-Resource([string]$Path,[string]$Expected){
    $clock=[System.Diagnostics.Stopwatch]::StartNew()
    $code=0;$mime='';$asset=''
    try{
        $response=$client.GetAsync(('http://127.0.0.1:5222'+$Path),[System.Net.Http.HttpCompletionOption]::ResponseHeadersRead).GetAwaiter().GetResult()
        try{
            $code=[int]$response.StatusCode
            $mime=[string]$response.Content.Headers.ContentType
            if($response.Headers.Contains('X-CityVille-Asset')){$asset=($response.Headers.GetValues('X-CityVille-Asset') -join ',')}
        }finally{$response.Dispose()}
    }catch{}finally{$clock.Stop()}
    [pscustomobject]@{Path=$Path;Status=$code;Ms=$clock.ElapsedMilliseconds;Type=$mime;Asset=$asset;Kind=(Get-ProbeKind $code $mime $asset $Expected)}
}
try{
    $api=Get-DockerState 'cityville2012-lab-api-1'
    $sql=Get-DockerState 'cityville2012-lab-sqlserver-1'
    $old=$ErrorActionPreference
    try{
        $ErrorActionPreference='Continue'
        $lines=@(docker logs --since "$($SinceMinutes)m" --tail 3000 cityville2012-lab-api-1 2>&1 | ForEach-Object{[string]$_})
        $logExit=$LASTEXITCODE
    }finally{$ErrorActionPreference=$old}
    if($logExit -ne 0){throw 'Lab log collection failed'}
    $routes=@(
        (Measure-Resource '/Account/Login' 'text/html'),
        (Measure-Resource '/css/portal-theme.css' 'text/css'),
        (Measure-Resource '/js/portal-theme.js' 'application/javascript'),
        (Measure-Resource '/assets/wilderness/WildernessData/WildernessClientData2.txt' 'text/plain'),
        (Measure-Resource '/assets/missions/mama_whale1_icon.png' 'image/png'),
        (Measure-Resource '/assets/feed_virals/whale_rescue/viral_whalerescue_spyglass_75x75.png' 'image/png')
    )
    $stats=@(docker stats --no-stream --format '{{.Name}} {{.CPUPerc}} {{.MemUsage}}' cityville2012-lab-api-1 cityville2012-lab-sqlserver-1)
    if($LASTEXITCODE -ne 0){throw 'Lab resource collection failed'}
    $report=[ordered]@{CollectedUtc=[DateTime]::UtcNow.ToString('o');SinceMinutes=$SinceMinutes;LogLines=$lines.Count;LogTailLimit=3000;Containers=@($api,$sql);Routes=$routes;Resources=$stats;Counts=(Get-LogSummary $lines)}
    $routes|Format-Table -AutoSize
    $report.Counts|Format-List
    $stats|Write-Host
    if($OutputDirectory){
        New-Item -ItemType Directory -Path $OutputDirectory -Force|Out-Null
        $file=Join-Path $OutputDirectory ('lab-stall-'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'.json')
        $report|ConvertTo-Json -Depth 6|Set-Content -LiteralPath $file -Encoding UTF8
        Write-Host "Report: $file"
    }
    Write-Host 'Diagnostic only. Reproduce the 75% stall first; zero counts do not prove gameplay is fixed.'
}finally{$client.Dispose();$handler.Dispose()}
