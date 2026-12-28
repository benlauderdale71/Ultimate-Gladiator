'use strict'
// Combine paired traces from one or more test machines. Read the renderer
// from Unity so reruns or driver updates cannot count as another GPU model.
// Example: node CheckHardware.cjs arcade1.log sim1.log [arcade2.log sim2.log]
const fs = require('node:fs')
const assert = require('node:assert/strict')
const path = require('node:path')
const summarize = require('./Check4KPacing.cjs')
function identity(text) {
  function get(re) {
    const match = text.match(re)
    assert(match, 'Missing render identity ' + re)
    return match[1].trim()
  }
  return {
    build: get(/^Loading player data from .*[/\\]Builds[/\\]([^/\\]+)[/\\]Gladiators_Data[/\\]/m),
    engine: get(/^Initialize engine version:\s*([^\r\n]+)/m),
    api: get(/^\s*Version:\s*(Direct3D [^\r\n]+)/m),
    gpu: get(/^\s*Renderer:\s*([^\r\n]+)/m),
    driver: get(/^\s*Driver:\s*([^\r\n]+)/m)
  }
}
function combine(pairs) {
  assert(pairs.length > 0)
  const results = pairs.map(([a, b]) => {
    const config = identity(a)
    assert.deepEqual(config, identity(b), 'Arcade and Simulation require the same configuration')
    return { config, ...summarize(a, b) }
  })
  const ref = results[0].config
  const devices = new Set()
  for (const { config } of results) {
    for (const k of ['build','engine','api']) {
      const field = k === 'api' ? v => v.split(' [')[0] : v => v
      assert.equal(field(config[k]), field(ref[k]), 'Mixed ' + k)
    }
    devices.add(config.gpu.replace(/\s*\(ID=.*$/i, '').toLowerCase().replace(/\s+/g,' '))
  }
  return { differentGpuModels: devices.size, multipleModels: devices.size >= 2,
    allTracesOnTime: results.every(t => t.pass), results }
}
module.exports = combine
if (require.main === module) {
  const files = process.argv.slice(2)
  assert(files.length >= 2 && files.length % 2 === 0, 'Supply one Arcade and one Simulation log per run')
  const pairs = []
  while (files.length) pairs.push(files.splice(0, 2).map(f => fs.readFileSync(path.resolve(f), 'utf8')))
  const report = combine(pairs)
  console.log(JSON.stringify(report, null, 2))
  // Neither flag attests physical display latency, retail clocks, or identical content.
  if (!report.multipleModels || !report.allTracesOnTime) process.exitCode = 2
}
