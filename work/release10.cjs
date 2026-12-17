'use strict'
// node work/release10.cjs [all|1,3,...] [output.html]
// BASE9 overrides the source HTML. TEXTURE9 overrides only the WebP directory.
const fs = require('node:fs')
const path = require('node:path')
const crypto = require('node:crypto')
const local = file => path.join(__dirname, file)
const read = file => fs.readFileSync(local(file), 'utf8')
const version = n => local('../outputs/Gladiators-Bloodlines-of-War-v0.' + n + '.html')
const baseFile = process.env.BASE9 || local('base9.html')
const textures = process.env.TEXTURE9 || local('ten/maps')
const desktop=process.env.PC10==='1'
const outFile = process.argv[3] || (desktop?local('ten/Game/index.html'):version(10))
const arg = process.argv[2]?.trim() || 'all'
const roster = Array.from({length: 20}, (_, i) => String(i))
const ids = new Set(arg === 'all' ? roster : arg.split(',').map(s => s.trim()))
for (const id of ids) {
  if (!roster.includes(id)) throw Error('Expected fighter ID 0 to 19, got ' + JSON.stringify(id))
}
const maps = ['a', 'n', 'r']
const rigFile = id => local('heroes9/' + id + '.json')
const mapFile = (id, map) => path.join(textures, id + map + '.webp')
const missing = []
for (const id of ids) {
  for (const file of [rigFile(id), ...maps.map(m => mapFile(id, m))]) {
    const info = fs.statSync(file, {throwIfNoEntry: false})
    if (!info?.isFile() || !info.size) missing.push(file)
  }
}
if (missing.length) throw Error('Missing or empty fighter assets:\n' + missing.join('\n'))

// Keep the original artwork as byte slices. Ignore embedded assets from previous builds.
function extractBase(file) {
  const b = fs.readFileSync(file)
  const start = b.indexOf('<script id="three">')
  const end = b.indexOf('</script>', start)
  if (start < 0 || end < 0) throw Error('Expected Three.js in ' + file)
  const images = []
  for (let i = b.indexOf('<img hidden '); i >= 0; i = b.indexOf('<img hidden ', i + 1)) {
    const j = b.indexOf('>', i)
    if (j < 0) throw Error('Truncated image in ' + file)
    if (!/\bid="(?:material9|hero\d+[anr])"/.test(b.toString('ascii', i, Math.min(i + 100, j)))) {
      images.push(b.subarray(i, j + 1))
    }
    i = j
  }
  if (images.length !== 41) throw Error('Expected 41 original images in ' + file)
  return {three: b.subarray(start, end + 9), images}
}
function splitOnce(source, marker) {
  const parts = source.split(marker)
  if (parts.length !== 2) throw Error('Expected exactly one ' + marker)
  return parts
}
const order = 'mapping base spec combat draw effects menu arena panels forge heads hair armour gear body capture motion throw muscle cloth occlusion grip anim surface life arms legs strain fibers heroes stage hud'
const game = 'const desktopAssets10='+desktop+';\n'+order.split(' ').map(name => read('v10' + name + '.js')).join('\n\n')
  .replace('LION_PACKED_BYTES', () => fs.readFileSync(local('arena8/lion.bin'), 'base64'))
  .replace('LION_VIS_BYTES', () => fs.readFileSync(local('arena8/casts.bin'), 'base64'))
  .replace('/* MATERIAL_DETAIL_9 */', () => read('v10material.glsl'))
const [codeBefore, codeAfter] = splitOnce(game, '/* HERITAGE9 */')
new Function(codeBefore + '[]' + codeAfter)
const [head, rest] = splitOnce(read('v10.html'), '<!--ART-->')
const [middle, tail] = splitOnce(rest, '/*GAME*/')
const {images, three} = extractBase(baseFile)

// Write one image or mesh at a time. Only replace the previous release on success.
fs.mkdirSync(path.dirname(outFile), {recursive: true})
const tmp = outFile + '.' + process.pid + '.tmp'
const hash = crypto.createHash('sha256')
let size = 0
const fd = fs.openSync(tmp, 'wx')
function write(part) {
  const data = Buffer.isBuffer(part) ? part : Buffer.from(part)
  fs.writeFileSync(fd, data)
  hash.update(data)
  size += data.length
}
function emit() {
  write(head)
  for (const image of images) {
    write(image)
    write('\n')
  }
  write('<img hidden id="material9" alt="" src="data:image/webp;base64,')
  write(fs.readFileSync(local('matter9/atlas.webp'), 'base64'))
  write('">\n')
  if(!desktop)for (const id of roster) if (ids.has(id)) {
    for (const map of maps) {
      write('<script type="application/octet-stream" id="asset9-' + id + map + '">')
      write(fs.readFileSync(mapFile(id, map), 'base64'))
      write('</script>\n')
    }
  }
  write(three)
  write(middle)
  write(codeBefore)
  write('[')
  for (const id of roster) {
    if (id !== '0') write(',')
    if (!ids.has(id)) {
      write('null')
      continue
    }
    const rig = JSON.parse(fs.readFileSync(rigFile(id), 'utf8'))
    if (!rig || typeof rig !== 'object' || Array.isArray(rig)) throw Error('Invalid fighter ' + id)
    write(JSON.stringify(rig).replace(/</g, '\\u003c'))
  }
  write(']')
  write(codeAfter)
  write(tail)
}
try {
  try { emit() } finally { fs.closeSync(fd) }
  fs.renameSync(tmp, outFile)
} catch (error) {
  fs.rmSync(tmp, {force: true})
  throw error
}
console.log(outFile, size, 'bytes, 42 images,', desktop?0:ids.size * maps.length, 'lazy maps, SHA256', hash.digest('hex'))
