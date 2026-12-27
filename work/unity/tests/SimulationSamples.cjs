'use strict';
// Usage: node work/unity/tests/SimulationSamples.cjs first/matches.csv second/matches.csv detail/study.csv
// Reference data from CheckRosterBalance using seeds 111111 and 575757, plus
// -StudyPair 86,109 -Repetitions 500 -SeedBase 17189311. Run at repository root.
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path')
function rows(file,header){
 const [first,...lines]=fs.readFileSync(file,'utf8').replace(/^\uFEFF/,'').trim().split(/\r?\n/)
 assert.equal(first,header)
 return lines.map(s=>{const fields=s.split(',');assert.equal(fields.length,header.split(',').length)
  return fields.map(x=>{if(x==='True')return 1;assert.match(x,/^\d+$/);return Number(x)})})
}
function build(left,right,detail){
 assert.notEqual(fs.realpathSync(left),fs.realpathSync(right))
 const pools=[left,right].map(file=>{
  const list=rows(file,'First,Second,FirstWins,SecondWins,Draws,SingleDamage,MissingStart'),map=new Map()
  for(const [a,b,l,r,t] of list){
   const key=a+'/'+b
   assert(a>=1&&b<=114&&a<b&&!map.has(key)&&l+r+t===180,key)
   map.set(key,[a,b,l,r])
  }
  assert.equal(map.size,935);return map
 })
 const matches=[...pools[0]].map(([key,row])=>{assert(pools[1].has(key));return row.concat(pools[1].get(key).slice(2))})
 assert(matches.some(([a,b,l,r,x,y])=>x!==l||y!==r),'Duplicate seed pool')
 const fights=rows(detail,'First,Second,Distance,FirstSide,Seed,Winner,OpeningDamage,FirstRangedDamage,SecondRangedDamage,FirstMeleeDamage,SecondMeleeDamage,Hits,BothStarted')
 const seen=new Set()
 for(const [a,b,d,s,seed,w,opening,,,,,hits,both] of fights){
  assert(a===86&&b===109&&d<=2&&s<=1&&[0,a,b].includes(w)&&[a,b].includes(opening)&&both===1&&hits>0)
  const k=(seed-17189311)/19877,key=d+'/'+s+'/'+k
  assert(Number.isInteger(k)&&k>=0&&k<500&&!seen.has(key));seen.add(key)
 }
 assert.equal(seen.size,3000)
 const stats=group=>{
  const count=fn=>group.filter(fn).length
  const damage=i=>+(group.reduce((sum,r)=>sum+r[i],0)/group.length).toFixed(1)
  return {n:group.length,wins:[86,109].map(a=>count(r=>r[5]===a)),first:[86,109].map(a=>count(r=>r[6]===a)),
   converted:[86,109].map(a=>count(r=>r[5]===a&&r[6]===a)),melee:[damage(9),damage(10)],ranged:[damage(7),damage(8)]}
 }
 const special={overall:stats(fights),ranges:[0,1,2].map(d=>stats(fights.filter(r=>r[2]===d)))}
 return {matches,special}
}
if(require.main===module){
 const sample=build(...process.argv.slice(2))
 const filename=path.join(__dirname,'../SimulationSamples.json')
 fs.writeFileSync(filename,JSON.stringify(sample)+'\n')
 console.log(sample.matches.length+' paired samples',JSON.stringify(sample.special))
}
module.exports=build
