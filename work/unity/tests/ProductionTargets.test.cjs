'use strict'
const assert = require('node:assert/strict')
const {productionTargets} = require('./CheckPreviewEvidence.cjs')
const check = (a=75,b=75,ms=16.66,late=0) => productionTargets({
  arcade:{fps:a},simulation:{fps:b,impact:{first:{ms},late}}
}).pass
assert(check())
assert(!check(74.99))
assert(!check(75,74.99))
assert(!check(90,90,16.67))
assert(!check(90,90,11,1))
assert(!productionTargets({arcade:{fps:100},simulation:{fps:100}}).pass)
console.log('Six production timing boundary checks passed')
