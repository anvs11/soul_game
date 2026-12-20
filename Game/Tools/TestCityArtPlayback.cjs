// Run from the repository root, offline. Feed the exact player script its real recorded frame manifest.
const fs=require('node:fs'),vm=require('node:vm'),path=require('node:path'),assert=require('node:assert/strict');
const file=process.argv[2]||'Game/TestResults/playtest02-gallery/index.html';
const page=fs.readFileSync(file,'utf8'),js=page.match(/<script>([\s\S]*?)<\/script>/)[1];
const base=path.resolve(path.dirname(file),page.match(/<base href="([^"]+)"/)?.[1]||'.');
function harness(reduce) {
 const nodes=new Map();let seq=0,stamp=0,cb=null;
 function node(){return {value:'',options:[],add(o){this.options.push(o);if(this.options.length===1)this.value=o.value},
   append(){},replaceChildren(){this.options=[];this.value=''},removeAttribute(){},classList:{toggle(){}}};}
 const doc={hidden:false,getElementById(id){if(!nodes.has(id))nodes.set(id,node());return nodes.get(id)},createElement:node,addEventListener(){}};
 doc.getElementById('speed').value='1';
 const ctx=vm.createContext({document:doc,window:{matchMedia:()=>({matches:reduce})},Option:class{constructor(t,v){this.value=v}},
   Image:class{},performance:{now:()=>stamp},requestAnimationFrame:f=>{cb=f;return ++seq},cancelAnimationFrame:()=>{cb=null}});
 vm.runInContext(js,ctx); const ev=s=>vm.runInContext(s,ctx);
 const advance=ms=>{stamp+=ms;const f=cb;if(f)f(stamp)};
 return {doc,ev,advance};
}
const {doc,ev,advance}=harness(false);
assert.equal(doc.getElementById('test').value,'CityArt_Frost');assert.ok(ev('moving(group) && !!raf'));
const frames=ev("data.frames.filter(f=>f.t==='CityArt_Frost' && f.live).map(f=>f.src)");
for(const f of frames)assert.ok(fs.existsSync(path.resolve(base,f)),f);
const times=ev('group.map(f=>f.ms-group[0].ms)');
advance(times[2]+.01);assert.equal(ev('i'),2);
doc.getElementById('toggle').onclick();advance(400);assert.equal(ev('i'),2);
doc.getElementById('back').onclick();assert.equal(ev('i'),1);
doc.getElementById('next').onclick();assert.equal(ev('i'),2);
doc.getElementById('speed').value='.5';doc.getElementById('toggle').onclick();
advance((times[3]-times[2])*2-.1);assert.equal(ev('i'),2);advance(.2);assert.equal(ev('i'),3);
advance(times.at(-1)*2+300);assert.equal(ev('i'),0);assert.ok(ev('raf'));
const reduced=harness(true);assert.equal(reduced.ev('raf'),0);
console.log('PASS default timed Frost clip, all '+frames.length+' frames present, game timestamps, pause, step, half speed, loop, reduced motion.');
