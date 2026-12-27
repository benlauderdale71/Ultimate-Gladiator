'use strict';
// Run the Windows player with -completeContacts and -logFile. Pass the log
// path here. A full duel can outlast the 300-tick opening or end with both
// fighters disarmed. Never interpret missing weapon traces as zero clearance.
const fs = require('node:fs');
const assert = require('node:assert/strict');
const path = require('node:path');
const ids = [[13,17],[17,13],[10,22],[46],[101,102]];

function verify(logPath) {
    const text = fs.readFileSync(logPath,'utf8');
    const starts = [...text.matchAll(/^FILM_START (.+)$/gm)];
    assert.equal(starts.length,1,'Expected a unique run');
    assert.match(text,/^FILM_END errors=0$/m);
    const folder = starts[0][1].trim();
    const csv = path.join(folder,'clearance.csv');
    const [header,...rows] = fs.readFileSync(csv,'utf8').trim().split(/\r?\n/);
    assert.equal(header,'pair,tick,number,bodyMm,guardMm,steelMm,crossed');
    const [endHeader,...ends] = fs.readFileSync(csv+'.ends','utf8').trim().split(/\r?\n/);
    assert.equal(endHeader,'pair,tick,finished,samples,landed');
    const records = [...text.matchAll(/^FILM_TEST (\d+) (.+?) ticks=(\d+) finished=True swings=(\d+) landed=(\d+) blocked=(\d+) other=0 samples=(\d+) deep=(\d+) throughShield=(\d+) worst=([-\d.]+) maxContactGap=([\d.]+)$/gm)];
    assert.equal(records.length,ids.length,'Missing or unfinished duel');
    assert.equal(ends.length,ids.length);
    const result = records.map((m,i) => {
        const ticks=+m[3], hits=+m[5], n=+m[7];
        assert(+m[1]===i && ticks>0 && ticks<=5401 && hits>0 && n>0);
        assert.equal(ends[i],[i,ticks,1,n,hits].join(','));
        assert(+m[11]<=.005,'Largest contact gap exceeds 5 mm');
        return {pair:m[2], ticks, hits, blocks:+m[6], n, gapMm:Math.round(1000*m[11]),
            seen:0, last:0, longestGap:0, weapons:new Set(), crossed:0, overlap:0, over5:0, peak:0};
    });
    const keys = new Set();
    for (const line of rows) {
        const fields=line.split(',');
        assert(fields.length===7 && fields.every(s=>s.trim() && Number.isFinite(+s)),line);
        const [i,t,id,body,board,steel,crossed]=fields.map(Number);
        const r=result[i];
        assert(ids[i]?.includes(id) && Number.isInteger(t) && t>=r.last && t>0 && t<=r.ticks,line);
        assert(crossed===0 || crossed===1,line);
        const key=i+'/'+t+'/'+id;
        assert(!keys.has(key),'Duplicate trace '+key);
        keys.add(key);
        r.seen++;
        r.weapons.add(id);
        r.longestGap=Math.max(r.longestGap,t-r.last);
        r.last=t;
        r.crossed+=crossed;
        const depth=-Math.min(body,board,steel,0);
        if(depth>0) r.overlap++;
        if(depth>5) r.over5++;
        r.peak=Math.max(r.peak,depth);
    }
    result.forEach((r,i)=>{
        assert.equal(r.seen,r.n);
        assert.deepEqual(r.weapons,new Set(ids[i]));
        assert.equal(r.crossed,+records[i][9]);
        r.weapons=[...r.weapons];
        r.untracedTail=r.ticks-r.last;
    });
    return result;
}
if(require.main===module){
    const runs=verify(process.argv[2]);
    console.log(JSON.stringify(runs,null,2));
    // Guard catches under 1 mm used to pass this suite, including a
    // 0.245 mm clip in Samurai / Viking at tick 1988. Require all five
    // seeded fixtures to remain clear down to the recorded precision.
    for(const r of runs){
        assert.equal(r.crossed,0,r.pair+' crossed a shield');
        assert.equal(r.overlap,0,r.pair+' had '+r.overlap+' negative gaps, peak '+r.peak+' mm');
    }
}
module.exports=verify;
