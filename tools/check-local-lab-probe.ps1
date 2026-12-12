# Read-only local probe. Never calls a gameplay transaction or opens SQL.
param([switch]$SelfTest)
$ErrorActionPreference = 'Stop'
$baseUrl = 'http://localhost:5222'
function Get-LabResource([string]$Path) {
    try {
        $r = Invoke-WebRequest -UseBasicParsing -Uri ($baseUrl + $Path) -MaximumRedirection 0 -TimeoutSec 45 -ErrorAction Stop
        return [pscustomobject]@{ Path=$Path; Status=[int]$r.StatusCode; Type=[string]$r.Headers['Content-Type']; Asset=[string]$r.Headers['X-CityVille-Asset']; Body=$r.RawContentStream }
    } catch {
        $response = $_.Exception.Response
        $status = if ($null -ne $response) { [int]$response.StatusCode } else { 0 }
        return [pscustomobject]@{ Path=$Path; Status=$status; Type=''; Asset=''; Body=$null }
    }
}
function Read-Xml([System.IO.Stream]$body) {
    if ($null -eq $body -or -not $body.CanRead) { throw 'Missing readable XML response stream' }
    if ($body.CanSeek) { $body.Position = 0 }
    $xml = New-Object System.Xml.XmlDocument
    $xml.XmlResolver = $null
    $xml.PreserveWhitespace = $false
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($body, $settings)
    try { $xml.Load($reader) } finally { $reader.Dispose() }
    return ,$xml
}
if ($SelfTest) {
    $text = '<settings><guides><guide name="Intro" trigger="NewUser"><action name="WaitForWilderness" percent="50"/></guide></guides></settings>'
    foreach ($encoding in @([System.Text.Encoding]::UTF8, [System.Text.Encoding]::Unicode, [System.Text.Encoding]::ASCII)) {
        $bytes = [byte[]]($encoding.GetPreamble() + $encoding.GetBytes($text))
        $stream = [System.IO.MemoryStream]::new($bytes)
        try {
            $stream.Position = $stream.Length
            $doc = Read-Xml $stream
            if ($doc.DocumentElement.Name -cne 'settings' -or $doc.SelectNodes('//action').Count -ne 1) { throw 'XML stream decoding failed' }
        } finally { $stream.Dispose() }
    }
    Write-Host 'PASS: raw XML streams with UTF-8 BOM, UTF-16 BOM and ASCII.'
    exit 0
}
$normal = Get-LabResource '/gameSettings.compat.xml'
$probe = Get-LabResource '/gameSettings.lab-wilderness.xml'
$resources = @($normal, $probe,
    (Get-LabResource '/assets/wilderness/WildernessData/WildernessClientData2.txt'),
    (Get-LabResource '/assets/market/promo/market2_promoPanel.summeradventure.jpg'),
    (Get-LabResource '/assets/market/promo/market2_promoPanel.deco_builder_gold.jpg'),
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
