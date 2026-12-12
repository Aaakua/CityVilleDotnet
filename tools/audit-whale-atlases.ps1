# Read-only local original-asset audit. Never copies, creates, mirrors or replaces game art.
param(
    [string[]]$AssetRoots=@('D:\CityVille2012\wwwroot','D:\CityVille2012-Lab\wwwroot','D:\CityVille2012-Html5\wwwroot'),
    [string[]]$ArchiveRoots=@(),
    [string]$OutputCsv,
    [switch]$SelfTest
)
$ErrorActionPreference='Stop'
function Read-BigEndian([byte[]]$Bytes,[int]$Offset){
    return ([long]$Bytes[$Offset]*16777216+[long]$Bytes[$Offset+1]*65536+[long]$Bytes[$Offset+2]*256+[long]$Bytes[$Offset+3])
}
function Get-AtlasHeader([byte[]]$Bytes,[int]$FrameWidth,[int]$FrameHeight,[int]$Frames){
    if($Bytes.Length -lt 33){return $null}
    if(($Bytes[0..7] -join ',') -ne '137,80,78,71,13,10,26,10' -or (Read-BigEndian $Bytes 8) -ne 13 -or [Text.Encoding]::ASCII.GetString($Bytes,12,4) -cne 'IHDR'){return $null}
    $w=Read-BigEndian $Bytes 16;$h=Read-BigEndian $Bytes 20
    if($w -lt 1 -or $h -lt 1 -or $w -gt 8192 -or $h -gt 8192 -or $w*$h -gt 33554432){return $null}
    $valid=($w%$FrameWidth -eq 0 -and $h%$FrameHeight -eq 0)
    $cells=if($valid){[long](($w/$FrameWidth)*($h/$FrameHeight))}else{0}
    [pscustomobject]@{Width=$w;Height=$h;Cells=$cells;GridCompatible=($valid -and $cells -ge $Frames)}
}
if($SelfTest){
    $b=[byte[]]::new(33);[byte[]]$sig=@(137,80,78,71,13,10,26,10,0,0,0,13,73,72,68,82)
    [Array]::Copy($sig,$b,$sig.Length)
    # 260x104 -> two 130x104 cells
    $b[18]=1;$b[19]=4;$b[23]=104
    $info=Get-AtlasHeader $b 130 104 2
    if(-not $info.GridCompatible -or $info.Cells -ne 2){throw 'Grid rejected'}
    if((Get-AtlasHeader $b 130 104 24).GridCompatible){throw 'Insufficient frames accepted'}
    if((Get-AtlasHeader $b 131 104 2).GridCompatible){throw 'Fractional grid accepted'}
    $b[0]=0;if($null -ne (Get-AtlasHeader $b 130 104 2)){throw 'Invalid PNG accepted'}
    if($null -ne (Get-AtlasHeader ([byte[]]@(1,2)) 130 104 2)){throw 'Truncated header accepted'}
    Write-Host 'PASS: PNG atlas header/grid preflight (not full PNG decoding)'
    exit 0
}
$specs=@(
    @{Folder='deco_whale_rescue_mama';Name='deco_whale_rescue_mama_trapped_anim_SW_24_130x104.png';W=130;H=104;N=24},
    @{Folder='deco_whale_rescue_mama';Name='deco_whale_rescue_mama_trapped_anim_SE_24_130x104.png';W=130;H=104;N=24},
    @{Folder='deco_whale_rescue_mama';Name='deco_whale_rescue_mama_sad_anim_SW_24_130x94.png';W=130;H=94;N=24},
    @{Folder='deco_whale_rescue_mama';Name='deco_whale_rescue_mama_sad_anim_SE__24_130x94.png';Alias='deco_whale_rescue_mama_sad_anim_SE_24_130x94.png';W=130;H=94;N=24},
    @{Folder='deco_whale_rescue_mama';Name='deco_whale_rescue_mama_happy_anim_SW_48_102x86.png';W=102;H=86;N=48},
    @{Folder='deco_whale_rescue_mama';Name='deco_whale_rescue_mama_happy_anim_SE_48_102x86.png';W=102;H=86;N=48},
    @{Folder='deco_whale_rescue_baby';Name='deco_wahle_rescue_baby_happy_SW_30_68x48.png';W=68;H=48;N=30},
    @{Folder='deco_whale_rescue_baby';Name='deco_wahle_rescue_baby_happy_SE_30_68x48.png';W=68;H=48;N=30},
    @{Folder='deco_killerwhale';Name='deco_killerwhale_anim_SW_92x110.png';W=92;H=110;N=1},
    @{Folder='deco_killerwhale';Name='deco_killerwhale_anim_SE_92x110.png';W=92;H=110;N=1}
)
function Measure-Atlas([string]$Root,[hashtable]$Spec,[string]$Path,[string]$Match){
    $row=[ordered]@{Root=$Root;Requested=$Spec.Name;Match=$Match;Path=$Path;Bytes=0;Width=$null;Height=$null;Cells=$null;Status='missing';SHA256=$null}
    if(Test-Path -LiteralPath $Path -PathType Leaf){
        try{
            $file=Get-Item -LiteralPath $Path
            $row.Bytes=$file.Length
            if($file.Length -lt 33 -or $file.Length -gt 33554432){$row.Status='size-rejected';return [pscustomobject]$row}
            $buffer=[byte[]]::new(33)
            $stream=[IO.File]::OpenRead($file.FullName)
            try{
                $read=0
                while($read -lt $buffer.Length){
                    $n=$stream.Read($buffer,$read,$buffer.Length-$read)
                    if($n -eq 0){break};$read+=$n
                }
            }finally{$stream.Dispose()}
            $info=if($read -eq 33){Get-AtlasHeader $buffer $Spec.W $Spec.H $Spec.N}else{$null}
            if($null -eq $info){$row.Status='invalid-header';return [pscustomobject]$row}
            $row.Width=$info.Width;$row.Height=$info.Height;$row.Cells=$info.Cells
            $row.Status=if($info.GridCompatible){'grid-candidate'}else{'grid-incompatible'}
            $row.SHA256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
        }catch{$row.Status='unreadable'}
    }
    [pscustomobject]$row
}
$rows=@(foreach($root in $AssetRoots){
    foreach($spec in $specs){
        $base=Join-Path $root ('assets\decorations\'+$spec.Folder)
        Measure-Atlas $root $spec (Join-Path $base $spec.Name) 'exact'
        if($spec.Alias -and (Test-Path -LiteralPath (Join-Path $base $spec.Alias) -PathType Leaf)){
            Measure-Atlas $root $spec (Join-Path $base $spec.Alias) 'spelling-candidate'
        }
    }
})
foreach($root in $ArchiveRoots){
    if(-not (Test-Path -LiteralPath $root -PathType Container)){Write-Warning "Archive directory not found: $root";continue}
    $names=@{};foreach($spec in $specs){$names[$spec.Name]=$spec;if($spec.Alias){$names[$spec.Alias]=$spec}}
    foreach($file in (Get-ChildItem -LiteralPath $root -Recurse -File -Filter '*.png' -ErrorAction SilentlyContinue)){
        if($names.ContainsKey($file.Name)){
            $spec=$names[$file.Name];$match=if($file.Name -ieq $spec.Name){'archive-name-candidate'}else{'spelling-candidate'}
            $rows+=Measure-Atlas $root $spec $file.FullName $match
        }
    }
}
$rows|Select-Object Requested,Match,Width,Height,Cells,Status|Format-Table -AutoSize
if($OutputCsv){$rows|Export-Csv -LiteralPath $OutputCsv -NoTypeInformation -Encoding UTF8}
Write-Host 'Grid candidates are not authenticated originals. Verify full PNG decode, visual state, orientation, frame order and anchors before any installation.'
Write-Host 'Orca frame count is not established: its grid check is a lower bound only. No game files were changed.'
