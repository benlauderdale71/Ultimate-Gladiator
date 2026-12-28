'use strict'
// Validate the raw Windows timing stream. No image readback or sampling in play.
// node work/unity/tests/CheckFramePeaks.cjs <player.log> [<Spartan.log> ...]
const fs = require('node:fs')
const assert = require('node:assert/strict')
const fields = line => Object.fromEntries([...line.matchAll(/(\w+)=([^\s]+)/g)].map(m => [m[1], m[2]]))
function numbers(line, keys) {
  const data = fields(line)
  return Object.fromEntries(keys.split(' ').map(key => {
    const v = Number(data[key])
    assert(Number.isFinite(v) && v >= 0, 'Invalid ' + key + ' in ' + line)
    return [key, v]
  }))
}
function analyze(text) {
  const rows = []
  let peak, costs = [], pair, details = [], gpu, ended = false
  for (const line of text.split(/\r?\n/)) {
    assert(!/^Shader error|Exception:|^Gladiators verification failed/.test(line), line)
    if (!/^(ROSTER_PAIR|FRAME_PEAK|POSE_DETAIL|POSE_COST|GPU_TIMING|FRAME_RESULT|FRAME_END) /.test(line)) continue
    assert(!ended, 'Unexpected timing data after FRAME_END')
    if (line.startsWith('ROSTER_PAIR ')) {
      assert(!pair && !peak, 'Unfinished pair')
      pair = numbers(line, 'first second')
    } else if (line.startsWith('FRAME_PEAK ')) {
      assert(!peak, 'Duplicate peak')
      peak = numbers(line, 'frame ms update submit yield over100')
      peak.shot = Number(fields(line).shot)
      assert(Number.isInteger(peak.shot))
    } else if (line.startsWith('POSE_DETAIL ')) {
      assert(peak && details.length === costs.length && details.length < 2, 'Unexpected detail row')
      const d = numbers(line, 'number wide_faces wide_splits original_splits group_ms body_ms drape_ms surface_ms')
      assert(d.wide_splits <= d.original_splits, 'Wide mesh grew')
      details.push(d)
    } else if (line.startsWith('GPU_TIMING ')) {
      assert(peak && costs.length === 2 && !gpu, 'Unexpected GPU timing')
      gpu = numbers(line, 'samples median_ms p95_ms')
      const flag = fields(line).enabled
      assert(['True', 'False'].includes(flag))
      gpu.enabled = flag === 'True'
      assert(Number.isInteger(gpu.samples))
      if (!gpu.samples) assert(gpu.median_ms === 0 && gpu.p95_ms === 0)
      else assert(gpu.enabled && (gpu.samples <= 2 || gpu.median_ms <= gpu.p95_ms))
    } else if (line.startsWith('POSE_COST ')) {
      assert(peak && costs.length < 2, 'Unexpected rig timing')
      costs.push(numbers(line, 'number mesh prep anatomy pattern panels springs normals other finish'))
    } else if (line.startsWith('FRAME_RESULT ')) {
      assert(peak && costs.length === 2, 'Incomplete timing breakdown')
      const meta = fields(line)
      assert(meta.full_maps === 'True' && meta.reduced === 'False', line)
      const r = numbers(line, 'samples fps over_16ms worst_ms median_ms p95_ms p99_ms model_ms')
      assert(r.fps > 0 && Number.isInteger(r.samples) && r.samples > 0)
      assert(Number.isInteger(peak.frame) && peak.frame < r.samples)
      assert(Number.isInteger(peak.over100) && Number.isInteger(r.over_16ms))
      assert(peak.over100 <= r.over_16ms && r.over_16ms <= r.samples)
      assert(r.median_ms <= r.p95_ms && r.p95_ms <= r.p99_ms && r.p99_ms <= r.worst_ms)
      // The CSV uses 2 decimals and the detailed trace uses 3. Time between
      // successive loop iterations can be outside the three measured stages.
      assert(Math.abs(r.worst_ms - peak.ms) <= 0.006, 'Peak disagrees with worst frame')
      assert(peak.update + peak.submit + peak.yield <= peak.ms + 0.003, 'Overlapping peak stages')
      if (peak.ms !== 100) assert.equal(peak.over100 > 0, peak.ms > 100)
      if (pair) assert.deepEqual(costs.map(c => c.number), [pair.first, pair.second])
      const phases = ['update', 'submit', 'yield']
      const largest = phases.reduce((a, b) => peak[b] > peak[a] ? b : a)
      const phase = peak[largest] > peak.ms / 2 ? largest : 'mixed'
      if (details.length || gpu) {
        assert(gpu && gpu.samples <= r.samples, 'Missing or oversized GPU sample count')
        assert.deepEqual(details.map(d => d.number), costs.map(c => c.number))
      }
      rows.push({mode: meta.mode, ...r, peak, phase, costs, details, gpu})
      details = []
      gpu = undefined
      peak = pair = undefined
      costs = []
    } else {
      assert.equal(line, 'FRAME_END full_quality=True')
      ended = true
    }
  }
  assert(ended && !peak && !pair && rows.length, 'Incomplete frame log')
  return rows
}
module.exports = analyze
if (require.main === module) {
  assert(process.argv.length > 2, 'Supply one or more Q15 player logs')
  for (const file of process.argv.slice(2)) {
    const rows = analyze(fs.readFileSync(file, 'utf8'))
    console.log(file)
    console.table(rows.map(r => ({
      fighters: r.costs.map(c => c.number).join('/'), mode: r.mode, fps: r.fps,
      late: r.over_16ms, over100: r.peak.over100, worst: r.peak.ms, frame: r.peak.frame,
      shot: r.peak.shot, update: r.peak.update, submit: r.peak.submit, yield: r.peak.yield,
      majority: r.phase, gpuSamples: r.gpu?.samples ?? 'n/a'
    })))
  }
}
