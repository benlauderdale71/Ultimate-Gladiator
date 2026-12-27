'use strict';
// Compare two complete sets of decoded Unity proof images. This counts visible
// image differences only. Motion, likeness and art direction need separate review.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),sharp=require('sharp');
async function compare(old,newer){
  const output=[];
  for(let number=1;number<=114;number++){
    const row={number};
    for(const name of ['Face','Cast']){
      const img=path.join(name+'Proof',String(number).padStart(3,'0')+'.jpg');
      const files=[old,newer].map(dir=>fs.readFileSync(path.join(dir,img)));
      const [a,b]=await Promise.all(files.map(bytes=>sharp(bytes).removeAlpha().toColourspace('srgb').raw().toBuffer({resolveWithObject:true})));
      assert.equal(a.info.width,b.info.width,img);assert.equal(a.info.height,b.info.height,img);
      assert.equal(a.info.channels,3,img);assert.equal(b.info.channels,3,img);
      let low=0,high=0,total=0;
      for(let p=0;p<a.data.length;p+=3){
        const change=Math.max(...[0,1,2].map(c=>Math.abs(a.data[p+c]-b.data[p+c])));
        if(change>=8)low++;
        if(change>=24)high++;
        total+=change;
      }
      const pixels=a.info.width*a.info.height;
      row[name]={width:a.info.width,height:a.info.height,identical:total===0,delta8:low,delta24:high,percent8:100*low/pixels};
    }
    output.push(row);
  }
  return output;
}
module.exports=compare;
if(require.main===module){
  const [prior,current,output]=process.argv.slice(2);
  if(!prior||!current||path.resolve(prior)===path.resolve(current))throw new Error('Supply two distinct cast directories and an optional JSON output');
  compare(prior,current).then(rows=>{
    for(const part of ['Face','Cast'])console.log(part,rows.filter(r=>r[part].identical).length,'unchanged decoded,',rows.filter(r=>r[part].percent8>=1).length,'with at least one percent at delta 8');
    if(output)fs.writeFileSync(output,JSON.stringify(rows,null,2)+'\n');
  }).catch(e=>{console.error(e);process.exitCode=1});
}
