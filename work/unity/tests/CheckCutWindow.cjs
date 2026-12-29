'use strict'
// The Q23 simulation probe buffers timestamps on the main thread and
// formats them only after the timed run. Yield includes scheduling and
// presentation waits and cannot be used as a GPU-only measurement.
const assert = require('node:assert/strict')
const fs = require('node:fs')
function check(text, requireWaits = false) {
  const window = []
  const keys = ['frame','shot','hits','gc','ms','update','submit','yield','model','contact']
  for (const line of text.split(/\r?\n/)) {
    if (!line.startsWith('FRAME_WINDOW ')) continue
    const fields = line.split(' ').slice(1)
    assert.equal(fields.length, keys.length, line)
    const row = {}
    for (const [i,key] of keys.entries()) {
      const [label,value,...extra] = fields[i].split('=')
      assert(label === key && value && !extra.length, line)
      row[key] = Number(value)
      assert(Number.isFinite(row[key]) && row[key] >= 0, line)
      if (i < 4) assert(Number.isInteger(row[key]), line)
    }
    assert.equal(row.frame, 80 + window.length, 'Missing or out-of-order frame')
    assert(row.ms > 0 && row.update + row.submit + row.yield <= row.ms + 0.003, line)
    if (window.length) {
      const prev = window.at(-1)
      assert(prev.hits <= row.hits && prev.gc <= row.gc, line)
    }
    window.push(row)
  }
  assert.equal(window.length, 15, 'Expected simulation frames 80 through 94')
  const worst = window.reduce((a,b) => a.ms > b.ms ? a : b)
  const peaks = [...text.matchAll(/^FRAME_PEAK frame=(\d+) shot=(-?\d+) ms=([\d.]+) /gm)]
  assert.equal(peaks.length, 1)
  const [,frame,shot,ms] = peaks[0]
  assert(worst.ms <= Number(ms), 'Window is slower than reported peak')
  const sample = window.find(row => row.frame === Number(frame))
  if (sample) {
    assert.equal(sample.ms, Number(ms))
    assert.equal(sample.shot, Number(shot))
  }
  const events = text.split(/\r?\n/).filter(line => line.startsWith('FRAME_WAIT '))
  if (requireWaits || events.length) {
    assert.equal(events.length, window.length, 'Expected one timing split per frame')
    for (const [i,line] of events.entries()) {
      const m = /^FRAME_WAIT frame=(\d+) to_late=([\d.]+) between=([\d.]+) resume=([\d.]+)$/.exec(line)
      assert(m && Number(m[1]) === window[i].frame, line)
      const [late,between,resume] = m.slice(2).map(Number)
      assert(Math.abs(late+between+resume-window[i].yield) <= .0021, 'Unaccounted wait at frame '+m[1])
      window[i].waits = {late,between,resume}
    }
  }
  // Use the hit counter, since a camera cut or different cadence can move
  // first contact away from frame 87. Include a delayed presentation stall.
  const index = window.findIndex(row => row.hits > 0)
  let impact = null
  if (index >= 2 && index + 2 < window.length) {
    const first = window[index]
    const block = window.slice(index - 2, index + 3)
    const peak = block.reduce((a,b) => a.ms >= b.ms ? a : b)
    impact = {first, peak, late: block.filter(r => r.ms > 1000/60).length}
  }
  return {worst, frame87:window[7], impact, collections:window[14].gc-window[0].gc,
    shots:[...new Set(window.map(row => row.shot))]}
}
module.exports = check
if (require.main === module) console.log(check(fs.readFileSync(process.argv[2], 'utf8')))
