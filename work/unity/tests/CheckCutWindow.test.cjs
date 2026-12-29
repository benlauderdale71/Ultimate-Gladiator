'use strict'
const assert = require('node:assert/strict')
const check = require('./CheckCutWindow.cjs')
const good = Array.from({length:15}, (_,i) =>
  'FRAME_WINDOW frame='+(i+80)+' shot='+(i<6?5:6)+' hits=1 gc=2 ms='+(i===7?26:14)+
  ' update=6 submit=2 yield=6 model=4 contact=1'
).join('\r\n')+'\r\nFRAME_PEAK frame=87 shot=6 ms=26 update=6 submit=2 yield=6 over100=0'
const result = check(good)
assert.equal(result.worst.frame,87)
assert.deepEqual(result.shots,[5,6])
for (const bad of [
  good.split('\r\n').slice(1).join('\r\n'), good.replace('frame=82','frame=81'),
  good.replace('ms=14','ms=NaN'),good.replace('submit=2','submit=3'),
  good.replace('gc=2','gc=3'),good.replace('frame=87 shot=6','frame=87 shot=4'),
  good.replace('ms=26','ms=29'),good.replace('FRAME_PEAK','MISSING')
]) assert.throws(() => check(bad))
console.log('Cut window accepted the intact trace and rejected eight damaged traces.')

const waits = Array.from({length:15}, (_,i) =>
  'FRAME_WAIT frame='+(i+80)+' to_late=1.500 between=4.250 resume=0.250'
).join('\n')+'\n'+good
assert.equal(check(waits,true).frame87.waits.between,4.25)
assert.throws(() => check(good,true))
for (const bad of [waits.replace('4.250','0.250'), waits.replace('80','81'),
  waits.replace('1.500','NaN'), waits.replace('FRAME_WAIT','MISSING')]) {
  assert.throws(() => check(bad,true))
}
console.log('Validated the wait breakdown and rejected missing, corrupt and out-of-order timing samples.')

function firstAt(frame) {
  return check(waits.replace(/FRAME_WINDOW frame=(\d+) shot=\d+ hits=1/g,
    (s,n) => Number(n)<frame ? s.replace('hits=1','hits=0') : s),true).impact
}
for (const invalid of [80,81,93,94,95]) assert.equal(firstAt(invalid),null)
const early = firstAt(85)
assert.equal(early.first.frame,85)
assert.equal(early.first.waits.between,4.25)
assert.equal(early.peak.frame,87)
assert.equal(early.late,1)
assert.equal(firstAt(90).late,0)
assert.equal(firstAt(87).first.ms,26)
