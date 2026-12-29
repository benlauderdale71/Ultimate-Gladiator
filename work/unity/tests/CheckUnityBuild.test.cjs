'use strict'
const test = require('node:test')
const assert = require('node:assert/strict')
const verify = require('./CheckUnityBuild.cjs')
const begin = "BuildPlayer: start building target 19\n"
const clean = begin+"Build Finished, Result: Success.\r\nGladiators Windows x64 built in C:\\test\\QualityPreviewQ24\r\n"
const bad = begin+"Shader error in 'Gladiators/MotionFighter': Unrecognized sampler\n"+clean.slice(begin.length)
test('reject stripped variants even when Unity reports success',()=>{
  assert.throws(()=>verify(clean+bad,'Q24'),/Unrecognized sampler/)
  assert.equal(verify(bad+clean,'Q24').tag,'Q24')
})
test('reject mismatched and incomplete builds',()=>{
  assert.throws(()=>verify(clean,'Q23'))
  assert.throws(()=>verify(clean+begin,'Q24'))
  assert.throws(()=>verify(clean.replace('Success','Failed'),'Q24'))
  assert.throws(()=>verify('Build Finished, Result: Success.','Q24'))
})
