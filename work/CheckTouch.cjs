// Optional release check. Build both offline editions, provide playwright-core
// on the Node module path and set CHROME to a local Chromium executable.
// Run from the repository root with node work/CheckTouch.cjs.
const { chromium } = require('playwright-core')
const assert = require('node:assert/strict')
const { pathToFileURL } = require('node:url')
const path = require('node:path')
const editions = process.argv.includes('--folder-only')?['Gladiators-Folder/index.html']:['Gladiators-Classic.html', 'Gladiators-Bloodlines-of-War-v0.10.html']
if (process.argv.includes('--folder')) editions.push('Gladiators-Folder/index.html')
const screens = [[320,568], [390,844], [430,932], [360,650], [600,800], [768,1024], [568,320], [844,390], [1024,768]]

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
  // Check the published manual against the loaded build, including the
  // selectable techniques and routes. A valid web build can still ship
  // outdated advice if only the game data is checked.
  const manual = require('node:fs').readFileSync('Fighters.md','utf8')
  const rows = manual.split(/\r?\n/).filter(line => line.startsWith('| '))
    .slice(1).map(line => line.slice(1,-1).split('|').map(value => value.trim()))
  const actual = await page.evaluate(() => styles.map(s => [
    s.title, s.style, s.moves.join(' / '), s.distance.name, s.specialName,
    s.combos.map(c => c.keys.toUpperCase()).join(' or ')
  ]))
  assert.equal(rows.length,20)
  assert.deepEqual(rows,actual)
  console.log('Guide verified against 20 browser loadouts')
  const deck = page.locator('#touchDeck')
  const button = name => deck.getByRole('button', {name,exact:true})
  const tap = name => button(name).tap()
  const select = (name,id) => page.getByLabel(name,{exact:true}).selectOption(String(id))
  const picks = () => page.evaluate(() => [pick,rival])
  // Verify the actual accessible names on every role change. An unchanged
  // fighter or stale selector can otherwise look right on the default pair.
  for (let id=0;id<20;id++) {
    await select('Your fighter',id)
    await select('Opponent',(id+1)%20)
    await page.waitForFunction(i => pick===i && rival===(i+1)%20 &&
      document.querySelector('#touchBrief strong').textContent===portraitNames9[i] &&
      document.querySelector('#touchBrief span').textContent.includes(styles[i].distance.name) &&
      ['a','s','d'].every((key,k) =>
        document.querySelector('#touchDeck [data-key="'+key+'"]').getAttribute('aria-description')===styles[i].moves[k]),
      id)
    assert.deepEqual(await picks(),[id,(id+1)%20])
  }
  console.log('All 20 role pairs and live move descriptions verified')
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
  await page.waitForFunction(() => document.querySelector('#touchBrief strong').textContent===portraitNames9[pick])
  await checkLayout(page,'pick')
  await page.setViewportSize({width:390,height:844})
  await tap('Practice')
  await page.waitForFunction(() => mode === 'fight' && practice)
  await page.waitForFunction(()=>players[0].energy===100)
  await page.keyboard.press('q')
  await page.waitForFunction(()=>players[0].atk?.kind==='f')
  await page.keyboard.press('r')
  await page.evaluate(()=>{
    window.dispatchEvent(new KeyboardEvent('keydown',{key:'a',cancelable:true}))
    window.dispatchEvent(new Event('pagehide'))
  })
  assert(await page.evaluate(()=>pause&&!keys.a&&!players[0].queue.length))
  await tap('Resume')
  await page.waitForFunction(()=>!pause)
  console.log('PASS Q special and pagehide input cleanup')
  await page.waitForFunction(() => !document.querySelector('#touchVitals').hidden &&
    document.querySelector('#touchVitals').innerText.includes('HP') &&
    document.querySelector('#touchDeck [data-key="f"]').dataset.charge===String(Math.floor(players[0].energy)))
  await checkLayout(page,'play')
  assert(await page.evaluate(() => styles[pick].combos.every(c =>
    document.querySelector('#touchBrief span').textContent.includes(c.keys.toUpperCase().split('').join(' ')))))
  const moves = await page.evaluate(() => styles[pick].moves.slice(0,3))
  for (const [i,key] of ['A','S','D'].entries()) {
    assert.equal(await button(key).getAttribute('data-move'),moves[i])
    assert.equal(await button(key).getAttribute('aria-description'),moves[i])
  }
  await tap('Pause')
  await page.waitForFunction(() => pause && mode==='fight')
  const pausedTick=await page.evaluate(()=>t)
  await tap('Step')
  await page.waitForFunction(start=>t===start+1,pausedTick)
  await page.keyboard.press('.')
  await page.waitForFunction(start=>t===start+2,pausedTick)
  await tap('0.5x')
  await tap('Block')
  await page.waitForFunction(()=>trainSlow&&trainBlock&&pause)
  await tap('1x')
  await tap('Unblock')
  await page.waitForFunction(()=>!trainSlow&&!trainBlock&&pause)
  await checkLayout(page,'play')
  assert.equal(await page.evaluate(()=>t),pausedTick+2)
  console.log('PASS single-frame practice, speed, guard and paused layout')
  await tap('Resume')
  await page.waitForFunction(() => !pause)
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
  await input('touchStart',[right,strike])
  await page.waitForFunction(() => keys.arrowright && keys.d)
  await page.setViewportSize({width:390,height:844})
  await input('touchCancel',[])
  await page.waitForFunction(() => !keys.arrowright && !keys.d)
  if (!(await page.evaluate(() => pause))) {
    // Chromium may cancel all pointers before delivering the orientation
    // event. An explicit interruption must always release and pause play.
    await page.evaluate(() => window.dispatchEvent(new Event('blur')))
  }
  await page.waitForFunction(() => pause)
  assert.deepEqual(await held(),[false,false,0])
  await tap('Resume')
  await page.waitForFunction(() => !pause)
  console.log('PASS health and special meter, rotation release and interrupted play')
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
