# Read-only local probe. Never calls a gameplay transaction or opens SQL.
$ErrorActionPreference = 'Stop'
$baseUrl = 'http://localhost:5222'
function Get-LabResource([string]$Path) {
    try {
        $r = Invoke-WebRequest -UseBasicParsing -Uri ($baseUrl + $Path) -MaximumRedirection 0 -TimeoutSec 45 -ErrorAction Stop
        return [pscustomobject]@{ Path=$Path; Status=[int]$r.StatusCode; Type=[string]$r.Headers['Content-Type']; Asset=[string]$r.Headers['X-CityVille-Asset']; Body=$r.Content }
    } catch {
        $response = $_.Exception.Response
        $status = if ($null -ne $response) { [int]$response.StatusCode } else { 0 }
        return [pscustomobject]@{ Path=$Path; Status=$status; Type=''; Asset=''; Body=$null }
    }
}
function Read-Xml($body) {
    $xml = New-Object System.Xml.XmlDocument
    $xml.XmlResolver = $null
    $xml.PreserveWhitespace = $false
    $xml.LoadXml([string]$body)
    return ,$xml
}
$normal = Get-LabResource '/gameSettings.compat.xml'
$probe = Get-LabResource '/gameSettings.lab-wilderness.xml'
$resources = @($normal, $probe,
    (Get-LabResource '/assets/wilderness/WildernessData/WildernessClientData2.txt'),
    (Get-LabResource '/assets/market/promo/market2_promoPanel.summeradventure.jpg'),
    (Get-LabResource '/css/portal-theme.css'),
    (Get-LabResource '/js/portal-theme.js'))
$resources | Select-Object Path,Status,Type,Asset | Format-Table -AutoSize
if ($normal.Status -ne 200 -or $probe.Status -ne 200) {
    Write-Warning 'Probe XML is unavailable. Do not interpret a missing welcome as a failed probe.'
    exit 1
}
$original = Read-Xml $normal.Body
$experimental = Read-Xml $probe.Body
$xpath = "/*/guides/guide[@name='Intro' and @trigger='NewUser']/action[@name='WaitForWilderness' and @percent='50']"
$originalWait = @($original.SelectNodes($xpath))
$experimentalWait = @($experimental.SelectNodes($xpath))
Write-Host ("Intro waits: normal={0}, experiment={1}" -f $originalWait.Count,$experimentalWait.Count)
if ($originalWait.Count -ne 1 -or $experimentalWait.Count -ne 0) {
    Write-Warning 'Probe does not contain the expected single change.'
    exit 2
}
[void]$originalWait[0].ParentNode.RemoveChild($originalWait[0])
if ($original.OuterXml -cne $experimental.OuterXml) {
    Write-Warning 'Unexpected additional XML differences. Inspect before gameplay.'
    exit 3
}
Write-Host 'PASS: the experimental XML differs only by the native Intro wilderness wait.'
Write-Host 'This proves delivery of the probe, not that the Flash tutorial works.'
