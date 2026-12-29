'use strict'
const test = require('node:test')
const assert = require('node:assert/strict')
const exportJumps = require('./ExportGripJumps.cjs')
const jump='JUMP 0 1 -1 1 1 0 -1 3 364.30 257.63 phase=21 carried=True drift=36.53 E=19.8 M=8.6 W=0.0 P=4.9 D=10.0'
function log(steps=[-8,-6,6,8],hit=true) {
  return steps.map(step => {
    const n = Number(hit && step===6)
    const count = Math.abs(step)===6 ? 104464 : 98844
    return (n ? jump+'\n' : '')+
      'Transitions with any jump '+n+', fresh pose 0, carried '+n+'.\n'+
      step+' degree grip changes '+count+', elbow jumps above 50 mm '+n+', wrist jumps '+n+', peak mm 364.3/257.6.'
  }).join('\n')
}
test('exports both joints in one signed transition and handles zero failures',()=>{
  assert.equal(exportJumps(log()).trim().split('\n')[1],'6,0,1,-1,1,1,0,-1,3,364.30,257.63,21,True,36.53,19.8,8.6,0.0,4.9,10.0')
  assert.equal(exportJumps(log(undefined,false)).trim().split('\n').length,1)
})
test('rejects missing details, incomplete coverage and repeated rotations',()=>{
  for(const text of [log().replace(jump,''),log([-8,6,8]),log([-8,-6,6,8,8]),
    log().replace('104464','104460'),log().replace('True','False'),log().replace('21','NaN'),log()+'\n'+jump]){
    assert.throws(()=>exportJumps(text))
  }
})
