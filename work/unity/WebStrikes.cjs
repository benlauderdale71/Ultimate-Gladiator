'use strict'
// Convert the same motion residuals used by the Unity rig to the compact
// browser channels. These are retargeted trajectories in the fighter's space.
const fs=require('node:fs'),path=require('node:path')
const {windows}=require('./BakeBodyPerformance.cjs')
module.exports=function webStrikes(actions){
 const load=name=>fs.readFileSync(path.join(__dirname,'../../Unity/Assets/Resources/Desktop',name+'.bytes'))
 const body=load('BodyPerformance'),weapon=load('WeaponStudies')
 const takes={}
 for(let i=0;i<20;i++)for(let slot=0;slot<4;slot++){
  const source=windows[i][slot],study=!source
  const [clip,hit,limb]=source?source.split(' '):['study/'+i+'/'+slot,16,'R']
  const radius=study?16:limb==='G'||limb==='F'?65:clip.startsWith('02_0')?57:clip.startsWith('144_1')?59:44
  const [reach,rise,turn,guard]=actions[i][slot]
  const index=study?i:3*i+slot
  const rows=Array.from({length:33},(_,j)=>{
   const sample=c=>(study?weapon:body).readInt16LE(((33*index+j)*35+c)*2)
   const wave=Math.sin(j*Math.PI/32)**2
   const load=Math.sin(j*Math.PI/16)*wave
   const m=study?(slot===3?.22:.52):1
   const d=(c,k,lim)=>lim*Math.tanh(sample(c)*m*k/lim)
   const bow=study&&(i===4||i===17),rifle=study&&i===2&&slot===3
   const kick=limb==='G'||limb==='F'
   const key=slot===3?1:slot===2?.86:.57
   const arm=bow?-221:rifle?382:302+wave*(235+reach)
   const top=bow?408:rifle?365:kick?139:262+wave*(74+rise)
   const ax=bow?659:rifle?632:256+wave*(key*137+reach*.7)
   const lift=kick?Math.pow(wave,2):0
   return [d(0,.44,67),d(1,.49,74),d(2,.53,51),
    d(33,.67,434)+turn*load*6,d(34,.72,210),d(4,.93,196)-reach*wave,
    d(6,.32,118),d(8,.42,110),d(7,.39,120),d(5,.37,138),
    arm+d(9,.37,194),top+d(10,.39,186),d(11,.51,230)+turn*load*3,
    ax+d(15,.34,172),(bow?362:kick?156:283)+d(16,.28,144)+guard*wave,
    d(17,.46,209),d(12,.61,260),d(13,.61,230),d(14,.61,209),
    d(18,.61,260),d(19,.61,230),d(20,.61,209),d(27,.34,148),-910+d(28,.19,92),
    677*lift+d(21,.38,188),-902+1035*lift+d(22,.41,174),
    -98+d(23,.54,222),-79+d(26,.58,226),d(13,.96,412)+turn*load*13].map(Math.round)
  })
  takes['strike'+i+'_'+slot]={id:clip,label:(study?'Weapon study ':'CMU ')+clip,span:[+hit-radius,+hit,+hit+radius],fps:study?60:120,rows}
 }
 return takes
}
