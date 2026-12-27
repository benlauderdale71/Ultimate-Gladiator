// Optional release check. Build both offline editions, provide playwright-core
// on the Node module path and set CHROME to a local Chromium executable.
// Run from the repository root with node work/CheckTouch.cjs.
const { chromium } = require('playwright-core')
const assert = require('node:assert/strict')
const { pathToFileURL } = require('node:url')
const path = require('node:path')
const editions = ['Gladiators-Classic.html', 'Gladiators-Bloodlines-of-War-v0.10.html']
const screens = [[320,568], [390,844], [430,932], [568,320], [844,390], [1024,768]]

async function checkLayout(page, view) {
  for (const [width, height] of screens) {
    await page.setViewportSize({width, height})
    await page.waitForFunction(v => {
      const deck = document.querySelector('#touchDeck')
      return deck.dataset.view === v && deck.offsetHeight > 0
    }, view)
    await page.evaluate(() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done))))
    const result = await page.evaluate(() => {
      const stage = document.querySelector('#stage').getBoundingClientRect()
      const buttons = [...document.querySelectorAll('#touchDeck button,#touchDeck select')]
        .filter(b => !b.hidden).map(b => b.getBoundingClientRect())
      const overlaps = (a,b) => Math.min(a.bottom,b.bottom) - Math.max(a.top,b.top) > 1 &&
        Math.min(a.right,b.right) - Math.max(a.left,b.left) > 1
      return {
        count: buttons.length,
        fits: document.body.scrollWidth <= innerWidth && document.body.scrollHeight <= innerHeight + 1,
        outside: buttons.filter(b => b.left < -1 || b.right > innerWidth+1 || b.top < -1 || b.bottom > innerHeight+1).length,
        small: buttons.filter(b => b.height < 44 || b.width < 44).length,
        overlap: buttons.filter((b,i) => overlaps(b,stage) || buttons.slice(i+1).some(c => overlaps(b,c))).length
      }
    })
    console.log(view, width, height, result)
    assert(result.count >= 8 && result.fits && !result.outside && !result.small && !result.overlap)
  }
}

async function verify(browser, file) {
  const page = await browser.newPage({isMobile:true, hasTouch:true, viewport:{width:390,height:844}})
  const cdp = await page.context().newCDPSession(page)
  const errors = []
  page.on('pageerror', e => errors.push(e.message.slice(0,110)))
  await page.goto(pathToFileURL(path.resolve('outputs',file)).href, {timeout:120000})
  await page.waitForFunction(() => typeof mode === 'string' && document.querySelector('#touchDeck button'))
  console.log(file)
  const deck = page.locator('#touchDeck')
  const button = name => deck.getByRole('button', {name,exact:true})
  const tap = name => button(name).tap()
  const select = (name,id) => page.getByLabel(name,{exact:true}).selectOption(String(id))
  const picks = () => page.evaluate(() => [pick,rival])
  await select('Your fighter',3)
  await select('Opponent',4)
  assert.deepEqual(await picks(),[3,4])
  await select('Your fighter',4)
  assert.deepEqual(await picks(),[4,3])
  await select('Opponent',4)
  assert.deepEqual(await picks(),[3,4])
  await tap('Armory')
  await page.waitForFunction(() => modelView)
  await tap('Zoom')
  await tap('Pose')
  await tap('Roster')
  await page.waitForFunction(() => !modelView)
  await checkLayout(page,'pick')
  await tap('Practice')
  await page.waitForFunction(() => mode === 'fight' && practice)
  await checkLayout(page,'play')
  const point = async (name,id) => {
    const box = await button(name).boundingBox()
    return {x:box.x+box.width/2,y:box.y+box.height/2,id}
  }
  const input = (type,touchPoints) => cdp.send('Input.dispatchTouchEvent',{type,touchPoints})
  const held = () => page.evaluate(() => [
    !!keys.arrowright, !!keys.d, document.querySelectorAll('#touchDeck .active').length
  ])
  const right = await point('Right',1), strike = await point('D',2)
  await input('touchStart',[right])
  await input('touchStart',[right,strike])
  assert.deepEqual(await held(),[true,true,2])
  await input('touchCancel',[])
  await page.waitForFunction(() => !document.querySelector('#touchDeck .active'))
  assert.deepEqual(await held(),[false,false,0])
  for (const name of ['Left','Guard','Dash','Jump','A','S','D','Special','Range']) await tap(name)
  await tap('Pause')
  await page.waitForFunction(() => pause)
  await tap('Resume')
  await page.waitForFunction(() => !pause)
  await page.setViewportSize({width:844,height:390})
  await tap('Roster')
  await tap('Fight')
  await page.waitForFunction(() => ['intro','fight'].includes(mode) && !practice)
  assert.deepEqual(errors,[])
  console.log('PASS role swaps, two fingers, cancel, practice, resume, fight and layout')
  await page.close()
}

async function run() {
  const browser = await chromium.launch({
    executablePath:process.env.CHROME, headless:true, args:['--allow-file-access-from-files']
  })
  try {
    for (const file of editions) await verify(browser,file)
  } finally {
    await browser.close()
  }
}
run().catch(error => { console.error(error); process.exitCode=1 })
