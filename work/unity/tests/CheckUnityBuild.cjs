'use strict'
// Unity can report a successful IL2CPP build after a broken variant was
// stripped. Inspect the compiler diagnostics for this build in isolation.
const assert = require('node:assert/strict')
const fs = require('node:fs')
function verify(text, tag) {
  assert.match(tag, /^Q\d+[a-z]?$/)
  const rows = text.split(/\r?\n/)
  const end = rows.findLastIndex(line => line.startsWith('Gladiators Windows x64 built in '))
  assert(end >= 0, 'No completed Windows build')
  assert(rows[end].trim().replaceAll('\\','/').endsWith('/QualityPreview'+tag), 'Unexpected preview folder')
  const start = rows.findLastIndex(line => line.startsWith('BuildPlayer: start building target '))
  assert(start >= 0 && start < end, 'Incomplete build')
  const build = rows.slice(start,end)
  assert(build.includes('Build Finished, Result: Success.'), 'Missing build result')
  const errors = build.filter(line => /^(?:Shader error|Compute shader error|BuildFailedException|error [A-Z]+\d+:)/i.test(line))
  assert.deepEqual(errors, [], 'Compiler errors in '+tag+'\n'+errors.join('\n'))
  return {tag,firstLine:start+1,lastLine:end+1,shaderWarnings:build.filter(line=>/^Shader warning/.test(line)).length}
}
module.exports = verify
if (require.main === module) console.log(verify(fs.readFileSync(process.argv[2],'utf8'),process.argv[3]))
