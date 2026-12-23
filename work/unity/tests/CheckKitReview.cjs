'use strict'
const assert=require('node:assert/strict')
const fs=require('node:fs'),vm=require('node:vm')
function control(){
 return {style:{},children:[],append(...objects){this.children.push(...objects)},setAttribute(k,v){this[k]=v},
  add(){},replaceChildren(){this.children=[]},showModal(){this.open=true},close(){this.open=false}}
}
const kit=Array.from({length:20},(_,id)=>({title:String(id),shots:[0,1,2].map(view=>'new'+id+'-'+view)}))
const before={kit:kit.map(item=>item.shots.map(s=>s.replace('new','old'))),rifle:['a','b','c']}
const html=fs.readFileSync('work/unity/ReviewKit.html','utf8')
for(const prior of [null,before]){
 const script=html.split('<script>')[1].split('</script>')[0]
 const nodes={}
 const get=k=>nodes[k]??=control()
 vm.runInNewContext(script,{CAPTURES19:{kit,close:['x','y','z'],before:prior},
  document:{getElementById:get,createElement:control},Option:function(){},Image:function(){return control()}})
 const sources=()=>get('panels').children.map(f=>f.children[0].src)
 assert.deepEqual(sources(),prior?['c','z']:['x','y'])
 for(let id=0;id<20;id++){
  get('pick').onchange({target:{value:id}})
  assert.equal(get('name').textContent,String(id))
  const views=get('views').children
  assert.equal(views.length,(id===2?4:2)+(prior?id===2?2:1:0))
  for(const [j,button] of views.entries()){
    button.onclick()
    assert.ok(sources().every(Boolean))
    if(prior&&j<3)assert.deepEqual(sources(),[before.kit[id][j],kit[id].shots[j]])
    if(prior){
      const original=sources()
      get('compare').onclick()
      assert.ok(sources().every(Boolean))
      get('compare').onclick()
      if(j===0||j===2||j===5)assert.deepEqual(sources(),original)
    }
  }
 }
}
// HD pages carry three simultaneous time bases. A paired comparison
// must retain the selected warrior, the crop and the time within the pair.
{
 const nodes={},get=k=>nodes[k]??=control()
 const pairs=Array.from({length:10},(_,i)=>[2*i,2*i+1])
 const starts=kit.map((_,i)=>Math.floor(i/2)*1.8)
 const reel={pairs,starts,guards:'guard',steps:'steps',src:'attack',previous:'old',oldGuards:'oldGuard'}
 const movie=get('movie')
 Object.assign(movie,{pause(){this.paused=true},play(){this.paused=false},addEventListener(){}})
 for(const [i,item] of kit.entries())Object.assign(item,{wrist:[20+i,130,15+i,110],ready:[8,2,3,1,5]})
 vm.runInNewContext(html.split('<script>')[1].split('</script>')[0],{CAPTURES19:{kit,close:['x','y','z'],before,hd:true,reel},
  document:{getElementById:get,querySelector:control,createElement:control},Option:function(){},Image:function(){return control()}})
 assert.equal(movie.src,'attack')
 for(let i=0;i<20;i++){
  get('pick').onchange({target:{value:i}})
  assert.equal(get('wristNumbers').children[1].children[1].textContent,(15+i).toFixed(2)+' mm')
  assert.equal(get('armNumbers').children.length,4)
  for(const [type,len,hz] of [['attack',1.8,60],['guard',5,30],['steps',1.6,60]]){
   get('sequence').onchange({target:{value:type}})
   assert.equal(movie.src,type)
   get('watch').onclick()
   assert.equal(movie.currentTime,Math.floor(i/2)*len)
   for(const value of ['hands','cloth','full'])get('crop').onchange({target:{value}})
   const t=movie.currentTime
   get('tickNext').onclick()
   assert(Math.abs(movie.currentTime-t-1/hz)<.001)
   if(type!=='steps'){
    const at=movie.currentTime
    get('swap').onclick();assert.equal(movie.currentTime,at)
    assert.equal(movie.src,type==='guard'?'oldGuard':'old')
    get('swap').onclick()
    assert.equal(movie.src,type)
   }
  }
 }
}
console.log('All equipment and portrait views passed for the paired and single build modes.')
