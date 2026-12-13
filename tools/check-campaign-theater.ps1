param(
    [ValidateSet('Classic','Lab','Html5')][string]$Environment = 'Classic',
    [string]$OutputDirectory = 'D:\CityVilleBackups\Diagnostics'
)
$ErrorActionPreference = 'Stop'
$settings = @{
    Classic = @{ Path='D:\CityVille2012'; Compose=@() }
    Lab = @{ Path='D:\CityVille2012-Lab'; Compose=@('-p','cityville2012-lab','-f','compose.lab.yml') }
    Html5 = @{ Path='D:\CityVille2012-Html5'; Compose=@('-p','cityville2012-html5','-f','compose.html5.yml') }
}[$Environment]
$pattern = '(?i)governor|vampir|dracula|bella|liberty|theat[er]+|amphitheat|performance|concert|teatro|estatua|salvador'
$lines = New-Object 'System.Collections.Generic.List[string]'
function Add-Line([string]$Line) { $lines.Add($Line) }
function Read-SafeXml([string]$Path) {
    $options = New-Object System.Xml.XmlReaderSettings
    $options.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $options.XmlResolver = $null
    $options.MaxCharactersInDocument = 100000000
    $reader = [System.Xml.XmlReader]::Create($Path,$options)
    try {
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        $doc.Load($reader)
        return ,$doc
    } finally { $reader.Dispose() }
}
$temporary = Join-Path ([System.IO.Path]::GetTempPath()) ('cv-quest-audit-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temporary | Out-Null
Push-Location $settings.Path
try {
    $compose = $settings.Compose
    $api = @(docker compose @compose ps -q api)
    if ($LASTEXITCODE -ne 0 -or $api.Count -ne 1 -or !$api[0]) { throw 'Expected exactly one running API container.' }
    foreach ($file in @('questSettings.xml','gameSettings.xml')) {
        docker cp "$($api[0]):/app/wwwroot/$file" (Join-Path $temporary $file)
        if ($LASTEXITCODE -ne 0) { throw "Cannot copy $file from the API." }
    }
    Add-Line "Environment: $Environment"
    Add-Line ('Git: '+(git rev-parse HEAD))
    Add-Line 'Read-only metadata audit; no SQL, account identifiers, credentials or gameplay changes.'
    foreach ($file in @('questSettings.xml','gameSettings.xml')) {
        Add-Line ('SHA256 '+$file+': '+(Get-FileHash (Join-Path $temporary $file) -Algorithm SHA256).Hash)
    }
    $questDoc = Read-SafeXml (Join-Path $temporary 'questSettings.xml')
    $gameDoc = Read-SafeXml (Join-Path $temporary 'gameSettings.xml')
    $quests = @($questDoc.SelectNodes('/*/quest'))
    $items = @($gameDoc.SelectNodes('/*/items/item'))
    $questNames = @{}
    foreach ($q in $quests) { $name=$q.GetAttribute('name'); if($name){$questNames[$name]=$true} }
    $itemNames = @{}
    foreach ($i in $items) { $name=$i.GetAttribute('name'); if($name){$itemNames[$name]=$true} }
    $matched = @($quests | Where-Object { $_.OuterXml -match $pattern })
    Add-Line "QUESTS: $($quests.Count) total; $($matched.Count) matched."
    foreach ($q in $matched) {
        $attrs = @($q.Attributes | ForEach-Object { $_.Name+'='+$_.Value })
        Add-Line ('QUEST '+($attrs -join ' | '))
        foreach ($task in @($q.SelectNodes('./tasks/task'))) {
            Add-Line ('  TASK '+(@($task.Attributes | ForEach-Object { $_.Name+'='+$_.Value }) -join ' | '))
        }
        foreach ($s in @($q.SelectNodes('./sequels/sequel'))) {
            $name=$s.GetAttribute('name')
            Add-Line ("  SEQUEL $name defined="+$questNames.ContainsKey($name))
        }
        foreach ($r in @($q.SelectNodes('./resourceModifiers/questRewards|./init/function|./experiment'))) {
            Add-Line ('  '+$r.Name+' '+(@($r.Attributes | ForEach-Object { $_.Name+'='+$_.Value }) -join ' | '))
            foreach ($attribute in @('item','itemUnlock','itemName')) {
                $target=$r.GetAttribute($attribute)
                if ($target) { Add-Line ("    $attribute=$target item-defined="+$itemNames.ContainsKey($target)) }
            }
        }
    }
    $matchedItems = @($items | Where-Object { $_.GetAttribute('name') -match $pattern -or $_.GetAttribute('className') -match $pattern })
    Add-Line "ITEMS: $($items.Count) total; $($matchedItems.Count) matched."
    foreach ($i in $matchedItems) {
        Add-Line ('ITEM '+(@($i.Attributes | ForEach-Object { $_.Name+'='+$_.Value }) -join ' | '))
        foreach ($node in @($i.SelectNodes('./mechanics/*|./upgrade|./gates/gate|./growTime|./energyCost|./construction|./className|./commodityReq|./contract'))) {
            Add-Line ('  '+$node.OuterXml)
        }
    }
    New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
    $report = Join-Path $OutputDirectory ("CityVille-$Environment-quest-audit-"+(Get-Date -Format 'yyyyMMdd-HHmmss-fff')+'.txt')
    $lines | Set-Content -Path $report -Encoding UTF8
    Write-Host "Report: $report"
    Write-Host "Matched quests: $($matched.Count); matched items: $($matchedItems.Count)"
} finally {
    Pop-Location
    Remove-Item -LiteralPath $temporary -Recurse -Force
}
