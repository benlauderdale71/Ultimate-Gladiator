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
const test=(expected,pattern,root=base,...options)=>{
 const result=spawnSync(process.env.ComSpec,['/d','/c','Play-Gladiators.cmd',...options,'--check'],{cwd:root,encoding:'utf8',windowsHide:true,timeout:30000})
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
 const next=dir+'Q12'
 fs.cpSync(dir,next,{recursive:true})
 fs.writeFileSync(path.join(next,'build.txt'),'QualityPreview / Q12-27Dec')
 test(0,/Q12-27Dec/)
 fs.writeFileSync(path.join(next,'GameAssembly.dll'),'')
 test(1,/GameAssembly.dll/)
 const latest=dir+'Q13'
 fs.cpSync(dir,latest,{recursive:true})
 fs.writeFileSync(path.join(latest,'build.txt'),'QualityPreview / Q13c-27Dec')
 test(0,/Q13c-27Dec/)
 const current=dir+'Q14'
 fs.cpSync(dir,current,{recursive:true})
 fs.writeFileSync(path.join(current,'build.txt'),'QualityPreview / Q14-27Dec')
 test(0,/Q14-27Dec/)
 test(0,/Q13c-27Dec/,base,"--q13")
 test(0,/Q14-27Dec/,base,"--q14")
 fs.unlinkSync(path.join(latest,'build.txt'))
 test(0,/Q14-27Dec/)
 fs.writeFileSync(path.join(latest,'build.txt'),'QualityPreview / Q13c-27Dec')
 fs.writeFileSync(path.join(current,models[0]),'')
 test(1,/Missing or empty/,base,"--q14")
 fs.unlinkSync(path.join(current,'build.txt'))
 test(1,/build.txt/,base,"--q14")
 test(0,/Q13c-27Dec/)
 {
 const eighteen=dir+'Q18'
 fs.cpSync(dir,eighteen,{recursive:true})
 fs.writeFileSync(path.join(eighteen,'build.txt'),'QualityPreview / Q18-28Dec')
 test(0,/Q18-28Dec/)
 const nineteen=dir+'Q19'
 fs.cpSync(dir,nineteen,{recursive:true})
 fs.writeFileSync(path.join(nineteen,'build.txt'),'QualityPreview / Q19-28Dec')
 test(0,/Q19-28Dec/)
 test(0,/Q19-28Dec/,base,"--q19")
 test(0,/Q18-28Dec/,base,"--q18")
 const revision=dir+'Q19b'
 fs.cpSync(dir,revision,{recursive:true})
 fs.writeFileSync(path.join(revision,'build.txt'),'QualityPreview / Q19b-28Dec')
 test(0,/Q19b-28Dec/)
 test(0,/Q19b-28Dec/,base,"--q19")
 const twenty=dir+'Q20'
 fs.cpSync(dir,twenty,{recursive:true})
 fs.writeFileSync(path.join(twenty,'build.txt'),'QualityPreview / Q20-28Dec')
 test(1,/Reserve/,base,"--q20")
 fs.cpSync(path.join(twenty,stream,'Expansion'),path.join(twenty,stream,'Reserve'),{recursive:true})
 test(0,/Q20-28Dec/)
 test(0,/Q20-28Dec/,base,"--q20")
 test(0,/Q19b-28Dec/,base,"--q19")
 const twentyB=dir+'Q20b'
 fs.cpSync(twenty,twentyB,{recursive:true})
 fs.writeFileSync(path.join(twentyB,'build.txt'),'QualityPreview / Q20b-28Dec')
 test(0,/Q20b-28Dec/)
 test(0,/Q20b-28Dec/,base,"--q20")
 fs.writeFileSync(path.join(twentyB,models[93].replace('Expansion','Reserve')),'')
 test(1,/Reserve/)
 fs.unlinkSync(path.join(twentyB,'build.txt'))
 test(0,/Q20-28Dec/)
 fs.unlinkSync(path.join(twenty,'build.txt'))
 test(0,/Q19b-28Dec/)
 fs.unlinkSync(path.join(revision,'build.txt'))
 test(0,/Q19-28Dec/)
 fs.unlinkSync(path.join(nineteen,'build.txt'))
 test(0,/Q18-28Dec/)
 fs.writeFileSync(path.join(eighteen,models[0]),'')
 test(1,/Missing or empty/,base,"--q18")
 fs.unlinkSync(path.join(eighteen,'build.txt'))
 test(1,/build.txt/,base,"--q18")
 }
 {
 const next=dir+'Q17b'
 fs.cpSync(dir,next,{recursive:true})
 fs.writeFileSync(path.join(next,'build.txt'),'QualityPreview / Q17b-28Dec')
 test(0,/Q17b-28Dec/)
 test(0,/Q17b-28Dec/,base,"--q17")
 fs.unlinkSync(path.join(latest,'build.txt'))
 test(0,/Q17b-28Dec/)
 fs.writeFileSync(path.join(latest,'build.txt'),'QualityPreview / Q13c-27Dec')
 fs.writeFileSync(path.join(next,models[0]),'')
 test(1,/Missing or empty/,base,"--q17")
 fs.unlinkSync(path.join(next,'build.txt'))
 test(1,/build.txt/,base,"--q17")
 }
 const sixteen=dir+'Q16'
 fs.cpSync(dir,sixteen,{recursive:true})
 fs.writeFileSync(path.join(sixteen,'build.txt'),'QualityPreview / Q16-28Dec')
 test(0,/Q16-28Dec/)
 test(0,/Q16-28Dec/,base,"--q16")
 fs.unlinkSync(path.join(latest,'build.txt'))
 test(0,/Q16-28Dec/)
 fs.writeFileSync(path.join(latest,'build.txt'),'QualityPreview / Q13c-27Dec')
 fs.writeFileSync(path.join(sixteen,models[0]),'')
 test(1,/Missing or empty/,base,"--q16")
 fs.unlinkSync(path.join(sixteen,'build.txt'))
 test(1,/build.txt/,base,"--q16")
 const trial=dir+'Q15'
 fs.cpSync(dir,trial,{recursive:true})
 fs.writeFileSync(path.join(trial,'build.txt'),'QualityPreview / Q15-28Dec')
 test(0,/Q15-28Dec/)
 test(0,/Q15-28Dec/,base,"--q15")
 fs.unlinkSync(path.join(latest,'build.txt'))
 test(0,/Q15-28Dec/)
 fs.writeFileSync(path.join(latest,'build.txt'),'QualityPreview / Q13c-27Dec')
 fs.writeFileSync(path.join(trial,models[0]),'')
 test(1,/Missing or empty/,base,"--q15")
 fs.unlinkSync(path.join(trial,'build.txt'))
 test(1,/build.txt/,base,"--q15")
 fs.writeFileSync(path.join(latest,models[0]),'')
 test(1,/Missing or empty/)
 if(process.argv.includes('--installed'))test(0,/114 fighter files/,process.cwd())
 console.log('Launcher preflight passed. Missing stamp, wrong edition, valid edition, empty DLL and six empty model files checked.')
}finally{
 fs.rmSync(base,{recursive:true,force:true})
}
