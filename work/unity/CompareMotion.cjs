'use strict'
// Run from the repository root with a directory containing the previous
// Portrait-N.jpg and Profile-N-*.jpg files and the corresponding Editor.log from Verify.
const assert=require('assert/strict')
const fs=require('node:fs'),path=require('node:path')
const dir='Unity/Logs/',roster=require('../../Unity/Assets/Resources/Roster.json').fighters
const baseline=process.argv[2]
if(!baseline)throw Error('Pass the folder containing the earlier log and portraits')
function take(file){
 const text=fs.readFileSync(file,'utf8').split('GLADIATORS_VERIFY_START').pop()
 if(!text.includes('GLADIATORS_VERIFY_COMPLETE errors=0'))throw Error('Incomplete verification in '+file)
 return [...text.matchAll(/^MOTION (\d+) headDelta=([\d.]+) slide=([\d.]+) travel=([\d.]+) planted=(\d+)/gm)].slice(-20).map(m=>m.slice(1).map(Number))
}
const base=take(path.join(baseline,'Editor.log')),after=take(path.join(dir,'Editor.log'))
if(after.length!==20||base.length!==20||after.some((r,i)=>r[0]!==i||base[i][0]!==i))throw Error('Missing samples')
const average=(rows,j)=>rows.reduce((s,r)=>s+r[j],0)/rows.length
for(let j=1;j<=4;j++){
const a=average(base,j),b=average(after,j)
console.log(j,a,b,(b/a-1)*100,base.filter((r,i)=>r[j]>after[i][j]).length)}
let csv='Warrior,Prior head second difference RMS (mm),New head second difference RMS (mm),Prior mean low foot travel (mm),New mean low foot travel (mm),Prior weapon tip path (m),New weapon tip path (m),Prior low foot pairs,New low foot pairs\n'
for(let i=0;i<20;i++)csv+=[roster[i].title,...[1,2,3,4].flatMap(j=>[base[i][j],after[i][j]])].join(',')+'\n'
fs.writeFileSync(dir+'Motion-Checks.csv',csv)
console.log('groom guides',(fs.statSync('Unity/Assets/Resources/Desktop/Groom.bytes').size-88)/12)
const rows=fs.readFileSync(dir+'Motion-Checks.csv','utf8').trim().split(/\r?\n/).slice(1)
const uri=n=>{const b=fs.readFileSync(n+'.jpg');if(b[0]!=255||b[1]!=216)throw Error(n);return 'data:image/jpeg;base64,'+b.toString('base64')}
const run=fs.readFileSync(dir+'Editor.log','utf8').split('GLADIATORS_VERIFY_START').pop()
const topology=[...run.matchAll(/^SURFACE (\d+) extra=(\d+) source=(\d+) drawn=(\d+) facial=(\d+) closed=(\d+)/gm)]
const history=fs.readFileSync(path.join(baseline,'Editor.log'),'utf8').split('GLADIATORS_VERIFY_START').pop()
const shell=[...run.matchAll(/^SHELL (\d+) projected=(\d+) core=(\d+)/gm)]
const guard=[...run.matchAll(/^GUARD (\d+) motion=([\d.]+)/gm)]
const projected=[...run.matchAll(/^PROJECTION (\d+) risks=(\d+) remaining=(\d+)/gm)]
assert(projected.every(row=>+row[3]===0))
const studies=[...run.matchAll(/^STUDY (\d+) motion=([\d.]+)/gm)]
for(const list of [shell,guard,studies,projected])assert.deepEqual(list.map(m=>+m[1]),roster.map(f=>f.id))
const previousRoutes=[...history.matchAll(/^ROUTE (\d+) (\w+) hits=(\d+) finish=(\d+) peak=([\d.]+)/gm)]
const routes=[...run.matchAll(/^ROUTE (\d+) (\w+) hits=(\d+) finish=(\d+) peak=([\d.]+)/gm)]
if(topology.length!==20||routes.length!==40||previousRoutes.length!==40)throw Error('Missing surface or combo checks')
function model(id){
 const blob=fs.readFileSync(dir+'Shell-'+id+'.bin'),n=blob.readUInt32LE(0)
 const data=blob.subarray(4)
 assert.equal(data.length,15*n+12*Number(topology[id][4]))
 for(let j=15*n;j<data.length;j+=4)assert(data.readUInt32LE(j)<n)
 let max=0,fit=0
 for(let i=0;i<n;i++){
  const k=n*9+i*3,d=Math.hypot(data.readInt8(k),data.readInt8(k+1),data.readInt8(k+2))/8
  if(d>0)fit++
  max=Math.max(max,d)
 }
 assert(fit>100&&Number.isFinite(max))
 return {fit,n,max,geometry:data.toString('base64')}
}
const entries=roster.map(({id,title,combos})=>{
 const [name,...nums]=rows[id].split(',')
 if(name!==title||nums.length!==8||nums.some(v=>!Number.isFinite(+v)))throw Error(name)
 const mesh=topology[id].slice(1).map(Number)
 if(mesh[0]!==id||mesh[3]<=mesh[2])throw Error('Surface '+id)
 const moves=combos.map(({name,keys},j)=>{
  const row=routes[id*2+j],old=previousRoutes[id*2+j]
  if(old.slice(1,5).join()!==row.slice(1,5).join())throw Error('Changed route '+keys)
  if(+row[1]!==id||row[2]!==keys||+row[3]!==keys.length||row[4]!=='1')throw Error('Route '+keys)
  return name+'  /  '+keys.toUpperCase().split('').join(' ')
 })
 const earlier=[-1,1].map(side=>uri(path.join(baseline,'Profile-'+id+'-'+side)))
 const peaks=combos.flatMap((_,j)=>[previousRoutes,routes].map(list=>+list[id*2+j][5]))
 return {...model(id),projected:+shell[id][2],core:+shell[id][3],title,mesh,moves,earlier,peaks,angles:[-1,1].map(side=>uri(dir+'Profile-'+id+'-'+side)),metrics:nums.map(Number),prior:uri(path.join(baseline,'Portrait-'+id)),current:uri(dir+'Portrait-'+id)}
})
const peak=list=>list.map(row=>+row[5])
const oldPeak=peak(previousRoutes),newPeak=peak(routes)
console.log('Peak head step, 40 routes. Prior / new means',average(oldPeak.map(v=>[v]),0),average(newPeak.map(v=>[v]),0),'max',Math.max(...oldPeak),Math.max(...newPeak),'lower',newPeak.filter((v,i)=>v<oldPeak[i]).length)
const rowsByFighter=['Warrior,Source triangles,Refined triangles,Bind points moved by shell and face projection,Maximum displacement (mm),Added vertices,Facial vertices,Closed loops,First route,First hits,First peak head step (mm),Second route,Second hits,Second peak head step (mm),Additional scan projections,Full strength samples,Guard activity,Weapon study activity,Initial projection risks,Remaining projection risks']
for(let i=0;i<20;i++){
 const {mesh,title}=entries[i]
 rowsByFighter.push([title,mesh[2],mesh[3],entries[i].fit,entries[i].max.toFixed(3),mesh[1],mesh[4],mesh[5],...[routes[2*i],routes[2*i+1]].flatMap(m=>[m[2],m[3],m[5]]),entries[i].projected,entries[i].core,guard[i][2],studies[i][2],projected[i][2],projected[i][3]].join(','))
}
fs.writeFileSync(dir+'Mesh-Checks.csv',rowsByFighter.join('\n')+'\n')
const html=fs.readFileSync('work/unity/WarriorReview.html','utf8').replace('DATA14',JSON.stringify(entries));
const script=html.split('<script>')[1].split('</script>')[0]
const elements={},document={getElementById(k){return elements[k]??={add(){},style:{setProperty(k,v){this[k]=v}},getBoundingClientRect(){return {left:10,width:100}}}}}
require('vm').runInNewContext(script,{document,Option:function(){}})
assert.equal(elements.name.textContent,roster[1].title)
assert.equal(elements.leftView.src,entries[1].angles[0]);assert.equal(elements.rightView.src,entries[1].angles[1])
assert.equal(elements.current.src,entries[1].angles[0]);elements.view2.onclick()
for(let i=0;i<20;i++){elements.next.onclick();let e=entries[(i+2)%20];assert.equal(elements.prior.src,e.prior);assert.equal(elements.current.src,e.current);assert.equal(elements.name.textContent,e.title)
 for(let side=0;side<2;side++){
  elements['view'+side].onclick()
  assert.equal(elements.prior.src,e.earlier[side]);assert.equal(elements.current.src,e.angles[side])
 }
 elements.view2.onclick()
 assert.equal(elements.current.src,e.current)
}
elements.prev.onclick();assert.equal(elements.name.textContent,roster[0].title)
elements.pick.value='18';elements.pick.onchange();assert.equal(elements.name.textContent,roster[18].title)
elements.split.value='70';elements.split.oninput();assert.equal(elements.stage.style['--p'],'70%')
console.log('Viewer tested for',entries.length,'fighters',html.length,'bytes')
fs.writeFileSync(dir+'BodyFit-Review.html',html)
