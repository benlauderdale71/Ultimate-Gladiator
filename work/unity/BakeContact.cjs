'use strict'
// Run the actual Windows audio generator against an in-memory mono buffer.
// Include signed joint indices and locations for the optical-axis clearance solver.
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm')
const work=path.resolve(__dirname,'..'),out=path.resolve(work,'../Unity/Assets/Resources/Desktop')
const source=fs.readFileSync(path.join(work,'v10effects.js'),'utf8')
const pack=[],append=typed=>pack.push(Buffer.from(typed.buffer,typed.byteOffset,typed.byteLength))
const start=source.indexOf('const tau='),end=source.indexOf('const src=audio.createBufferSource()')
if(start<0||end<start)throw Error('Expected the v10 desktop sound generator')
const {signatures,render}=vm.runInNewContext(source.slice(start,end)+'return buf.getChannelData(0)};({signatures,render:soundAt})',{
 mute:false,sin:Math.sin,clamp:(x,a,b)=>Math.max(a,Math.min(x,b)),
 audio:{sampleRate:48000,createBuffer(ch,n){const data=new Float32Array(n);return {getChannelData:()=>data}}}
})
for(const name of ['steel','bronze','wood','cloth','swing','slice','bow','report','earth','wet','split']){
 const samples=render(name,640)
 if(!samples.every(Number.isFinite)||!samples.some(x=>Math.abs(x)>.01))throw Error('Invalid '+name)
 append(Int32Array.of(samples.length));append(Int16Array.from(samples,x=>Math.round(x*32767)))
}
for(let i=0;i<20;i++){
 const [hot,cold,len,arc,angle,tone]=signatures[i]
 append(Int32Array.of(parseInt(hot.slice(1),16),parseInt(cold.slice(1),16),len,tone))
 append(Float32Array.of(arc,angle))
 const {joints}=JSON.parse(fs.readFileSync(path.join(work,'heroes9',i+'.json')))
 const anchors=['Hips','Spine','Spine1','Spine2','Neck','Head',...['Left','Right'].flatMap(s=>['Arm','ForeArm','Hand','UpLeg','Leg','Foot'].map(x=>s+x))]
 for(const name of anchors){
  const j=joints.findIndex(b=>b[0]===name)
  if(j<0)throw Error('Missing '+name+' on '+i)
  append(Int32Array.of(j));append(Float32Array.from(joints[j].slice(1,4)))
 }
}
fs.writeFileSync(path.join(out,'Contact.bytes'),Buffer.concat(pack))
console.log('Rendered 11 cues at 48 kHz and 20 weapon profiles')
