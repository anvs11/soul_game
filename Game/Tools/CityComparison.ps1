# Build an offline viewer from CityVisualDiagnostics captures. Input folders are under Game/TestResults.
param([Parameter(Mandatory)][string]$Run,[Parameter(Mandatory)][string]$Test,
      [string]$Before='p7view',[string]$Output='compare.html')
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../TestResults").Path
foreach($part in $Run,$Test,$Before,$Output){if($part -notmatch '^[\w.-]+$' -or $part.Contains('..')){throw "Invalid segment $part"}}
$target="$root/$Run/$Output"
if(Test-Path $target){throw "Already exists $target"}
function Get-CityFrames([string]$Source){
    foreach($item in Get-ChildItem "$root/$Source/galleries/$Test" -Recurse -Filter *.png){
        $metadata=[IO.Path]::ChangeExtension($item.FullName,'.json')
        if(!(Test-Path $metadata)){throw "No metadata $metadata"}
        $data=Get-Content $metadata -Encoding utf8 -Raw | ConvertFrom-Json
        [pscustomobject]@{name=$item.BaseName;src='../'+$item.FullName.Substring($root.Length+1).Replace('\','/');time=$data.unscaledTime;clip=$data.scenario}
    }
}
$previous=@{}
foreach($old in Get-CityFrames $Before){$previous[$old.name]=$old.src}
$frames=@(Get-CityFrames $Run | Sort-Object clip,time,name | Select-Object *,@{n='old';e={$previous[$_.name]}})
if(!$frames.Count){throw 'Empty capture'}
$html=@'
<!doctype html><html lang="ru"><meta charset="utf-8"><title>CITY · TEST_NAME</title>
<style>body{background:#121923;color:#ecf0f3;font:16px system-ui;margin:2.5%}b{color:#ffca81}select,button{padding:.6em;border:1px solid #536478;color:inherit;background:#253241;border-radius:6px;cursor:pointer}main{display:flex;gap:12px}section{flex:1;min-width:0}img{width:100%;image-rendering:pixelated}input{width:100%}nav{display:flex;gap:.45em;flex-wrap:wrap;margin:1em 0}a{color:inherit}@media(max-width:750px){main{display:block}}</style>
<b>CITY　/　ART POLISH V3</b><h2>TEST_NAME</h2>
<nav><select id="clips"></select><button id="back">←</button><button id="play">Пуск</button><button id="next">→</button><select id="speed"><option value="1">1×</option><option value=".5">0,5×</option></select><button id="compare">До / после</button></nav>
<main><section id="prev"><p>До · BEFORE</p><a><img id="old" alt="Нет одноимённого кадра"></a></section><section><p>После · RUN_NAME</p><a><img id="now"></a></section></main>
<input type="range" min="0" value="0" id="pos"><output id="caption"></output>
<script>
const frames=FRAME_DATA, get=id=>document.getElementById(id);
let group=[],i=0,timer=0;
for(const name of new Set(frames.map(f=>f.clip)))get('clips').add(new Option(name,name));
function draw(){
 const f=group[i]; get('pos').value=i;
 for(const [id,path] of [['old',f.old],['now',f.src]]){
 const img=get(id); if(path){img.src=path;img.parentNode.href=path}else{img.removeAttribute('src');img.parentNode.removeAttribute('href')}}
 get('caption').textContent=f.name+' · '+(i+1)+' / '+group.length+' · '+(f.time-group[0].time).toFixed(3)+' с';
}
function pause(){clearTimeout(timer);timer=0;get('play').textContent='Пуск'}
function step(d){pause();i=(i+d+group.length)%group.length;draw()}
function tick(){
 get('play').textContent='Пауза';let j=(i+1)%group.length;
 let dt=j?(group[j].time-group[i].time)*1000:500;
 timer=setTimeout(()=>{i=j;draw();tick()},(dt>0?dt:250)/Number(get('speed').value))
}
get('clips').onchange=()=>{group=frames.filter(f=>f.clip===get('clips').value);get('pos').max=group.length-1;i=0;step(0)};
get('play').onclick=()=>timer?pause():tick();get('pos').oninput=e=>{i=Number(e.target.value);step(0)};
get('back').onclick=()=>step(-1);get('next').onclick=()=>step(1);
get('compare').onclick=()=>get('prev').hidden=!get('prev').hidden;
get('clips').onchange()
</script></html>
'@
$html=$html.Replace('TEST_NAME',$Test).Replace('BEFORE',$Before).Replace('RUN_NAME',$Run).Replace('FRAME_DATA',(ConvertTo-Json -InputObject $frames -Compress))
[IO.File]::WriteAllText($target,$html,[Text.UTF8Encoding]::new($false))
"$target · $($frames.Count) frames"
