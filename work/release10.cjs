'use strict'
// node work/release10.cjs [all|classic|1,3,...] [output.html]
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
const compact = process.argv[2]==='classic'
const folder = process.argv[2]==='folder'
if(folder&&desktop)throw Error('Choose either PC10 or the offline folder build')
const outFile = process.argv[3] || (folder?local('../outputs/Gladiators-Folder/index.html'):null) || (compact?local('../outputs/Gladiators-Classic.html'):null) || (desktop?local('ten/Game/index.html'):version(10))
const arg = process.argv[2]?.trim() || 'all'
const roster = Array.from({length: 20}, (_, i) => String(i))
const ids = new Set(compact?[]:arg === 'all' || folder ? roster : arg.split(',').map(s => s.trim()))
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
const order = 'mapping base spec combat draw effects menu arena panels forge heads hair armour gear body capture motion throw muscle cloth occlusion grip anim surface life arms lasts legs strain fibers dress heroes stage hud'
const motionStyles = require('../Unity/Assets/Resources/MovementStyles.json').styles
if(motionStyles.length!==20)throw Error("Movement roster")
const cuts=require('../Unity/Assets/Resources/Patterns.json').kits
// Use the same per-fighter movement keys and sleeve cuts as the Windows
// renderer. Fail the assembly if an author adds a malformed performance.
const armSource=read('../Unity/Assets/Scripts/ArmDress.cs')
const motionSource=read('../Unity/Assets/Scripts/StrikePerformance.cs')
const cuffs=Array.from(armSource.matchAll(/new ArmDress\((\d+),(\d+),(\d+),"([0-9a-f]{6})"\)/g),m=>[+m[1],+m[2],+m[3],m[4]])
const actions=Array.from(motionSource.matchAll(/new Sequence\((.*)\)/g),m=>Array.from(m[1].matchAll(/PoseKey\(([^)]*)\)/g),a=>a[1].split(',').map(Number)))
if(cuffs.length!==20||actions.length!==20||actions.some(a=>a.length!==4||a.some(p=>p.length!==4||!p.every(Number.isFinite))))throw Error('Incomplete sleeve or strike profile')
cuts.forEach((p,i)=>{p.arm=cuffs[i];p.actions=actions[i]})
const outfits=roster.map(i=>fs.readFileSync(local('wardrobe10/'+i+'.bin')).toString('base64'))
const bolts=fs.readFileSync(local('../Unity/Assets/Resources/Loom.bytes'))
const webBolt=Buffer.alloc(256*256*6*4)
for(let y=0;y<256*6;y++)for(let x=0;x<256;x++)for(let c=0;c<4;c++){
 let value=0
 for(let j=0;j<4;j++)for(let i=0;i<4;i++)value+=bolts[((4*y+j)*1024+4*x+i)*4+c]
 webBolt[(y*256+x)*4+c]=Math.round(value/16)
}
const dress=folder?'const patterns10='+JSON.stringify(cuts)+',suitData10=Array(20).fill(null);let loomData10=null;\n':'const patterns10='+JSON.stringify(cuts)+',suitData10='+JSON.stringify(outfits)+',loomData10="'+webBolt.toString('base64')+'";\n'
const game = dress+'const gaitStyles10='+JSON.stringify(motionStyles)+';\nconst desktopAssets10='+desktop+';\n'+order.split(' ').map(name => read('v10' + name + '.js')).join('\n\n')
  .replace('/* STRIKE_LIBRARY */',()=> 'Object.assign(motionTakes,'+JSON.stringify(require('./unity/WebStrikes.cjs')(actions))+');')
  .replace('LION_PACKED_BYTES', () => fs.readFileSync(local('arena8/lion.bin'), 'base64'))
  .replace('LION_VIS_BYTES', () => fs.readFileSync(local('arena8/casts.bin'), 'base64'))
  .replace('/* MATERIAL_DETAIL_9 */', () => read('v10material.glsl'))
// Local script packs work under file:// without a server, cross-origin
// image textures or relaxed browser security. Publish the index last.
const packs=[],kits=[]
const surfaces={}
let loom,publish
if(folder){
  const dir=path.join(path.dirname(outFile),'fighters')
  fs.mkdirSync(dir,{recursive:true})
  publish=function(prefix,data){
    const name=prefix+'-'+crypto.createHash('sha256').update(data).digest('hex').slice(0,16)+'.js'
    const file=path.join(dir,name)
    if(!fs.existsSync(file)||fs.readFileSync(file,'utf8')!==data){
      const scratch=file+'.'+process.pid+'.tmp'
      fs.writeFileSync(scratch,data,{flag:'wx'})
      fs.renameSync(scratch,file)
    }
    return 'fighters/'+name
  }
  loom=publish('loom','window.installWeave10("'+webBolt.toString('base64')+'")')
  for(const id of roster){
    kits.push(publish('kit-'+id,'window.installKit10('+id+',"'+outfits[id]+'")'))
    const rig=JSON.parse(fs.readFileSync(rigFile(id),'utf8'))
    if(!rig?.joints?.length)throw Error('Invalid rig '+id)
    const bytes=maps.map(m=>fs.readFileSync(mapFile(id,m),'base64'))
    const data='window.installFighter10('+id+','+JSON.stringify(rig)+','+JSON.stringify(bytes)+')'
    packs.push(publish(id,data))
  }
}
const [codeBefore, codeAfter] = splitOnce(game.replace('/* FIGHTER_PACKS */',folder?
  'const packNames10='+JSON.stringify(packs)+',kitNames10='+JSON.stringify(kits)+',loomName10='+JSON.stringify(loom)+',kitLengths10='+JSON.stringify(outfits.map(s=>s.length))+';\n'+read('v10packs.js'):''), '/* HERITAGE9 */')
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
  write(compact?head.replace('Reading the offline game. Keep this tab open.','Reading the classic edition.').replace('Twenty Warriors','Classic · Twenty Warriors'):head)
  for (const image of images) {
    // Artwork outside the selector is only needed in illustrated fights.
    // Use same-folder scripts, keeping data URLs for canvas export on file://.
    const tag=folder?image.toString('ascii'):''
    const match=tag.match(/id="art(\d+)"/)
    const surface=tag.match(/id="(skinAtlas|reliefAtlas|bronze|rough|bump)"/)
    if(surface){
      const id=surface[1],url=tag.match(/src="(data:image\/[^"]+)"/)
      if(!url)throw Error('Missing surface '+id)
      surfaces[id]=url[1]
      write('<img hidden id="'+id+'" alt="">')
    }else if(match && (+match[1]<20||+match[1]>=26)){
      const id=Number(match[1]),url=tag.match(/src="(data:image\/[^"]+)"/)
      if(!url)throw Error('Missing sprite '+id)
      const text='window.installCel10('+id+','+JSON.stringify(url[1])+')'
      const part=crypto.createHash('sha256').update(text).digest('hex').slice(0,16)
      const name='fighters/cel-'+id+'-'+part+'.js',file=path.join(path.dirname(outFile),name)
      if(!fs.existsSync(file)||fs.readFileSync(file,'utf8')!==text){
        const temp=file+'.'+process.pid+'.tmp'
        fs.writeFileSync(temp,text,{flag:'wx'})
        fs.renameSync(temp,file)
      }
      write('<img hidden id="art'+id+'" data-cel="'+name+'">')
    }else write(image)
    write('\n')
  }
  const atlas=fs.readFileSync(local('matter9/atlas.webp'),'base64')
  if(folder){
    if(Object.keys(surfaces).length!==5)throw Error('Missing common surface maps')
    surfaces.material9='data:image/webp;base64,'+atlas
    const src=publish('surfaces','window.installSurfaces10('+JSON.stringify(surfaces)+')')
    write('<img hidden id="material9" alt="" data-surfaces="'+src+'">\n')
  }else write('<img hidden id="material9" alt="" src="data:image/webp;base64,'+atlas+'">\n')
  if(!desktop&&!folder)for (const id of roster) if (ids.has(id)) {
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
    if (folder||!ids.has(id)) {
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
console.log(outFile, size, 'bytes, 42 images,', folder||desktop?0:ids.size * maps.length, 'lazy maps, SHA256', hash.digest('hex'))
