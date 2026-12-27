// Windows only. Run with an optional --installed to check a packaged player.
// The test never launches the application or modifies its files.
const fs=require('node:fs'),os=require('node:os'),path=require('node:path')
const {spawnSync}=require('node:child_process'),assert=require('node:assert/strict')
if(process.platform!=='win32')throw Error('The launcher requires Windows')
const entries=JSON.parse(fs.readFileSync('Unity/Assets/Resources/Bloodlines.json')).entries
const base=fs.mkdtempSync(path.join(os.tmpdir(),'Gladiators launcher '))
const dir=path.join(base,'Unity/Builds/QualityPreview')
const data='Gladiators_Data/',stream=data+'StreamingAssets/'
const models=entries.filter(f=>f.bespoke).map(f=>stream+'Expansion/'+f.number+'.bytes')
const originals=Array.from({length:20},(_,i)=>stream+'Fighters/'+(i===1?'samurai':i===3?'viking':i)+'.glb')
const files=['Gladiators.exe','UnityPlayer.dll','GameAssembly.dll',data+'data.unity3d',...originals,...models]
const test=(expected,pattern,root=base)=>{
 const result=spawnSync(process.env.ComSpec,['/d','/c','Play-Gladiators.cmd','--check'],{cwd:root,encoding:'utf8',windowsHide:true,timeout:30000})
 assert.equal(result.status,expected,String(result.stdout)+result.stderr)
 assert.match(result.stdout,pattern)
}
try{
 fs.copyFileSync('Play-Gladiators.cmd',path.join(base,'Play-Gladiators.cmd'))
 for(const file of files){
   const dst=path.join(dir,file)
   fs.mkdirSync(path.dirname(dst),{recursive:true});fs.writeFileSync(dst,'test fixture')
 }
 const stamp=path.join(dir,'build.txt')
 test(1,/build.txt/)
 fs.writeFileSync(stamp,'CombatPreview / fixture')
 test(1,/Expected the QualityPreview/)
 fs.writeFileSync(stamp,'QualityPreview / fixture')
 test(0,/114 fighter files/)
 for(const file of ['GameAssembly.dll',originals[0],originals[1],originals[3],originals[19],models[0],models[models.length-1]]){
   const dst=path.join(dir,file)
   fs.writeFileSync(dst,'')
   test(1,new RegExp(path.basename(dst)))
   fs.writeFileSync(dst,'test fixture')
 }
 if(process.argv.includes('--installed'))test(0,/114 fighter files/,process.cwd())
 console.log('Launcher preflight passed. Missing stamp, wrong edition, valid edition, empty DLL and six empty model files checked.')
}finally{
 fs.rmSync(base,{recursive:true,force:true})
}
