'use strict'
const { test } = require('node:test')
const assert = require('node:assert/strict')
const fs = require('node:fs/promises')
const os = require('node:os')
const path = require('node:path')
const { capture, compare } = require('./CheckPackageIdentity.cjs')
const expected = 'QualityPreview / Q20d-28Dec'
const stamp = expected + '  2026-12-28 20:00 UTC\n'

async function fixture(t) {
    const root = await fs.mkdtemp(path.join(os.tmpdir(), 'glad-identity-'))
    t.after(() => fs.rm(root, { recursive: true, force: true }))
    const a = path.join(root, 'PC1', 'QualityPreviewQ20d')
    const b = path.join(root, 'PC2', 'QualityPreviewQ20d')
    await fs.mkdir(path.join(a, 'Gladiators_Data', 'StreamingAssets'), { recursive: true })
    for (const [name, value] of Object.entries({
        'Gladiators.exe': 'fake executable',
        'UnityPlayer.dll': 'fake Unity',
        'GameAssembly.dll': 'fake assembly',
        'build.txt': stamp,
        'Gladiators_Data/data.unity3d': 'fake data',
        'Gladiators_Data/StreamingAssets/one.bytes': 'asset A'
    })) await fs.writeFile(path.join(a, name), value)
    await fs.mkdir(path.dirname(b), { recursive: true })
    await fs.cp(a, b, { recursive: true })
    return { a, b }
}

test('identical packages on different paths, deterministic capture', async t => {
    const { a, b } = await fixture(t)
    const first = await capture(a, expected)
    assert.deepEqual(first, await capture(a, expected))
    assert.equal(compare(first, await capture(b, expected)).identical, true)
})

test('asset changed without changing its size or build stamp fails comparison', async t => {
    const { a, b } = await fixture(t)
    await fs.writeFile(path.join(b, 'Gladiators_Data/StreamingAssets/one.bytes'), 'asset B')
    const first = await capture(a, expected), second = await capture(b, expected)
    assert.throws(() => compare(first, second), /Different package contents/)
})

test('wrong stamp even in a correctly named folder is rejected', async t => {
    const { a } = await fixture(t)
    await fs.writeFile(path.join(a, 'build.txt'), stamp.replace('Q20d', 'Q20b'))
    await assert.rejects(capture(a, expected), /Unexpected installed build stamp/)
})

test('missing and empty core files fail; extra assets change the identity', async t => {
    const { a, b } = await fixture(t)
    const first = await capture(a, expected)
    await fs.writeFile(path.join(b, 'extra.bytes'), 'x')
    const second = await capture(b, expected)
    assert.throws(() => compare(first, second), /Different package contents/)
    await fs.unlink(path.join(b, 'UnityPlayer.dll'))
    await assert.rejects(capture(b, expected), /Missing or empty package file/)
    await fs.writeFile(path.join(b, 'UnityPlayer.dll'), '')
    await assert.rejects(capture(b, expected), /Missing or empty package file/)
})

test('changed stamp and tampered file list fail comparison', async t => {
    const { a, b } = await fixture(t)
    const first = await capture(a, expected)
    await fs.writeFile(path.join(b, 'build.txt'), stamp.replace('20:00', '20:01'))
    const second = await capture(b, expected)
    assert.throws(() => compare(first, second), /Different build stamps/)
    const tampered = JSON.parse(JSON.stringify(first))
    tampered.files[0].sha256 = '0'.repeat(64)
    assert.throws(() => compare(first, tampered), /Manifest digest mismatch/)
})

test('link in package is rejected rather than following external content', { skip: process.platform === 'win32' }, async t => {
    const { a, b } = await fixture(t)
    await fs.symlink(path.join(b, 'Gladiators.exe'), path.join(a, 'linked.exe'))
    await assert.rejects(capture(a, expected), /Unexpected link/)
})

test('modified stamp metadata without matching build.txt bytes is rejected', async t => {
    const { a } = await fixture(t)
    const first = await capture(a, expected)
    const tampered = JSON.parse(JSON.stringify(first))
    tampered.stamp = tampered.stamp.replace('Q20d', 'Q20c')
    tampered.stampText = tampered.stampText.replace('Q20d', 'Q20c')
    assert.throws(() => compare(tampered, tampered), /Stamp file hash mismatch/)
})

test('command line captures and compares exact packages, fails a mismatch', async t => {
    const { a, b } = await fixture(t)
    const { spawnSync } = require('node:child_process')
    const run = (...args) => spawnSync(process.execPath, [path.join(__dirname, 'CheckPackageIdentity.cjs'), ...args], { encoding: 'utf8' })
    const root = path.dirname(path.dirname(a))
    const ma = path.join(root, 'A.json'), mb = path.join(root, 'B.json')
    const cap = run('capture', a, expected)
    assert.equal(cap.status, 0, cap.stderr)
    await fs.writeFile(ma, cap.stdout)
    const same = run('capture', b, expected)
    assert.equal(same.status, 0, same.stderr)
    await fs.writeFile(mb, same.stdout)
    assert.equal(run('compare', ma, mb).status, 0)
    await fs.writeFile(path.join(b, 'GameAssembly.dll'), 'modified')
    const modified = run('capture', b, expected)
    assert.equal(modified.status, 0, modified.stderr)
    await fs.writeFile(mb, modified.stdout)
    const mismatch = run('compare', ma, mb)
    assert.equal(mismatch.status, 1)
    assert.match(mismatch.stderr, /Different package contents/)
})
