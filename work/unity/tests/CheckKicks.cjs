// Capture kick:1,13,17,40,49,51,53,55 in RosterReview then run
// node work/unity/tests/CheckKicks.cjs <posture folder>
// Check both the rear and lead commands through chamber, hit and recovery.
// This checks landmarks and timing. Inspect the corresponding 13 and 45
// stills as well for boot fit, draped panels and alternate body meshes.
const fs = require('node:fs')
const path = require('node:path')
const assert = require('node:assert/strict')
const folder = process.argv[2]
assert(folder, 'Supply the folder containing kicks.csv')
const read = name => fs.readFileSync(path.join(folder, name), 'utf8').trim().split(/\r?\n/)
const [header,...data] = read('kicks.csv')
assert.equal(header, 'Number,Field,Sample,Slot,Leg,Line,Time,StrikeX,StrikeY,StrikeZ,KneeX,KneeY,SupportY,Valid')
const cast = new Map()
for (const row of data) {
  const values = row.split(',')
  assert.equal(values.length, 14)
  const [n,,sample,slot,leg,line,time,x,y,z,kx,ky,support] = values.map(Number)
  assert([n,sample,slot,leg,line,time,x,y,z,kx,ky,support].every(Number.isFinite), row)
  assert.equal(values[13], 'True', row)
  assert(values[1] === 'True' || values[1] === 'False', row)
  if (!cast.has(n)) cast.set(n, {field:values[1],legs:[[],[]]})
  const actor = cast.get(n)
  assert.equal(actor.field, values[1])
  assert(leg === 1 || leg === 2, row)
  const track = actor.legs[leg-1]
  const i = track.length
  assert.equal(sample, 32*(leg-1)+i, row)
  assert(Math.abs(time-i/12) < .0001, row)
  assert(i === 0 || track[0].slot === slot, row)
  track.push({slot,x,y,z,kx,ky,support})
}
assert(cast.size > 0)
for (const [id,actor] of cast) {
  for (const track of actor.legs) {
    assert.equal(track.length,25,'Incomplete kick on ' + id)
    const {x,y,z,kx,ky,support} = track[12]
    // A low trip may be near ground level. A knee strike may have a
    // retracted ankle. In either case one striking segment must advance.
    assert(Math.max(x,kx)>.16 && Math.max(y,ky)>support+.08, 'No strike on ' + id)
    assert(support>.018 && support<.22, 'Lost supporting foot on ' + id)
    assert(Math.hypot(x-kx,y-ky)<.66 && Math.abs(z)<.7, 'Overextended shin on ' + id)
  }
  assert.notEqual(actor.legs[0][0].slot,actor.legs[1][0].slot)
}
console.log(cast.size,'fighters,',cast.size*2,'lead and rear commands,',data.length,'valid motion samples')
