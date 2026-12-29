'use strict'
// Use on the project's own generated review. Exercise every camera and row
// and compare the displayed JPEGs byte for byte with their source captures.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),vm=require('node:vm')
const [file,oldDir,newDir]=process.argv.slice(2)
const text=fs.readFileSync(file,'utf8')
const roster=JSON.parse(fs.readFileSync('Unity/Logs/MoveGuide.json','utf8'))
const elements={}
class Element{
  constructor(){
    this.selectedIndex=0
    this.options=[]
    this.clientWidth=960
    this.clientHeight=540
    this.classList={toggle:(name,on)=>{assert.equal(name,'zoom');this.clientWidth=on?1920:960;this.clientHeight=on?1080:540}}
    this.style={setProperty:(name,v)=>{this[name]=v}}
  }
  add(opt){this.options.push(opt)}
  setAttribute(k,v){this[k]=String(v)}
  getBoundingClientRect(){return {left:0,top:0,width:this.clientWidth,height:this.clientHeight}}
}
for(const [,id] of text.split('<script>')[0].matchAll(/\bid="(\w+)"/g))elements[id]=new Element()
const document={getElementById:id=>elements[id]}
vm.runInNewContext(text.split('<script>')[1].split('</script>')[0],{document,Option:class{constructor(label){this.text=label}}},{timeout:5000})
const {pick,prev,next,face,body,pair,stage,older,newer,split,divider,mix}=elements
assert.equal(pick.options.length,114)
prev.onclick()
assert.equal(pick.selectedIndex,113)
document.onkeydown({key:'ArrowRight'})
assert.equal(pick.selectedIndex,0)
for(const [button,view] of [[face,'FaceProofHD'],[body,'CastProofHD']]){
  button.onclick()
  assert.equal(button['aria-pressed'],'true')
  for(const {number,title} of roster){
    assert.equal(pick.selectedIndex,number-1)
    assert.equal(elements.title.textContent,title)
    for(const [id,dir] of [['left',oldDir],['right',newDir]]){
      const dest=path.resolve(path.dirname(file),elements[id].src)
      const original=path.join(dir,view,String(number).padStart(3,'0')+'.jpg')
      assert.ok(fs.readFileSync(dest).equals(fs.readFileSync(original)),original)
    }
    for(const id of ['fine','contrast','chroma'])assert.match(elements[id].textContent,/^[+-]\d+\.\d\d%$/)
    next.onclick()
  }
}
older.onclick()
assert.equal(pair['--mix'],'100%')
assert.equal(divider.hidden,true)
newer.onclick()
assert.equal(pair['--mix'],'0%')
split.onclick()
assert.equal(pair['--mix'],'50%')
assert.equal(divider.hidden,false)
mix.value='27'
mix.oninput()
assert.equal(pair['--mix'],'27%')
pair.onclick({clientX:480,clientY:270})
assert.equal(stage.scrollLeft,480)
assert.equal(stage.scrollTop,270)
elements.zoom.onclick()
assert.equal(stage.scrollLeft,0)
assert.equal(stage.scrollTop,0)
assert.equal(fs.readFileSync(file.replace(/\.html$/i,'.csv'),'utf8').trim().split(/\r?\n/).length,229)
if(elements.head){
  const bands=fs.readFileSync(file.replace(/\.html$/i,'-areas.csv'),'utf8').trim().split(/\r?\n/)
  assert.equal(bands.length,571)
  for(let i=0;i<114;i++){
    pick.selectedIndex=i
    face.onclick()
    for(const id of ['head','arms','belt','legs','feet']){
      const region=elements[id]
      assert.equal(region.textContent.match(/-?\d+\.\d+%/g).length,3)
      region.onclick()
      assert.equal(body['aria-pressed'],'true')
      assert.equal(stage.scrollLeft,480)
      assert(Number.isFinite(stage.scrollTop))
    }
    assert(stage.scrollTop>500)
  }
  console.log('Verified 570 area cards and full-body navigation.')
}
console.log('Verified 456 original HD image bindings, 228 measurements, zoom, split, keyboard and version toggles.')
