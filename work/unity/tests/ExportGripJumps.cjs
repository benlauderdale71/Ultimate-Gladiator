'use strict'
// Export the original signed stress cases, including the two mirrored poses.
// Accept one combined -Rolling -Stress log or the four component logs.
const fs = require('node:fs')
const assert = require('node:assert/strict')
const header = 'step,massive,scale,mirror,side,lean,yaw,elevation,flex,elbow,wrist,phase,carried,drift,E,M,W,P,D'
const labels = header.split(',').slice(11)
const numeric = /^-?\d+(?:\.\d+)?$/
function exportJumps(text) {
  const steps = new Map()
  let rows = [], summary
  for (const line of text.split(/\r?\n/)) {
    if (line.startsWith('JUMP ')) {
      assert(!summary, 'Unexpected jump after summary')
      const fields = line.split(' ').slice(1)
      assert.equal(fields.length,18,line)
      const row = fields.slice(0,10)
      for (const [i,key] of labels.entries()) {
        const prefix = key+'='
        assert(fields[10+i].startsWith(prefix),line)
        row.push(fields[10+i].slice(prefix.length))
      }
      row.forEach((value,i) => assert.match(value, i===11 ? /^(True|False)$/ : numeric, line))
      assert(Math.max(+row[8],+row[9])>=50,line)
      rows.push(row)
    }
    const counts = /^Transitions with any jump (\d+), fresh pose (\d+), carried (\d+)\.$/.exec(line)
    if (counts) {
      assert(!summary, 'Missing angle')
      summary = counts.slice(1).map(Number)
    }
    const angle = /^(-?[68]) degree grip changes (\d+), elbow jumps above 50 mm /.exec(line)
    if (!angle) continue
    const step = +angle[1]
    assert(!steps.has(step), 'Repeated angle')
    assert.equal(+angle[2], Math.abs(step)===6 ? 104464 : 98844,'Changed sweep coverage')
    const carried = rows.filter(row => row[11]==='True').length
    assert.deepEqual(summary,[rows.length,rows.length-carried,carried],'Missing or mismatched GRIP_DETAIL data')
    const cases = new Set(rows.map(row => row.slice(0,8).concat(row[10]).join(',')))
    assert.equal(cases.size,rows.length,'Duplicate grip pose')
    steps.set(step, rows.map(row => [step,...row]))
    rows = []
    summary = undefined
  }
  assert(!summary && !rows.length && steps.size===4,'Incomplete signed sweep')
  return [header,...[6,-6,8,-8].flatMap(step => steps.get(step).map(row => row.join(',')))].join('\r\n')+'\r\n'
}
if (require.main===module) {
  const [file,...logs] = process.argv.slice(2)
  assert(file && logs.length,'Use ExportGripJumps.cjs output.csv rolling-stress.log')
  const csv = exportJumps(logs.map(log => fs.readFileSync(log,'utf8')).join('\n'))
  fs.writeFileSync(file,csv,{flag:'wx'})
  console.log('Affected transitions',csv.trim().split('\n').length-1)
}
module.exports = exportJumps
