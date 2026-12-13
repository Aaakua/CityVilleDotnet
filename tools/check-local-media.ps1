param(
    [ValidateSet('Classic','Lab','Html5')][string]$Environment='Classic',
    [string]$AssetPath,
    [switch]$SelfTest
)
$ErrorActionPreference='Stop'
function Test-MediaPath([string]$Path) {
    if (!$Path -or $Path.Length -gt 512 -or $Path -notmatch '^/assets/[A-Za-z0-9_./ -]+\.(flv|f4v|mp4|m4v|webm|mov|ogv|swf|png)$') { return $false }
    return !(@($Path.Split('/') | Where-Object { $_ -eq '..' -or $_ -eq '.' }).Count) -and !$Path.Contains('//')
}
function Get-PngGeometry([byte[]]$Bytes,[int]$Length) {
    if ($Length -lt 33 -or $Bytes.Length -lt 33) { return $null }
    $signature = [byte[]]@(137,80,78,71,13,10,26,10,0,0,0,13,73,72,68,82)
    for ($i=0; $i -lt $signature.Length; $i++) {
        if ($Bytes[$i] -ne $signature[$i]) { return $null }
    }
    $w = [long]$Bytes[16]*16777216 + [long]$Bytes[17]*65536 + [long]$Bytes[18]*256 + $Bytes[19]
    $h = [long]$Bytes[20]*16777216 + [long]$Bytes[21]*65536 + [long]$Bytes[22]*256 + $Bytes[23]
    if ($w -le 0 -or $h -le 0 -or $w -gt 2147483647 -or $h -gt 2147483647) { return $null }
    return [PSCustomObject]@{ Width=$w; Height=$h }
}
if ($SelfTest) {
    foreach ($path in @('/assets/news/Clip.FLV','/assets/cut scenes/clip.mp4','/assets/movie.swf','/assets/buildings/house.png')) {
        if (!(Test-MediaPath $path)) { throw "Rejected valid path: $path" }
    }
    foreach ($path in @('/assets/../movie.flv','/assets//movie.flv','/assets/%2e%2e/clip.flv','https://example.invalid/assets/clip.flv','/assets/clip.flv?token=x','/assets/clip.exe','/assets/./clip.mp4','')) {
        if (Test-MediaPath $path) { throw "Accepted invalid path: $path" }
    }
    $png = New-Object byte[] 33
    [byte[]]$prefix = @(137,80,78,71,13,10,26,10,0,0,0,13,73,72,68,82,0,0,1,254,0,0,1,214)
    [Array]::Copy($prefix,$png,$prefix.Length)
    $geometry=Get-PngGeometry $png 33
    if ($geometry.Width -ne 510 -or $geometry.Height -ne 470) { throw 'PNG geometry parsing failed.' }
    if ($null -ne (Get-PngGeometry $png 16)) { throw 'Accepted short header.' }
    $png[0]=0
    if ($null -ne (Get-PngGeometry $png 33)) { throw 'Accepted non-PNG header.' }
    Write-Host 'Media audit path and PNG geometry self-test passed.'
    return
}
$settings=@{
    Classic=@{Path='D:\CityVille2012';Compose=@();Port=5221}
    Lab=@{Path='D:\CityVille2012-Lab';Compose=@('-p','cityville2012-lab','-f','compose.lab.yml');Port=5222}
    Html5=@{Path='D:\CityVille2012-Html5';Compose=@('-p','cityville2012-html5','-f','compose.html5.yml');Port=5223}
}[$Environment]
if ($AssetPath -and !(Test-MediaPath $AssetPath)) { throw 'Use a local /assets/... video, SWF or PNG path without query strings.' }
Push-Location $settings.Path
try {
    $compose=$settings.Compose
    $api=@(docker compose @compose ps -q api)
    if ($LASTEXITCODE -ne 0 -or $api.Count -ne 1 -or !$api[0]) { throw 'Expected one running API.' }
    Write-Host "Environment: $Environment"
    git log -1 --oneline
    Write-Host '=== Local media archive ==='
    $media=@(docker exec $api[0] find /app/wwwroot/assets -type f '(' -iname '*.flv' -o -iname '*.f4v' -o -iname '*.mp4' -o -iname '*.m4v' -o -iname '*.webm' -o -iname '*.mov' -o -iname '*.ogv' ')' -printf '%s %p\n')
    if ($LASTEXITCODE -ne 0) { throw 'Cannot enumerate local media.' }
    Write-Host "Video files found: $($media.Count)"
    $media | Sort-Object
    Write-Host '=== Possible campaign / theater SWFs ==='
    docker exec $api[0] find /app/wwwroot/assets -type f -iname '*.swf' |
        Where-Object { $_ -match 'governor|krunsch|news|vampir|theat|cinema|concert|liberty|campaign|election' }
    if (!$AssetPath) { return }
    $headerLength = if ($AssetPath -match '\.png
    Add-Type -AssemblyName System.Net.Http
    $handler=New-Object System.Net.Http.HttpClientHandler
    $handler.AllowAutoRedirect=$false
    $handler.UseProxy=$false
    $handler.UseCookies=$false
    $client=New-Object System.Net.Http.HttpClient($handler)
    $client.Timeout=[TimeSpan]::FromSeconds(15)
    try {
        $url=[uri]("http://127.0.0.1:"+$settings.Port+$AssetPath)
        foreach ($method in @('HEAD','GET')) {
            $request=New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::new($method),$url)
            if ($method -eq 'GET') { $request.Headers.Range=[System.Net.Http.Headers.RangeHeaderValue]::new(0,($headerLength-1)) }
            try {
                $response=$client.SendAsync($request,[System.Net.Http.HttpCompletionOption]::ResponseHeadersRead).GetAwaiter().GetResult()
                try {
                    Write-Host "$method status: $([int]$response.StatusCode)"
                    Write-Host "Content-Type: $($response.Content.Headers.ContentType)"
                    Write-Host "Content-Length: $($response.Content.Headers.ContentLength)"
                    Write-Host "Content-Range: $($response.Content.Headers.ContentRange)"
                    Write-Host "Accept-Ranges: $($response.Headers.AcceptRanges -join ',')"
                    if ($response.Headers.Contains('X-CityVille-Asset')) { Write-Host "Provenance: $($response.Headers.GetValues('X-CityVille-Asset') -join ',')" }
                    if ($method -eq 'GET' -and $response.IsSuccessStatusCode) {
                        $stream=$response.Content.ReadAsStreamAsync().GetAwaiter().GetResult()
                        try {
                            $buffer=New-Object byte[] $headerLength
                            $read=0
                            while ($read -lt $headerLength) { $n=$stream.Read($buffer,$read,$headerLength-$read); if ($n -eq 0) { break }; $read+=$n }
                            Write-Host "First bytes: $([BitConverter]::ToString($buffer,0,$read))"
                            if ($AssetPath -match '\.png
                        } finally { $stream.Dispose() }
                    }
                } finally { $response.Dispose() }
            } finally { $request.Dispose() }
        }
    } finally { $client.Dispose();$handler.Dispose() }
} finally { Pop-Location }
) { 33 } else { 16 }
    Add-Type -AssemblyName System.Net.Http
    $handler=New-Object System.Net.Http.HttpClientHandler
    $handler.AllowAutoRedirect=$false
    $handler.UseProxy=$false
    $handler.UseCookies=$false
    $client=New-Object System.Net.Http.HttpClient($handler)
    $client.Timeout=[TimeSpan]::FromSeconds(15)
    try {
        $url=[uri]("http://127.0.0.1:"+$settings.Port+$AssetPath)
        foreach ($method in @('HEAD','GET')) {
            $request=New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::new($method),$url)
            if ($method -eq 'GET') { $request.Headers.Range=[System.Net.Http.Headers.RangeHeaderValue]::new(0,15) }
            try {
                $response=$client.SendAsync($request,[System.Net.Http.HttpCompletionOption]::ResponseHeadersRead).GetAwaiter().GetResult()
                try {
                    Write-Host "$method status: $([int]$response.StatusCode)"
                    Write-Host "Content-Type: $($response.Content.Headers.ContentType)"
                    Write-Host "Content-Length: $($response.Content.Headers.ContentLength)"
                    Write-Host "Content-Range: $($response.Content.Headers.ContentRange)"
                    Write-Host "Accept-Ranges: $($response.Headers.AcceptRanges -join ',')"
                    if ($response.Headers.Contains('X-CityVille-Asset')) { Write-Host "Provenance: $($response.Headers.GetValues('X-CityVille-Asset') -join ',')" }
                    if ($method -eq 'GET' -and $response.IsSuccessStatusCode) {
                        $stream=$response.Content.ReadAsStreamAsync().GetAwaiter().GetResult()
                        try {
                            $buffer=New-Object byte[] 16
                            $read=0
                            while ($read -lt 16) { $n=$stream.Read($buffer,$read,16-$read); if ($n -eq 0) { break }; $read+=$n }
                            Write-Host "First bytes: $([BitConverter]::ToString($buffer,0,$read))"
                        } finally { $stream.Dispose() }
                    }
                } finally { $response.Dispose() }
            } finally { $request.Dispose() }
        }
    } finally { $client.Dispose();$handler.Dispose() }
} finally { Pop-Location }
) {
                                $geometry=Get-PngGeometry $buffer $read
                                if ($geometry) { Write-Host "PNG dimensions: $($geometry.Width) x $($geometry.Height)" }
                                else { Write-Host 'Invalid or incomplete PNG header.' }
                            }
                        } finally { $stream.Dispose() }
                    }
                } finally { $response.Dispose() }
            } finally { $request.Dispose() }
        }
    } finally { $client.Dispose();$handler.Dispose() }
} finally { Pop-Location }
) { 33 } else { 16 }
    Add-Type -AssemblyName System.Net.Http
    $handler=New-Object System.Net.Http.HttpClientHandler
    $handler.AllowAutoRedirect=$false
    $handler.UseProxy=$false
    $handler.UseCookies=$false
    $client=New-Object System.Net.Http.HttpClient($handler)
    $client.Timeout=[TimeSpan]::FromSeconds(15)
    try {
        $url=[uri]("http://127.0.0.1:"+$settings.Port+$AssetPath)
        foreach ($method in @('HEAD','GET')) {
            $request=New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::new($method),$url)
            if ($method -eq 'GET') { $request.Headers.Range=[System.Net.Http.Headers.RangeHeaderValue]::new(0,15) }
            try {
                $response=$client.SendAsync($request,[System.Net.Http.HttpCompletionOption]::ResponseHeadersRead).GetAwaiter().GetResult()
                try {
                    Write-Host "$method status: $([int]$response.StatusCode)"
                    Write-Host "Content-Type: $($response.Content.Headers.ContentType)"
                    Write-Host "Content-Length: $($response.Content.Headers.ContentLength)"
                    Write-Host "Content-Range: $($response.Content.Headers.ContentRange)"
                    Write-Host "Accept-Ranges: $($response.Headers.AcceptRanges -join ',')"
                    if ($response.Headers.Contains('X-CityVille-Asset')) { Write-Host "Provenance: $($response.Headers.GetValues('X-CityVille-Asset') -join ',')" }
                    if ($method -eq 'GET' -and $response.IsSuccessStatusCode) {
                        $stream=$response.Content.ReadAsStreamAsync().GetAwaiter().GetResult()
                        try {
                            $buffer=New-Object byte[] 16
                            $read=0
                            while ($read -lt 16) { $n=$stream.Read($buffer,$read,16-$read); if ($n -eq 0) { break }; $read+=$n }
                            Write-Host "First bytes: $([BitConverter]::ToString($buffer,0,$read))"
                        } finally { $stream.Dispose() }
                    }
                } finally { $response.Dispose() }
            } finally { $request.Dispose() }
        }
    } finally { $client.Dispose();$handler.Dispose() }
} finally { Pop-Location }
