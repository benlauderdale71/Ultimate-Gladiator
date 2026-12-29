'use strict'
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict')
const folder=process.argv[2]
const {frames,hits}=require('./BuildExchangeReview.cjs').readFight(folder)
const html=fs.readFileSync(path.join(folder,'Sumo-Exchange.html'),'utf8')
const nodes=new Map()
class Element {
  children=[]
  append(item){this.children.push(item)}
  replaceChildren(...items){this.children=items}
  setAttribute(name,value){this[name]=value}
  removeAttribute(name){delete this[name]}
  getBoundingClientRect(){return {bottom:100}}
  matches(){return false}
}
let key,queued
const doc={
  getElementById(id){
    assert(html.includes('id="'+id+'"'))
    if(!nodes.has(id))nodes.set(id,new Element())
    return nodes.get(id)
  },
  addEventListener(name,fn){assert.equal(name,'keydown');key=fn},
  createElement(){return new Element()}
}
const src=html.split('<script>')[1].split('</script>')[0]
new Function('document','setTimeout','clearTimeout',src)(doc,fn=>{queued=fn;return 1},()=>{queued=null})
const get=doc.getElementById
function at(n){
  assert.equal(get('shot').src,'LongSumo.frames/'+String(n).padStart(4,'0')+'.jpg')
  assert.equal(get('rig').children.length,2)
  for(let i=0;i<2;i++)assert(get('rig').children[i].textContent.includes('Arm '+frames[n][i][0]+'%'))
}
at(0);get('prev').onclick();at(0)
get('next').onclick();at(1)
key({key:'ArrowLeft',target:get('shot'),preventDefault(){}});at(0)
const list=get('events').children
assert.equal(list.length,hits.length)
for(const [i,b] of list.entries()){
  b.onclick()
  at(hits[i].frame)
  assert(b.textContent.endsWith(hits[i].move))
}
get('scrub').oninput({target:{value:String(frames.length-1)}})
get('next').onclick()
at(frames.length-1)
get('shot').complete=true
get('play').onclick()
for(let n=1;n<frames.length;n++){at(n);queued()}
assert.equal(get('play').textContent,'Play')
get('shot').onerror()
assert.equal(get('message').hidden,false)
get('shot').onload()
assert.equal(get('message').hidden,true)
console.log('Review controls passed for '+frames.length+' frames and '+hits.length+' contact links')
