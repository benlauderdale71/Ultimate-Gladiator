'use strict';
// Check the published fighter -> saved slot -> capture window route in both modes.
// A new excerpt from a source take is not an independent recording session.
const fs = require('node:fs');
const assert = require('node:assert/strict');
const path = require('node:path');
const root = path.resolve(__dirname, '../../..');
const read = file => fs.readFileSync(path.join(root, file), 'utf8');
const {entries} = JSON.parse(read('Unity/Assets/Resources/Bloodlines.json'));
const takes = fs.readFileSync(path.join(root, 'Unity/Assets/Resources/Desktop/CinemaTakes.bytes'));
const manifest = read('work/unity/CinemaTakes.csv').trim().split(/\r?\n/).slice(1).map(row => row.split(','));
const channels = 35, frames = 33, span = 2 * channels * frames;
assert.equal(entries.length, 114);
assert.equal(manifest.length, entries.length * 4);
assert.equal(takes.length, manifest.length * span);

const windows = new Set(), sources = new Set(), waveforms = new Set();
let next = 20;
for (const fighter of entries) {
    const slot = fighter.label ? next++ : fighter.rig;
    for (const [i, button] of [...'ASDG'].entries()) {
        const key = 4 * slot + i;
        const [id,number,name,action,,,source,center,limb] = manifest[key];
        assert.deepEqual([+id,+number,name,action], [slot,fighter.number,fighter.name,button]);
        assert.match(source, /^\d+_\d+$/);
        assert.match(limb, /^[RLFG]$/);
        assert(Number.isSafeInteger(+center) && +center > 0);
        const samples = takes.subarray(key * span, (key+1) * span);
        assert(samples.some(x=>x), 'Empty window '+name+' '+action);
        for (const frame of [0,frames-1]) {
            for (let k=0;k<channels;k++) assert.equal(samples.readInt16LE(2*(frame*channels+k)),0);
        }
        windows.add(source+'/'+center);
        sources.add(source);
        waveforms.add(samples.toString('base64'));
    }
}
assert.equal(next, entries.length);
assert.equal(windows.size, manifest.length);
assert.equal(waveforms.size, manifest.length);
const arcade = read('Unity/Assets/Scripts/BodyPerformance.cs');
const film = read('Unity/Assets/Scripts/CinemaPerformance.cs');
for (const code of [arcade,film]) {
    assert(code.includes('ReadTake(fighter.id*4+slot,'), 'Attack must follow saved slot');
    assert(code.includes('ReadTake(fighter.id*4+3,'), 'Guard must follow saved slot');
}
console.log(entries.length+' fighters, '+windows.size+' distinct attack and guard windows from '+sources.size+' underlying motion files.');
