'use strict'
// Run from the repository root after Gladiators > Record combo sequences.
// Verify the Unity MediaEncoder video track without installing a video decoder.
const fs = require('node:fs')
const assert = require('node:assert/strict')
const fighters = require('../../../Unity/Assets/Resources/Roster.json').fighters
const dir = 'Unity/Logs/'
const log = fs.readFileSync(dir + 'Editor.log','utf8')
const end = [...log.matchAll(/^GLADIATORS_REPLAY_COMPLETE .*?(Combos-\d+-\d+\.mp4)/gm)].pop()
assert.ok(end, 'Combo recording did not complete')
const actions = [...log.slice(0,end.index).matchAll(/^Combo (\d+) (\w+) hits=(\d+) finish=(\d+)/gm)].slice(-40)
assert.equal(actions.length,40)
let hits = 0
for(const [i,action] of actions.entries()){
    const id = Math.floor(i/2)
    const {keys} = fighters[id].combos[i%2]
    assert.deepEqual(action.slice(1), [String(id), keys, String(keys.length), '1'])
    hits += Number(action[3])
}

function child(buffer,tag){
    for(let start=0; start+8<=buffer.length;){
        const length = buffer.readUInt32BE(start)
        assert.ok(length>=8 && start+length<=buffer.length, 'Invalid MP4 box length')
        if(buffer.toString('ascii',start+4,start+8)===tag)
            return buffer.subarray(start+8,start+length)
        start += length
    }
    throw Error('Missing MP4 box '+tag)
}
function checkVideo(name,frames){
    const movie = child(fs.readFileSync(dir+name),'moov')
    const media = child(child(movie,'trak'),'mdia')
    const header = child(media,'mdhd')
    const samples = child(child(media,'minf'),'stbl')
    const avc = child(child(samples,'stsd').subarray(8),'avc1')
    assert.equal(avc.readUInt16BE(24),1280)
    assert.equal(avc.readUInt16BE(26),720)
    assert.equal(child(samples,'stsz').readUInt32BE(8),frames)
    assert.equal(header[0],0)
    const duration = header.readUInt32BE(16)/header.readUInt32BE(12)
    assert.ok(Math.abs(duration-frames/60)<.02,'Timing mismatch in '+name)
}
checkVideo(end[1],3840)
for(let i=1;i<=10;i++)checkVideo('Routes-'+i+'.mp4',384)
console.log('Verified 40 routes, '+hits+' hits, 40 finishers, 10 chapters and 3840 frames at 1280x720.')
