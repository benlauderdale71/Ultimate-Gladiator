'use strict'
const {measure,compare}=require('./CastStatistics.cjs')
const test=require('node:test')
const assert=require('node:assert/strict')
test('uniform color cannot create spatial detail',()=>{
  const v=measure(Buffer.from(Array(25).fill([255,128,7]).flat()),5,5)
  assert.deepEqual(v,{fine:0,contrast:0,chroma:248,clipped:100})
  assert.equal(compare(v,v).fine,null)
})
test('contrast changes preserve hue-neutral grayscale',()=>{
  function step(level) {
    return measure(Buffer.from(Array.from({length:49},(_,i)=>Array(3).fill(i%7<3?0:level)).flat()),7,7)
  }
  const v=compare(step(50),step(100))
  assert.equal(v.fine,100)
  assert.equal(v.contrast,100)
  assert.equal(v.chroma,null)
  assert.throws(()=>measure(Buffer.alloc(15),5,5))
})
