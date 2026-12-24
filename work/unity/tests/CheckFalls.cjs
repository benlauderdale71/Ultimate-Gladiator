// Capture matching fall:49,51 reviews, then run node CheckFalls.cjs BEFORE_DIR AFTER_DIR.
// Angles in the capture are elbow flexion and the interior knee angle.
const fs = require('node:fs')
const path = require('node:path')
const assert = require('node:assert/strict')
const [before, after] = process.argv.slice(2)
assert(before && after, 'Supply the two Posture review folders')

function rows(dir, name) {
  const [header, ...body] = fs.readFileSync(path.join(dir, name + '.csv'), 'utf8').trim().split(/\r?\n/)
  const names = header.split(',')
  return body.map(row => {
    const columns = row.split(',').map(Number)
    assert(columns.every(Number.isFinite) && columns.length === names.length, 'Invalid capture ' + row)
    return Object.fromEntries(names.map((key, i) => [key, columns[i]]))
  }).filter(row => row.Sample >= 0)
}

const oldBody = rows(before, 'fall')
const newBody = rows(after, 'fall')
const oldCloth = rows(before, 'fabric')
const newCloth = rows(after, 'fabric')
const span = a => Math.max(...a) - Math.min(...a)
const ids = new Set(oldBody.map(row => row.Number))
assert(ids.size > 0)
assert.equal(oldBody.length, ids.size * 110)
assert.equal(oldCloth.length, ids.size * 55)
const at = row => [row.Number, row.Sample, row.Phase, row.Side]
const stitch = row => [row.Number, row.Sample, row.Clip, row.Edges]
assert.deepEqual(oldBody.map(at), newBody.map(at))
assert.deepEqual(oldCloth.map(stitch), newCloth.map(stitch))

for (const id of ids) {
  const select = list => list.filter(row => row.Number === id)
  const old = select(oldBody), next = select(newBody)
  const maxChange = list => Math.max(...[0, 1].flatMap(side => {
    const limb = list.filter(row => row.Side === side)
    assert(limb.length === 55 && limb.every((row,i) => row.Sample === i))
    return ['Upper', 'Forearm', 'Thigh', 'Shin'].map(field => span(limb.map(row => row[field])))
  }))
  const change = maxChange(next)
  assert(change <= .002, id + ' changed limb length by more than 2 mm')
  assert(next.every(row => row.KneeBend > 10 && row.ElbowBend < 170 && row.HeadY > .045))
  for (const side of [0, 1]) {
    const hold = next.filter(row => row.Side === side && row.Sample >= 40)
    assert(hold.every(row => row.HeadY < .5 && row.HipY > .04 && row.HipY < .42 && row.Phase === 1))
    for (const key of ['HeadY', 'HipY']) assert(span(hold.map(row => row[key])) < .002)
  }
  const excess = list => select(list).reduce((sum, row) => sum + row.FinalExcess, 0)
  const worst = list => Math.max(...select(list).map(row => row.FinalPeak))
  assert(select(newCloth).every(row => row.Clip === 11 && row.Edges > 0))
  assert(excess(newCloth) <= excess(oldCloth)*.3 + .003, id + ' failed cloth limit')
  assert(worst(newCloth) < 1.3)
  console.log(id, 'largest limb length range (mm)', (1000*maxChange(old)).toFixed(2), '->', (1000*change).toFixed(2),
    'excess (m)', excess(oldCloth).toFixed(6), '->', excess(newCloth).toFixed(6),
    'peak ratio', worst(oldCloth), '->', worst(newCloth))
}
