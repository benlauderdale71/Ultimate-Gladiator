'use strict';
// node work/unity/tests/CheckWalkingReach.cjs before/posture.csv after/posture.csv [--strict]
// Use full walk-mode RosterReview captures at 30 fps and 1.2 m/s. The
// diagnostics concern joint landmarks, not cloth, soles or screen pixels.
const fs = require('node:fs');
const assert = require('node:assert/strict');
const args = process.argv.slice(2);
const strict = args.at(-1) === '--strict';
if (strict) args.pop();
assert.equal(args.length, 2, 'Expected earlier.csv current.csv [--strict]');
const header = 'Number,Slot,Field,Clip,Sample,Side,HipX,HipY,HipZ,KneeX,KneeY,KneeZ,AnkleX,AnkleY,AnkleZ,Flexion,Forward,Length,Valid';
const mean = a => a.reduce((sum, x) => sum + x, 0) / a.length;
const fmt = n => n.toFixed(3);
const change = (a, b) => a ? ((1 - b/a)*100).toFixed(1) + '%' : 'no baseline';
const diff = (a,b) => a.map((v,i) => v-b[i]);
const norm = a => Math.hypot(...a);

function capture(file) {
    const [head, ...lines] = fs.readFileSync(file, 'utf8').trimEnd().split(/\r?\n/);
    assert.equal(head, header, file);
    const cast = new Map();
    for (const [index,line] of lines.entries()) {
        const row = line.split(','), at = file + ' line ' + (index+2);
        assert.equal(row.length, 19, at);
        assert(row.every((s,i) => i===2 || i===18 || (s.trim() && Number.isFinite(+s))), at);
        const r = row.map(Number);
        const [id,slot,,clip,frame,side] = r;
        assert(Number.isInteger(id) && id>=1 && id<=114 && Number.isInteger(slot) && slot>=0 && slot<114, at);
        assert(['True','False'].includes(row[2]) && row[18]==='True', 'Invalid pose ' + at);
        assert(Number.isInteger(frame) && frame>=-1 && frame<90 && clip===(frame<0 ? 0 : 1), at);
        assert(side===0 || side===1, at);
        assert(r[15]>=0 && r[15]<=180 && r[17]>0, at);
        const hip=r.slice(6,9), knee=r.slice(9,12), ankle=r.slice(12,15);
        const upper=diff(knee,hip), lower=diff(ankle,knee), axis=diff(ankle,hip);
        // Four decimal metres per coordinate, two rounded segment lengths.
        assert(Math.abs(norm(upper)+norm(lower)-r[17]) < .0004, 'Inconsistent length ' + at);
        const along = upper.reduce((s,x,i) => s+x*axis[i],0) / norm(axis)**2;
        assert(r[16]>=0 && upper[0]-along*axis[0]>=-.0004, 'Backwards knee ' + at);
        if (!cast.has(id)) cast.set(id,{slot,field:row[2],legs:[[],[]]});
        const actor=cast.get(id);
        assert(actor.slot===slot && actor.field===row[2], 'Changed rig ' + at);
        const leg=actor.legs[side];
        assert(!leg[frame+1], 'Duplicate sample ' + at);
        leg[frame+1]={hip,knee,ankle,length:1000*r[17]};
    }
    assert(cast.size && new Set([...cast.values()].map(a=>a.slot)).size===cast.size, 'Empty or duplicate roster');
    for (const [id,actor] of cast) for (const leg of actor.legs) {
        for (let t=-1;t<90;t++) assert(leg[t+1], 'Missing sample for '+id+' at '+t+' in '+file);
    }
    return cast;
}

// Match CheckPosture's midpoint and frame-12 settling rule. Report the
// startup separately. Compare knee and ankle paths per leg to avoid
// cancellation when they move in opposite directions.
function motion({legs},joint) {
    const tracks=legs.map(leg=>leg.slice(1).map(point=>point[joint]));
    const paths=joint==='hip' ? [tracks[0].map((a,i)=>a.map((x,j)=>(x+tracks[1][i][j])*.5))] : tracks;
    const settled=[], startup=[];
    let peak=0, frame=0;
    for (const path of paths) for (let i=3;i<90;i++) {
        const jerk=1000*norm(path[i].map((x,j)=>x-3*path[i-1][j]+3*path[i-2][j]-path[i-3][j]));
        if (i<12) startup.push(jerk);
        else {
            settled.push(jerk);
            if (jerk>peak) { peak=jerk; frame=i; }
        }
    }
    return {avg:mean(settled),peak,frame,start:Math.max(...startup)};
}
function span(leg) {
    const lengths=leg.slice(13).map(p=>p.length);
    return Math.max(...lengths)-Math.min(...lengths);
}
const [before,after]=args.map(capture);
const ids=[...before.keys()].sort((a,b)=>a-b);
assert.deepEqual(new Set(ids),new Set(after.keys()),'Fighter selection changed');
const failures=[];
console.log(ids.length,'fighters, one rest and 90 walking samples per leg. No backwards knees.');
console.log('Third differences in mm/frame^3, frames 12-89. Positive percentages indicate reduction.');
for (const joint of ['hip','knee','ankle']) {
    const pairs=ids.map(id=>[before,after].map(c=>motion(c.get(id),joint)));
    const metric=(key,fn)=>[0,1].map(k=>fn(pairs.map(pair=>pair[k][key])));
    const max=xs=>Math.max(...xs);
    const [a,b]=metric('avg',mean);
    console.log(joint,'mean',fmt(a),'->',fmt(b),change(a,b),'peak',metric('peak',max).map(fmt).join(' -> '),
        'startup peak (3-11)',metric('start',max).map(fmt).join(' -> '));
    if (b > a * (strict ? .5 : 1)) failures.push(joint+' mean '+(strict?'missed 50%':'increased'));
    for (const [i,[old,now]] of pairs.entries()) {
        const label=joint+' #'+ids[i];
        if (now.avg>old.avg) {
            console.log('Mean increased',label,fmt(old.avg),'->',fmt(now.avg));
            if (strict) failures.push(label+' mean increased');
        }
        // A 50% rise in a fighter's own peak is severe. Allow the maximum
        // rounding error for an F4 coordinate third difference per trace.
        const rounding=8*.05*Math.sqrt(3);
        if (now.peak-rounding>1.5*(old.peak+rounding)) failures.push(label+' spike at frame '+now.frame+
            ' '+fmt(old.peak)+' -> '+fmt(now.peak));
    }
}
const spreads=[[],[]];
for (const id of ids) {
    const a=before.get(id),b=after.get(id);
    assert(a.slot===b.slot && a.field===b.field, 'Rig changed for '+id);
    for (const side of [0,1]) {
        const old=span(a.legs[side]),now=span(b.legs[side]);
        spreads[0].push(old); spreads[1].push(now);
        // Avoid ratios against a rigid leg's zero baseline. Use 1% of
        // that leg's resting length as the minimum tolerance for skinning.
        if (now>old+.2) console.log('Leg span increased #'+id,side,fmt(old),'->',fmt(now));
        if (now>Math.max(1.5*old+.2,.01*a.legs[side][0].length))
            failures.push('Excess leg length variation #'+id+' side '+side);
    }
}
console.log('Leg length range in mm, mean',spreads.map(a=>fmt(mean(a))).join(' -> '),
    'worst',spreads.map(a=>fmt(Math.max(...a))).join(' -> '));
assert(!failures.length, failures.join('\n'));
