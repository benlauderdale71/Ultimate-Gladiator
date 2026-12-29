'use strict'
// Pass one group of four files per PC. Use the original logs locally.
// A valid measurement on one GPU is not production acceptance.
const fs = require('node:fs')
const assert = require('node:assert/strict')
const {compare} = require('./CheckPackageIdentity.cjs')
const hardware = require('./CheckHardware.cjs')

function qualify(runs) {
  assert(runs.length, 'Supply at least one set of evidence')
  const reference = runs[0].before
  const impacts = []
  let identity
  const traces = runs.map(({before, after, arcade, simulation}) => {
    identity = compare(reference, before)
    compare(before, after)
    const expected = /^QualityPreview \/ (Q\d+[a-z]?)-/.exec(before.stamp)
    assert(expected, 'Missing release identifier')
    for (const log of [arcade, simulation]) {
      const builds = [...log.matchAll(/^Loading player data from .*[/\\]Builds[/\\]([^/\\]+)[/\\]Gladiators_Data[/\\]/gm)]
      assert(builds.length && builds.every(m => m[1] === 'QualityPreview' + expected[1]),
        'Log folder and package stamp disagree')
      assert.match(log, /^FRAME_END full_quality=True\r?$/m)
      assert.doesNotMatch(log, /^(?:Could not allocate memory:|\w*Exception:|Shader error|MAP_FAULT |RESERVE_MAPS |BASE_MAPS )/m)
      const rows = log.split(/\r?\n/).filter(l => l.startsWith('FRAME_RESULT '))
      for (const line of rows) assert.match(line, / full_maps=True reduced=False /)
    }
    assert.match(simulation, /^FRAME_BEGIN .* VIKING\/SAMURAI screen=/m)
    const generation = parseInt(expected[1].slice(1),10)
    if (generation >= 23) {
      const window = require('./CheckCutWindow.cjs')(simulation, expected[1] !== 'Q23')
      if (generation >= 26) assert(window.impact, 'Missing first contact or surrounding frames')
      impacts.push(window.impact)
    }
    return [arcade, simulation]
  })
  const report = hardware(traces)
  report.results.forEach(({simulation}, i) => {
    if (impacts[i]) simulation.impact = impacts[i]
  })
  const targets = report.results.map(row => productionTargets(row))
  return {identity, ...report, targets, pass: report.multipleModels && report.allTracesOnTime &&
    targets.every(t => t.pass)}
}

// Preserve raw deadline results even when the separate average target fails.
function productionTargets({arcade,simulation}) {
  const arcadeAverage = arcade.fps >= 75
  const simulationAverage = simulation.fps >= 75
  const impact = simulation.impact
  const firstContact = Boolean(impact && impact.first.ms <= 1000/60 && impact.late === 0)
  return {arcadeAverage,simulationAverage,firstContact,pass:arcadeAverage && simulationAverage && firstContact}
}

module.exports = qualify
module.exports.productionTargets = productionTargets
if (require.main === module) {
  const args = process.argv.slice(2)
  assert(args.length && args.length % 4 === 0,
    'Use before.json after.json Arcade/player.log Simulation/Viking.log [repeat for another PC]')
  const get = path => fs.readFileSync(path, 'utf8').replace(/^\uFEFF/, '')
  const runs = []
  while (args.length) {
    const [a,b,c,d] = args.splice(0,4).map(get)
    runs.push({before:JSON.parse(a), after:JSON.parse(b), arcade:c, simulation:d})
  }
  const result = qualify(runs)
  console.log(JSON.stringify(result, null, 2))
  if (!result.pass) process.exitCode = 2
}
