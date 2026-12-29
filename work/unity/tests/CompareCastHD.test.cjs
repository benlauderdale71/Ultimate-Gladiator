'use strict'
const assert=require('node:assert/strict')
const test=require('node:test')
const {geometry,pairedGeometry}=require('./CompareCastHD.cjs')
const sample='BODY_DETAIL fighter=51 before=32800 after=82000 curved=14600'
test('compare shipped topology in both runs, even when triangle count falls',()=>{
  const now=geometry(sample.replace('82000','61500'))
  assert.equal(pairedGeometry(geometry(sample),now,'Q26').get(51).delta,-25)
  assert.throws(()=>pairedGeometry(new Map(),now,'Q26'))
  assert.throws(()=>pairedGeometry(geometry(sample.replace('51','52')),now,'Q26'))
  assert.equal(pairedGeometry(new Map(),now,'Q25').get(51).before,32800)
})
test('only count each fighter once across loading and reloading a cast',()=>{
  const results=geometry(sample+'\r\n'+sample+'\r\n')
  assert.equal(results.size,1)
  assert.deepEqual(results.get(51),{before:32800,after:82000,curved:14600,delta:150})
})
test('reject inconsistent, empty or out of range mesh evidence',()=>{
  for(const line of [sample.replace('51','0'),sample.replace('51','115'),sample.replace('32800','0'),
    sample.replace('82000','32000'),sample.replace('14600','0'),sample+'\n'+sample.replace('82000','82001')])
    assert.throws(()=>geometry(line))
})
