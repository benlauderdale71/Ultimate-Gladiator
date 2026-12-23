// Run from the repository root. Optionally supply two walk-mode posture.csv
// files from the same fighters, first the earlier version, then the update.
const fs = require('node:fs');
const assert = require('node:assert/strict');
const read = file => fs.readFileSync(file, 'utf8');
const entries = JSON.parse(read('Unity/Assets/Resources/Bloodlines.json')).entries;
const evidence = read('Unity/Stance-Evidence.md');
const profiles = [...read('Unity/Assets/Scripts/WarriorPosture.cs')
    .matchAll(/new WarriorPosture\(([^)]+)\),?\s*\/\/ (\d+) /g)];
assert.equal(entries.length, 114);
assert.equal(profiles.length, entries.length);
assert.equal(new Set(profiles.map(m => m[1])).size, entries.length, 'Identical stance rows');
for (const [i, [, row, number]] of profiles.entries()) {
    assert.equal(+number, i + 1, 'Publication order');
    const fighter = entries.find(e => e.number === +number);
    assert(fighter, 'Missing fighter ' + number);
    const lines = evidence.split('\n').filter(s => s.startsWith('| ' + number + '. **' + fighter.name + '** | '));
    assert.equal(lines.length, 1, fighter.name);
    assert.match(lines[0], /\| (Manual|Depiction|Equipment|Analogy) . \[.+\]\(https?:\/\//);
    assert.match(row, /^(-?\d+, ){9}GuardForm\.\w+$/);
}
console.log(entries.length + ' distinct posture profiles with evidence');

const score = read('Unity/Assets/Scripts/IndividualPerformance.cs');
const accents = new Set([...score.matchAll(/static readonly Inflection (\w+)=new Inflection/g)].map(m => m[1]));
const cast = [...score.matchAll(/new Interpretation\(([^)]+)\),?\s*\/\/ (\d+) ([^\r\n]+)/g)];
assert.equal(cast.length, entries.length);
const combinations = new Set(), guards = new Set(), actions = new Set();
for (const [i, [, row, number, name]] of cast.entries()) {
    assert.equal(+number, i + 1, 'Choreography order');
    assert.equal(entries.find(e => e.number === +number).name, name.trim());
    const keys = row.split(', ');
    assert.equal(keys.length, 9);
    for (const [slot,k] of keys.slice(0,3).entries()) {
        assert(accents.has(k), 'Missing movement ' + k);
        // Reproduce the normal, non-returning timing in IndividualStrike.
        // Compare the actual peaks even when two slots use the same action.
        const timing = percent => Math.max(240, Math.min(720, percent*10 + [-46,0,41][slot]));
        actions.add([k, timing(keys[3]), timing(keys[4])].join('/'));
    }
    assert(keys.slice(3).every(x => Number.isFinite(Number(x))));
    combinations.add(keys.slice(0,3).join('/'));
    guards.add(keys.slice(5).join('/'));
}
assert.equal(combinations.size, entries.length);
assert.equal(guards.size, entries.length);
assert.equal(actions.size, entries.length * 3);
console.log(guards.size, 'guards and', actions.size, 'timed attack variations based on', accents.size, 'movement patterns');

function fabric(file) {
    const [header, ...lines] = read(file).trim().split(/\r?\n/);
    assert.equal(header, 'Number,Clip,Sample,Edges,PriorPeak,FinalPeak,PriorExcess,FinalExcess');
    let before = 0, after = 0, peak = 0, prior = 0;
    const samples = new Set(), ids = new Set();
    for (const line of lines) {
        const row = line.split(',').map(Number);
        assert(row.length === 8 && row.every(Number.isFinite));
        const [id,clip,frame,count,b,a,u,v] = row;
        if (!clip) continue; // Omit rest and inter-attack frames.
        assert(clip >= 4 && clip <= 6 && count > 0 && u >= 0 && v >= 0);
        const key = id + '/' + frame;
        assert(!samples.has(key), 'Duplicate sample ' + key);
        samples.add(key);
        ids.add(id);
        before += u;
        after += v;
        prior = Math.max(prior,b);
        peak = Math.max(peak,a);
    }
    assert(ids.size && samples.size === 93 * ids.size, 'Incomplete fabric review');
    console.log(ids.size, 'fighters,', samples.size, 'attack poses, maximum edge ratios', prior, 'to', peak);
    assert(before > 0);
    console.log('Reduction in total lower-garment stretch above 1.2x rest length',
        (100*(1-after/before)).toFixed(1) + '%');
    assert(after <= before, 'Higher fabric overstretch');
}

function walking(file) {
    const [header, ...lines] = read(file).trim().split(/\r?\n/);
    assert.equal(header, 'Number,Slot,Field,Clip,Sample,Side,HipX,HipY,HipZ,KneeX,KneeY,KneeZ,AnkleX,AnkleY,AnkleZ,Flexion,Forward,Length,Valid');
    const hips = new Map();
    for (const line of lines) {
        const r = line.split(',');
        const n = +r[0], frame = +r[4], side = +r[5];
        assert.equal(r[18], 'True', 'Invalid pose ' + n);
        assert(+r[16] >= 0, 'Reversed knee ' + n + ' frame ' + frame);
        if (frame === -1) continue;
        assert(+r[3] === 1 && frame >= 0 && frame < 90 && (side === 0 || side === 1));
        if (!hips.has(n)) hips.set(n, Array.from({length:90}, () => []));
        const pair = hips.get(n)[frame];
        assert(!pair[side], 'Duplicate sample');
        pair[side] = r.slice(6,9).map(Number);
    }
    const result = new Map();
    for (const [n, frames] of hips) {
        const p = frames.map(([a,b]) => {
            assert(a && b, 'Incomplete walk ' + n);
            return a.map((x,j) => (x + b[j]) * 500); // midpoint in millimetres
        });
        // Both runs use 30 fps at 1.2 m/s. Skip initial settling.
        let total = 0;
        for (let i = 12; i < p.length; ++i) {
            total += Math.hypot(...p[i].map((x,j) =>
                x - 3*p[i-1][j] + 3*p[i-2][j] - p[i-3][j]));
        }
        assert(Number.isFinite(total));
        result.set(n, total / (p.length - 12));
    }
    assert(result.size);
    return result;
}
if (process.argv[2] === '--fabric') {
    fabric(process.argv[3]);
} else if (process.argv.length > 2) {
    assert.equal(process.argv.length, 4, 'Provide the earlier and current walk CSV paths');
    const [before, after] = process.argv.slice(2).map(walking);
    assert.deepEqual(new Set(before.keys()), new Set(after.keys()));
    const mean = map => [...map.values()].reduce((a,b) => a+b, 0) / map.size;
    const improved = [...after].filter(([id,v]) => v < before.get(id));
    console.log('Mean hip midpoint third difference, mm per frame cubed',
        mean(before).toFixed(3), 'to', mean(after).toFixed(3));
    console.log(improved.length, 'of', after.size, 'improved');
    if (mean(before)) console.log((100*(1-mean(after)/mean(before))).toFixed(1) + '% reduction');
    assert(mean(after) <= mean(before), 'Average hip motion became more abrupt');
}
