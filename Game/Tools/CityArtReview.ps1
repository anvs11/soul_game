# Run in Windows PowerShell with a UTF-8 script loader or pwsh.
param(
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-f]{40}$')][string]$Revision,
    [Parameter(Mandatory)][ValidatePattern('^\d{8}-\d{6}-[a-f0-9]{8}$')][string]$BuildId,
    [ValidatePattern('^[\w-]+$')][string]$Play='v3-play',
    [ValidatePattern('^[\w-]+$')][string]$Edit='v3-edit',
    [ValidatePattern('^[\w-]+$')][string]$Output='v3-delivery'
)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$game=(Resolve-Path "$PSScriptRoot/..").Path
$base="$game/TestResults"
$destination="$base/$Output"
$build="$game/Builds/CityDeploy/Web/$BuildId"
$manifest=Get-Content "$build/build-report.json" -Raw -Encoding UTF8|ConvertFrom-Json
if($manifest.result -ne 'Succeeded' -or $manifest.errors -ne 0){throw 'Web build did not pass'}
$utf=[Text.UTF8Encoding]::new($false)
$view=Get-Content "$game/Tools/CityArtReview.html" -Raw -Encoding UTF8
foreach($id in $Play,$Edit){
    $xml=[xml](Get-Content -Raw -Encoding UTF8 "$base/$id/results.xml")
    if($xml.'test-run'.result -ne 'Passed' -or [int]$xml.'test-run'.passed -ne [int]$xml.'test-run'.total){throw "Check results $id"}
}
$export=New-Item -ItemType Directory -Path $destination
$artifacts=@(Get-ChildItem "$build/player" -File -Recurse|ForEach-Object {
    @{file=$_.FullName.Substring($build.Length+1).Replace('\','/');bytes=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}
})
if($artifacts.Count -lt 6){throw 'Missing Web files'}
$metadata=@{commit=$Revision;build=$BuildId;player=$artifacts;edit=$Edit;play=$Play}
function Find-CityFrame([string]$Source,[string]$Label){
    $item=@(Get-ChildItem "$base/$Source" -Recurse -Filter "$Label.png")
    if($item.Count -ne 1){throw "Missing or ambiguous $Source $Label"}
    $item[0].FullName
}
function Get-CityKey($Path,$Root){
    $pieces=$Path.Substring($Root.Length+1).Split('\')
    $pieces[0]+'/'+$pieces[1]+'/'+$pieces[2]+'/'+$pieces[-1]
}
$then=(Resolve-Path "$base/p7view/galleries").Path
$now=(Resolve-Path "$base/$Play/galleries").Path
$old=@{}
foreach($file in [IO.Directory]::EnumerateFiles($then,'*.png','AllDirectories')){
    $old[(Get-CityKey $file $then)]=$file
}
$all=@(foreach($file in [IO.Directory]::EnumerateFiles($now,'*.png','AllDirectories')){
    $path=[IO.Path]::ChangeExtension($file,'json')
    $row=[IO.File]::ReadAllText($path)|ConvertFrom-Json
    if($row.commit -ne $Revision){throw "Revision mismatch $path"}
    $key=Get-CityKey $file $now
    $t=$key.Split('/')[0]
    $live=$row.label -match '^(rear|crowd|stage-\d|item-\d|zone-\d|live-\d|jump|roll|motion|seq)-(\d{2,4})$'
    $n=if($live){[int]$Matches[2]}else{-1}
    $scenario=$row.scenario
    if($scenario -eq 'seq'){$scenario+='-'+$row.scaleVariant}
    $include=($t -match '^CityArt_Rear_0|^CityArt_MotionInStreetBattle|^CityEvolution_Equipment|^CityArt_Silhouettes|^CityPolish_(Roof|Giant)' -or
        ($t -match '^CityArt_(Giant|Police|Frost|Recluse)$' -and ($n -lt 44)) -or
        ($t -match '^CityArt_(Hands|Districts|EliteLive)' -and $n -lt 30))
    [PSCustomObject]@{t=$t;c=$scenario;live=$live;name=$row.label;ms=[long][Math]::Round($row.frameTime*1000);
        path=$file;meta=$path;previous=$old[$key];include=$include}
}) | Sort-Object t,c,ms,name
foreach($set in $all|Where-Object {$_.live}|Group-Object t,c){
    for($i=1;$i -lt $set.Count;$i++){
        if($set.Group[$i].ms -le $set.Group[$i-1].ms){throw "Frame order $($set.Name) $i"}
    }
}
if(!$all.Count){throw 'Missing frames'}
$wav=Get-ChildItem "$base/$Play/sound" -Recurse -Filter '*.wav'
if($wav.Count -lt 32){throw 'Missing audio samples'}
foreach($edition in 'HIGHLIGHTS','REVIEW'){
    $full=$edition -eq 'REVIEW'
    $zipName="CITY_ART_POLISH_V3_$edition"
    $dir="$destination/$edition"
    $zip="$base/$zipName.zip"
    if(Test-Path $zip){throw "Existing archive $zip"}
    foreach($part in 'frames','previous','before','after','history','sound','metadata'){
        [void](New-Item -ItemType Directory -Path "$dir/$part")
    }
    foreach($side in 'before','after'){
        $src=if($side -eq 'before'){'v3-officer-final'}else{$Play}
        foreach($file in Get-ChildItem "$base/$src/officer" -Recurse -File){
            if($file.Extension -in '.png','.csv'){[IO.File]::Copy($file.FullName,"$dir/$side/$($file.Name)")}
        }
        if((Import-Csv "$dir/$side/contact.csv").Count -ne 64){throw "Wrong number of grip rows $side"}
        foreach($pose in 'aim','idle','reload','shot'){
            foreach($i in 0..7){
                foreach($suffix in '','-4x','-points-1x','-points-4x'){
                    if(![IO.File]::Exists("$dir/$side/$pose-$i$suffix.png")){throw "Missing grip $side $pose $i $suffix"}
                }
            }
        }
    }
    [IO.File]::Copy((Find-CityFrame 'p7view/galleries/CityArt_Police' 'side-0'),"$dir/history/0.png")
    [IO.File]::Copy((Find-CityFrame 'v3-officer/galleries/CityArt_Police' 'side-0'),"$dir/history/1.png")
    [IO.File]::Copy("$base/officer-sketch/review/aim-0.png","$dir/history/2.png")
    [IO.File]::Copy("$dir/after/aim-0.png","$dir/history/3.png")
    foreach($file in $wav){[IO.File]::Copy($file.FullName,"$dir/sound/$($file.Name)")}
    [IO.File]::Copy("$($wav[0].Directory.FullName)/cache.txt","$dir/sound/cache.txt")
    [IO.File]::Copy("$base/$Edit/results.xml","$dir/EditMode.xml")
    [IO.File]::Copy("$base/$Play/results.xml","$dir/PlayMode.xml")
    [IO.File]::Copy("$build/build-report.json","$dir/build-report.json")
    [IO.File]::Copy("$game/Docs/CITY_ART_POLISH_V3_REPORT.md","$dir/CITY_ART_POLISH_V3_REPORT.md")
    [IO.File]::Copy("$game/Docs/Plans/CITY_ART_POLISH_V3.md","$dir/CITY_ART_POLISH_V3.md")
    [IO.File]::WriteAllText("$dir/revision.json",($metadata|ConvertTo-Json -Depth 6),$utf)
    if($full){Copy-Item -Recurse -LiteralPath "$base/$Play/metrics" -Destination "$dir/metrics"}
    $i=0
    $frames=@(foreach($f in $all){
        if(!$full -and !$f.include){continue}
        $i++
        $src="frames/$i.png"
        [IO.File]::Copy($f.path,"$dir/$src")
        $prior=$null
        if($f.previous){
            $prior="previous/$i.png"
            [IO.File]::Copy($f.previous,"$dir/$prior")
        }
        if($full){[IO.File]::Copy($f.meta,"$dir/metadata/$i.json")}
        @{name=$f.name;src=$src;t=$f.t;c=$f.c;live=$f.live;ms=$f.ms;old=$prior}
    })
    $data=@{frames=$frames;audio=@($wav.Name);title=$edition;rev=$Revision}
    $json=ConvertTo-Json -InputObject $data -Depth 6 -Compress
    [IO.File]::WriteAllText("$dir/index.html",$view.Replace('DATA_HERE',$json),$utf)
    [IO.Compression.ZipFile]::CreateFromDirectory($dir,$zip,[IO.Compression.CompressionLevel]::Fastest,$false)
    $out="$destination/verify-$edition"
    [IO.Compression.ZipFile]::ExtractToDirectory($zip,$out)
    $page=[IO.File]::ReadAllText("$out/index.html")
    $embedded=[regex]::Match($page,'const data=(.+), el=id=>').Groups[1].Value|ConvertFrom-Json
    if($embedded.frames.Count -ne $frames.Count){throw "Corrupt embedded data $edition"}
    $links=@(foreach($m in [regex]::Matches($page,'(?:src|href)="([^"#'' ]+)"')){$m.Groups[1].Value}
        foreach($f in $embedded.frames){$f.src;if($f.old){$f.old}}
        foreach($name in $embedded.audio){"sound/$name"}
        foreach($n in 0..3){"history/$n.png"}
        foreach($side in 'before','after'){
            foreach($png in Get-ChildItem "$dir/$side" -Filter '*.png'){"$side/$($png.Name)"}
        })
    foreach($link in $links){
        if(![IO.File]::Exists("$out/$link")){throw "Broken link $link"}
    }
    foreach($entry in [IO.Directory]::EnumerateFiles($out,'*','AllDirectories')){
        if($entry -match 'InitTestScene|\.unity$|\.log$'){throw "Unexpected file $entry"}
    }
    [PSCustomObject]@{edition=$edition;images=$frames.Count;paired=@($frames|Where-Object {$_.old}).Count;
        links=$links.Count;bytes=(Get-Item $zip).Length;sha256=(Get-FileHash $zip).Hash}
}
