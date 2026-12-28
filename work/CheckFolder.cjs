// Requires CHROME, playwright-core and the two Detailed builds.
// Exercise the actual local-file path, including missing optional assets.
const {chromium}=require('playwright-core')
const assert=require('node:assert/strict')
const {pathToFileURL,fileURLToPath}=require('node:url')
const fs=require('node:fs')
const path=require('node:path')
const folder='Gladiators-Folder/index.html'
async function check(browser,edition,missing=false){
  const page=await browser.newPage()
  const errors=[],files=new Set()
  page.on('pageerror',e=>errors.push(e.message.slice(0,160)))
  page.on('request',request=>{
    if(request.url().startsWith('file:'))files.add(fileURLToPath(request.url()))
  })
  if(missing)await page.route(missing==='kit'?'**/fighters/kit-*.js':'**/fighters/*.js',route=>route.abort())
  const index=path.resolve('outputs',edition)
  const start=Date.now()
  await page.goto(pathToFileURL(index).href,{waitUntil:'domcontentloaded',timeout:120000})
  await page.waitForFunction(()=>typeof opened8!=='undefined'&&opened8)
  const original=await page.evaluate(()=>pick)
  await page.keyboard.press('ArrowRight')
  await page.waitForFunction(id=>pick!==id,original)
  console.log(edition,missing?'missing '+missing:'normal','first input ms',Date.now()-start,
    'index',fs.statSync(index).size,'files requested by input',files.size,
    'bytes',Array.from(files,f=>fs.statSync(f).size).reduce((a,b)=>a+b,0))
  if(edition===folder){
    if(!missing)await page.waitForTimeout(600)
    assert.equal(files.size,1,'Speculative fighter downloads while browsing')
    assert.ok(await page.evaluate(()=>surfaceIds10.every(id=>!document.getElementById(id).src)))
    const flags=await page.evaluate(async()=>{
      const forge=makeForge(THREE),mat=forge.shader.clone()
      forge.dress(mat,0)
      const values=()=>[mat.uniforms.haveWork.value,mat.uniforms.materialMaps.value]
      const initial=values()
      await requestSurfaces10()
      return [...initial,...values()]
    })
    assert.deepEqual(flags,missing==='all'?[0,0,0,0]:[0,0,1,1])
    if(missing){
      await page.evaluate(()=>requestFighter10(pick))
      await page.waitForFunction(()=>!document.querySelector('#packNotice').hidden)
      await page.keyboard.press('Enter')
      await page.waitForFunction(()=>['fight','intro'].includes(mode))
    }else{
      assert.ok(await page.evaluate(()=>!loomData10&&!suitData10.some(Boolean)))
      for(let id=0;id<20;id++){
        await page.evaluate(i=>requestFighter10(i),id)
        await page.waitForFunction(i=>heritage9[i]?.joints?.length>0,id)
        const profile=await page.evaluate(async i=>{
          const imgs=heroMaps9(i)
          await Promise.all(imgs.map(im=>im.decode()))
          return [JSON.stringify(heritage9[i]).length,imgs.length,imgs.every(im=>im.naturalWidth>0),imageShelf9.size,suitData10[i].length,loomData10.length]
        },id)
        const data=JSON.parse(fs.readFileSync('work/heroes9/'+id+'.json','utf8'))
        assert.deepEqual(profile.slice(0,3),[JSON.stringify(data).length,3,true])
        assert.ok(profile[3]<=3)
        assert.equal(profile[4],fs.readFileSync('work/wardrobe10/'+id+'.bin','base64').length)
        assert.equal(profile[5],2097152)
      }
      await page.waitForFunction(()=>surfaceIds10.every(id=>document.getElementById(id).naturalWidth>0))
      assert.equal(files.size,43)
      await page.keyboard.press('g')
      await page.waitForFunction(()=>!show3&&[pick,rival].every(i=>art[i].naturalWidth&&art[26+Math.floor(i/3)].naturalWidth))
      await page.evaluate(async()=>{
        for(let i=0;i<33;i++)if(i<20||i>=26)requestCel10(i)
      })
      await page.waitForFunction(()=>art.every(i=>i.naturalWidth>0))
      assert.equal(files.size,70)
      await page.keyboard.press('g')
      await page.waitForFunction(()=>show3)
      console.log('Illustrated view and return passed. All 27 original sheets decoded.')
      const evicted=await page.evaluate(()=>{
        if(packMaps10.some(Boolean)||heritage9.filter(Boolean).length>3||suitData10.filter(Boolean).length>3)throw Error('Source packs retained')
        const i=heritage9.findIndex(v=>!v)
        requestFighter10(i)
        return i
      })
      await page.waitForFunction(i=>heritage9[i]?.joints?.length>0,evicted)
      await page.evaluate(async i=>{
        await Promise.all(heroMaps9(i).map(img=>img.decode()))
        if(!heroMaps9(i).every(img=>img.naturalWidth>0))throw Error('Reload lost texture data')
      },evicted)
      console.log('Eviction and return passed',evicted)
      console.log('20 rigs and 60 texture decodes. Cache stays at three or fewer.')
    }
  }
  assert.deepEqual(errors,[])
  await page.close()
}
;(async()=>{
  const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME})
  try{
    if(!process.argv.includes('--folder-only'))await check(browser,'Gladiators-Bloodlines-of-War-v0.10.html')
    await check(browser,folder)
    await check(browser,folder,'all')
    await check(browser,folder,'kit')
  }finally{await browser.close()}
})().catch(error=>{console.error(error);process.exitCode=1})
