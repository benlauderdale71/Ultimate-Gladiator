'use strict';
// In the main Unity Editor at the fighter selector in Play, put an empty
// Contact.once under Unity/Logs. After FILM_END take clearance.csv from the
// Contacts-yyyyMMdd-HHmmss folder. Supply two such files in time order.
// On the earlier revision use the same FilmStudy.cs diagnostic harness.
// This runs five seeded openings, two simulation ticks per displayed frame
// unless hit adjudication requires an earlier frame. Outcomes can diverge.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const args = process.argv.slice(2);
const strict = args.at(-1) === '--strict';
if (strict) args.pop();
assert.equal(args.length, 2, 'Expected earlier.csv current.csv [--strict]');
const expected = [[13,17],[17,13],[10,22],[46],[101,102]];

function read(name) {
    const [header, ...rows] = fs.readFileSync(name, 'utf8').trim().split(/\r?\n/);
    assert.equal(header, 'pair,tick,number,bodyMm,guardMm,steelMm,crossed');
    const terminal = new Map();
    if (fs.existsSync(name+'.ends')) {
        const [labels,...ends] = fs.readFileSync(name+'.ends','utf8').trim().split(/\r?\n/);
        assert.equal(labels,'pair,tick,finished,samples,landed');
        assert.equal(ends.length,expected.length);
        for (const record of ends) {
            assert(/^\d+,\d+,[01],\d+,\d+$/.test(record));
            const [id,tick,finished,count,landed]=record.split(',').map(Number);
            assert(expected[id] && !terminal.has(id) && tick>0 && tick<=301);
            terminal.set(id,{tick,finished,count,landed});
        }
    }
    const pairs = expected.map(() => []);
    const keys = new Set();
    for (const line of rows) {
        const fields = line.split(',');
        assert.equal(fields.length, 7);
        assert(fields.every(v => v.trim() && Number.isFinite(+v)), line);
        const [pair,tick,number,body,guard,steel,crossed] = fields.map(Number);
        assert(expected[pair]?.includes(number), line);
        assert(Number.isInteger(tick) && tick > 0 && tick <= 301, line);
        assert(crossed === 0 || crossed === 1, line);
        const key = [pair,tick,number].join('/');
        assert(!keys.has(key), 'Repeated sample ' + key);
        keys.add(key);
        // Body clearance always comes from a separate body-only trace.
        // Board and steel record only the deepest eligible surface in a
        // second and third trace. Do not sum them as independent events.
        pairs[pair].push({tick,number,crossed,body,guard,steel,any:Math.min(body,guard,steel)});
    }
    pairs.forEach((rows,i) => {
        const end=terminal.get(i);
        if(end){
            assert.equal(end.count,rows.length);
            assert.equal(rows.at(-1)?.tick,end.tick);
        }
        const complete=end?.finished && end.landed>0 && end.tick<290;
        // Require an explicit terminal event and continuous sampling.
        // Unmarked or truncated legacy files must still fail closed.
        if(complete){
            const frames=[...new Set(rows.map(r=>r.tick))];
            assert(frames.every((t,j)=>t-(frames[j-1]||0)<=2));
            assert(frames[0]<=2);
        }else{
            assert(rows.length >= 100, 'Incomplete opening ' + i);
            assert(rows.at(-1).tick >= 290, 'Missing end of opening ' + i);
        }
        assert.deepEqual(new Set(rows.map(r=>r.number)), new Set(expected[i]));
    });
    return pairs;
}
const [base, current] = args.map(read);
const earlier = base.flat(), later = current.flat();
function summary(rows,field) {
    const depths = rows.map(r => Math.max(0,-r[field]));
    return {
        peak: Math.max(...depths),
        mean: depths.reduce((a,b)=>a+b,0)/rows.length,
        over5: depths.filter(x => x>5).length
    };
}
const change = (a,b) => a ? ((1-b/a)*100).toFixed(1)+'%' : 'no baseline penetration';
const crossings = rows => rows.reduce((n,r) => n+r.crossed,0);
console.log('Weapon samples',earlier.length,'->',later.length,'board crossings',crossings(earlier),'->',crossings(later));
for (const field of ['body','guard','steel','any']) {
    const a=summary(earlier,field),b=summary(later,field);
    console.log(field, 'peak mm', a.peak, '->', b.peak, 'reduction',change(a.peak,b.peak),
        'mean depth mm', a.mean.toFixed(4),'->',b.mean.toFixed(4),'reduction',change(a.mean,b.mean),
        'samples over 5 mm',a.over5,'->',b.over5);
}
for (let i=0;i<expected.length;i++) {
    const a=summary(base[i],'any'),b=summary(current[i],'any');
    console.log('Opening',i,'peak mm',a.peak,'->',b.peak,'samples',base[i].length,'->',current[i].length);
    assert(current[i].length >= base[i].length*.8, 'Substantial loss of active-weapon coverage');
}
assert(crossings(later)<=crossings(earlier),'Shield crossings increased');
for (const field of ['body','guard','steel','any']) {
    const a=summary(earlier,field),b=summary(later,field);
    const factor=strict ? .5 : 1;
    assert(b.mean<=a.mean*factor, field+' mean depth missed target');
    assert(b.peak<=a.peak*factor, field+' peak depth missed target');
}
