'use strict'
const assert=require('node:assert/strict')
const fs=require('node:fs'),vm=require('node:vm')
function control(){
 return {children:[],append(...objects){this.children.push(...objects)},setAttribute(k,v){this[k]=v},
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
console.log('All equipment and portrait views passed for the paired and single build modes.')
