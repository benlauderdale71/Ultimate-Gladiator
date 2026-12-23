// Compare the final rendered solutions on the two revisions, not the
// input and output of the constraint in one revision.
const fs=require('node:fs'), assert=require('node:assert/strict');
function sample(path){
    const [head,...lines]=fs.readFileSync(path,'utf8').trim().split(/\r?\n/);
    assert.equal(head,'Number,Clip,Sample,Edges,PriorPeak,FinalPeak,PriorExcess,FinalExcess');
    const map=new Map();
    for(const line of lines){
        const row=line.split(',').map(Number);
        assert(row.length===8 && row.every(Number.isFinite));
        const [id,clip,frame,edges,,peak,,excess]=row;
        if(!clip)continue;
        assert(clip>=4 && clip<=6 && edges>0 && peak>=0 && excess>=0);
        const key=[id,clip,frame,edges].join('/');
        assert(!map.has(key),'duplicate '+key);
        map.set(key,{id,clip,peak,excess});
    }
    return map;
}
const [prior,updated]=process.argv.slice(2).map(sample);
assert.deepEqual(new Set(prior.keys()),new Set(updated.keys()));
const ids=[...new Set([...prior.values()].map(x=>x.id))].sort((a,b)=>a-b);
assert(ids.length);
for(const id of ids)for(const clip of [4,5,6])
    assert.equal([...prior.values()].filter(r=>r.id===id&&r.clip===clip).length,31);
for(const id of [...ids,0]){
    const totals=[prior,updated].map(run=>{
        const rows=[...run.values()].filter(r=>!id||r.id===id);
        return {n:rows.length,sum:rows.reduce((s,v)=>s+v.excess,0),peak:Math.max(...rows.map(v=>v.peak))};
    });
    const [a,b]=totals;
    const change=a.sum>0?100*(1-b.sum/a.sum):0;
    console.log(id||'All',a.n,'frames',a.sum.toFixed(3),'->',b.sum.toFixed(3),
      change.toFixed(1)+'% lower, worst edge ratio',a.peak,'->',b.peak);
    assert(b.sum<=a.sum,'Excess rose on '+id);
    // An improved total can hide an isolated seam spike in a dense panel.
    // Compare the worst sampled edge independently for every fighter.
    assert(b.peak<=a.peak,'Worst edge ratio rose on '+id+' from '+a.peak+' to '+b.peak);
    if(!id)assert(b.sum<=a.sum*.5,'Aggregate target missed');
}
