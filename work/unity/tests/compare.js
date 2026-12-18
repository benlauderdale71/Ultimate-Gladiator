const fs=require("node:fs"),vm=require("node:vm");
const scope={clamp:(x,a,b)=>Math.max(a,Math.min(x,b)),abs:Math.abs,sin:Math.sin,cos:Math.cos,sound:()=>{},battleEvent:()=>{},aqua:'',names:[],colors:[],gold:"",keys:{},tap:{}}
const src=["spec","combat"].map(file=>fs.readFileSync("../../v10"+file+".js","utf8")).join("\n");
const run=vm.runInNewContext(src+'\n('+cases.toString()+')()',scope);
fs.writeFileSync("reference.txt",run.join("\n"));
function cases(){
 const output=[];
 for(let f of styles){
  const x=f.id;
  const sequences=["a","s","d","f","e",...f.combos.map(c=>c.keys)]
  for(let other of styles)for(let seq of sequences)for(const defense of ["open","guard"])for(const spacing of ["standard","extended"]){
   const pos=spacing==="standard"?(seq==="e"?253:60.5):(seq==="e"?371:100.5)
   const p=make(x,640-pos,1),o=make(other.id,640+pos,-1);
   players=[p,o];freeze=0;flair=0;
   p.energy=seq==="f"?100:30;
   for(let i=0;i<60;i++){
    if(seq[i])p.queue.push({key:seq[i],left:35+p.queue.length*14})
    if(freeze){freeze--; continue}
    p.initialX=p.x;o.initialX=o.x
    step(p,o,{},{});step(o,p,{arrowdown:defense==="guard"},{});bounds(p,o)
    let hits=[];collectHits(p,o,hits);collectHits(o,p,hits);
    for(let hit of hits)impact(...hit)
    bounds(p,o);
   }
   output.push([f.id,other.id,seq,defense,o.hp,o.armorHP,p.energy,o.energy,Math.round(o.guard),spacing].join(" "))
  }
 }
 return output
}
