// Exercise the offline viewer with deterministic layout sizes and no browser.
const fs=require('node:fs'), vm=require('node:vm'), assert=require('node:assert/strict'), path=require('node:path');
const base=process.argv[2]||'Unity/Builds/RosterPreview';
const html=fs.readFileSync(path.join(base,'GripReview.html'),'utf8');
const script=html.split('<script>')[1].split('</script>')[0];
class Element {
  constructor(){this.style={};this.children=[];this.clientWidth=1456;this.clientHeight=806;}
  setAttribute(key,value){this[key]=value;}
  add(item){this.children.push(item);}
  setPointerCapture(){}
  addEventListener(key,fn){this[key]=fn;}
  getBoundingClientRect(){return {x:0,y:0,width:this.clientWidth,height:this.clientHeight};}
}
const elements={};
const modes=Array.from({length:4},()=>new Element());
const takes=Array.from({length:5},()=>new Element());
const document={
  getElementById(id){return elements[id] ||= new Element();},
  querySelectorAll(selector){return selector==='[data-mode]'?modes:takes;}
};
const window={};
const env={devicePixelRatio:1,window,document,Option:class{constructor(label){this.label=label;}}};
vm.runInNewContext(script,env,{timeout:1000});
const {roster,shot,stage,original,next,prev}=elements;
const paths=new Set();
assert.equal(roster.children.length,19);
assert(shot.alt.startsWith('VIKING'));
for(const [width,height,ratio] of [[1456,806,1],[372,418,2]]){
  stage.clientWidth=width;stage.clientHeight=height;env.devicePixelRatio=ratio;
  window.onresize();
  for(let n=0;n<19;n++){
    assert.equal(roster.selectedIndex,n);
    for(let k=0;k<5;k++){
      takes[k].onclick();
      assert.equal(original.href,shot.src);
      assert(fs.existsSync(path.join(base,shot.src)));
      assert(shot.alt.startsWith(roster.children[n].label));
      paths.add(shot.src);
      for(let j=0;j<4;j++){
        modes[j].onclick();
        const {width:w,height:h,left,top}=shot.style;
        for(const value of [w,h,left,top])assert(Number.isFinite(parseFloat(value)));
        assert(Math.abs(parseFloat(w)/parseFloat(h)-16/9)<1e-6);
        if(j===3)assert.equal(parseFloat(w)*ratio,k===0?3840:1440);
      }
      if(k===1){
        stage.wheel({clientX:134,clientY:120,deltaY:-50,preventDefault(){}});
        const prior={...shot.style};takes[2].onclick();
        assert.deepEqual(shot.style,prior);
      }
    }
    next.onclick();
  }
  assert.equal(roster.selectedIndex,0);
  prev.onclick();assert.equal(roster.selectedIndex,18);
  window.onkeydown({key:'ArrowRight'});assert.equal(roster.selectedIndex,0);
}
assert.equal(paths.size,95);
console.log('Viewer checks passed for 95 images, 4 framing modes and 2 viewport sizes');
