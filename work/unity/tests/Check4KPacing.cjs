'use strict'
// A valid trace can fail pacing. Exit 0 = measured target met, 1 = invalid
// evidence, 2 = valid evidence with misses. No inference about display latency.
const fs = require('node:fs')
const assert = require('node:assert/strict')
const analyze = require('./CheckFramePeaks.cjs')

function native4K(text) {
  const rows = analyze(text)
  const results = text.split(/\r?\n/).filter(line => line.startsWith('FRAME_RESULT '))
  assert.equal(results.length, rows.length)
  for (const line of results) {
    for (const field of ['forced_draw=True', 'size=3840 x 2160', 'msaa=2', 'requested_msaa=2']) {
      assert((line + ' ').includes(' ' + field + ' '), 'Expected ' + field)
    }
  }
  for (const r of rows) {
    assert.equal(r.details.length, 2, 'Missing fighter timings')
    if (r.peak.ms > 16.667 || r.fps < 60) assert(r.over_16ms > 0, 'Contradictory miss count')
    if (r.over_16ms > 0) assert(r.peak.ms >= 16.666, 'Peak below budget with reported misses')
  }
  return rows
}

function summarize(sweep, simulation) {
  const pairs = native4K(sweep)
  assert.equal(pairs.length, 57, 'Expected the full 114-fighter sweep')
  pairs.forEach((r, i) => {
    assert.equal(r.mode, 'Arcade')
    assert(r.samples >= 96 && r.samples === pairs[0].samples, 'Unequal or short runs')
    assert.deepEqual(r.costs.map(c => c.number), [2 * i + 1, 2 * i + 2])
  })
  const long = native4K(simulation)
  assert.equal(long.length, 1)
  const [film] = long
  assert.equal(film.mode, 'Simulation')
  assert.deepEqual(film.costs.map(c => c.number), [13, 17])
  const duration = [...simulation.matchAll(/^UHD_DURATION seconds=([\d.]+) restarts=(\d+)\r?$/gm)]
  assert.equal(duration.length, 1)
  const seconds = Number(duration[0][1])
  assert(seconds >= 90 && Math.abs(film.samples / seconds - film.fps) < 0.05, 'Duration or frame count mismatch')
  const sum = key => pairs.reduce((s, r) => s + r[key], 0)
  const misses = pairs.filter(r => r.over_16ms > 0).sort((a, b) => b.over_16ms - a.over_16ms)
  // Derive an aggregate from elapsed time. An arithmetic mean of the
  // per-pair FPS values overweights fast matchups. The raw rates are
  // rounded to hundredths, so only report two digits.
  const secondsInArcade=pairs.reduce((total,r)=>total+r.samples/r.fps,0)
  const two=n=>Number(n.toFixed(2))
  const peak=r=>({frame:r.peak.frame,phase:r.phase,updateMs:r.peak.update,
    submitMs:r.peak.submit,yieldMs:r.peak.yield,gpuSamples:r.gpu.samples})
  return {
    pass: !misses.length && film.over_16ms === 0,
    arcade: {
      samples: sum('samples'), late: sum('over_16ms'),
      fps: two(sum('samples')/secondsInArcade),
      meanModelMs: two(pairs.reduce((total,r)=>total+r.model_ms*r.samples,0)/sum('samples')),
      below60: pairs.filter(r=>r.fps<60).map(r=>r.costs.map(c=>c.number)),
      averageAt60: pairs.filter(r => r.fps >= 60).length, onTime: pairs.length - misses.length,
      misses: misses.map(r => ({ ids: r.costs.map(c => c.number), fps: r.fps, late: r.over_16ms, peakMs: r.peak.ms, peakPhase: r.phase,
        modelMs:r.model_ms, peak:peak(r) }))
    },
    simulation: { seconds, samples: film.samples, late: film.over_16ms, fps: film.fps, p95: film.p95_ms, peakMs: film.peak.ms,
      modelMs:film.model_ms,peak:peak(film) }
  }
}

module.exports = summarize
if (require.main === module) {
  assert.equal(process.argv.length, 4, 'Supply Arcade sweep and 90-second Simulation player logs')
  const result = summarize(...process.argv.slice(2).map(file => fs.readFileSync(file, 'utf8')))
  console.log(JSON.stringify(result, null, 2))
  if (!result.pass) process.exitCode = 2
}
