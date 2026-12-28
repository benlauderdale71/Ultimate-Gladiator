'use strict'
// Read-only package identity evidence. It does not qualify rendering, verify
// authorship, or substitute for the launcher's roster/completeness check.
// Run capture before/after a timed session, with output outside the package:
//   node work/unity/tests/CheckPackageIdentity.cjs capture Unity/Builds/QualityPreviewQ20d "QualityPreview / Q20d-28Dec" > Q20d-package.json
//   node work/unity/tests/CheckPackageIdentity.cjs compare PC1-package.json PC2-package.json
const fs = require('node:fs')
const fsp = fs.promises
const path = require('node:path')
const crypto = require('node:crypto')
const assert = require('node:assert/strict')

const VERSION = 'gladiators-package-v1'
const sha = data => crypto.createHash('sha256').update(data).digest('hex')
const order = (a, b) => a < b ? -1 : a > b ? 1 : 0
const digest = files => sha(JSON.stringify(files))
const signature = s => [s.dev, s.ino, s.size, s.mtimeNs, s.ctimeNs].join(':')
const relative = (root, file) => path.relative(root, file).split(path.sep).join('/')

async function list(root) {
    const out = []
    async function walk(dir) {
        for (const name of await fsp.readdir(dir)) {
            const file = path.join(dir, name)
            const stat = await fsp.lstat(file, { bigint: true })
            assert(!stat.isSymbolicLink(), 'Unexpected link: ' + relative(root, file))
            if (stat.isDirectory()) await walk(file)
            else {
                assert(stat.isFile(), 'Unexpected non-file: ' + relative(root, file))
                out.push({ file, name: relative(root, file), stat })
            }
        }
    }
    await walk(root)
    return out.sort((a, b) => order(a.name, b.name))
}

function validate(manifest) {
    assert(manifest && manifest.version === VERSION && Array.isArray(manifest.files), 'Invalid package manifest')
    assert(typeof manifest.stamp === 'string' && manifest.stamp.startsWith('QualityPreview / '), 'Missing preview stamp')
    const seen = new Set()
    let previous = ''
    for (const f of manifest.files) {
        assert(typeof f.path === 'string' && f.path && !f.path.includes('\\') &&
            !f.path.split('/').some(p => !p || p === '.' || p === '..' || p.includes(':')), 'Invalid relative path')
        assert(order(previous, f.path) < 0, 'Duplicate or unordered file: ' + f.path)
        previous = f.path
        const folded = f.path.toLowerCase()
        assert(!seen.has(folded), 'Case-insensitive path collision: ' + f.path)
        seen.add(folded)
        assert(typeof f.bytes === 'string' && /^(0|[1-9]\d*)$/.test(f.bytes) &&
            typeof f.sha256 === 'string' && /^[a-f0-9]{64}$/.test(f.sha256), 'Invalid file hash: ' + f.path)
    }
    const find = name => manifest.files.find(f => f.path === name && f.bytes !== '0')
    for (const name of ['build.txt', 'Gladiators.exe', 'UnityPlayer.dll', 'GameAssembly.dll'])
        assert(find(name), 'Missing or empty package file: ' + name)
    assert(typeof manifest.stampText === 'string' && manifest.stampText.trim() === manifest.stamp, 'Stamp text mismatch')
    const stampBytes = Buffer.from(manifest.stampText, 'utf8')
    assert.equal(String(stampBytes.length), find('build.txt').bytes, 'Stamp byte count mismatch')
    assert.equal(sha(stampBytes), find('build.txt').sha256, 'Stamp file hash mismatch')
    assert(find('Gladiators_Data/data.unity3d') || find('Gladiators_Data/globalgamemanagers'),
        'Missing player data')
    assert.equal(manifest.packageSha256, digest(manifest.files), 'Manifest digest mismatch')
    return manifest
}

async function capture(folder, expected) {
    assert(typeof expected === 'string' && /^QualityPreview \/ \S+$/.test(expected),
        'Supply the exact expected preview stamp, without the timestamp')
    const root = await fsp.realpath(folder)
    const before = await list(root)
    const files = []
    let stamp, stampText
    for (const { file, name, stat } of before) {
        const handle = await fsp.open(file, 'r')
        try {
            assert.equal(signature(await handle.stat({ bigint: true })), signature(stat), 'File replaced: ' + name)
            const h = crypto.createHash('sha256')
            let bytes = 0n
            if (name === 'build.txt') {
                assert(stat.size <= 4096n, 'Unexpected stamp size')
                const data = await handle.readFile()
                bytes = BigInt(data.length)
                h.update(data)
                stampText = data.toString('utf8')
                stamp = stampText.trim()
            } else {
                for await (const data of handle.createReadStream({ autoClose: false })) {
                    bytes += BigInt(data.length)
                    h.update(data)
                }
            }
            assert.equal(bytes, stat.size, 'File size changed: ' + name)
            assert.equal(signature(await handle.stat({ bigint: true })), signature(stat), 'File changed: ' + name)
            files.push({ path: name, bytes: String(bytes), sha256: h.digest('hex') })
        } finally {
            await handle.close()
        }
    }
    const after = await list(root)
    assert.deepEqual(after.map(x => [x.name, signature(x.stat)]),
        before.map(x => [x.name, signature(x.stat)]), 'Package changed during capture; retry with the player closed')
    assert(stamp, 'Missing build.txt')
    assert.equal(stamp.split('  ', 1)[0], expected, 'Unexpected installed build stamp')
    return validate({ version: VERSION, stamp, stampText, packageSha256: digest(files), files })
}

function compare(a, b) {
    validate(a); validate(b)
    assert.equal(a.stamp, b.stamp, 'Different build stamps')
    assert.equal(a.packageSha256, b.packageSha256, 'Different package contents')
    return { identical: true, stamp: a.stamp, packageSha256: a.packageSha256, files: a.files.length }
}

module.exports = { capture, compare }
if (require.main === module) {
    const [action, first, second, extra] = process.argv.slice(2)
    ;(async () => {
        assert(first && second && !extra, 'Use capture <folder> <exact stamp> or compare <manifest1> <manifest2>')
        let result
        if (action === 'capture') result = await capture(first, second)
        else if (action === 'compare') {
            result = compare(JSON.parse(await fsp.readFile(first, 'utf8')), JSON.parse(await fsp.readFile(second, 'utf8')))
        } else throw Error('Unknown operation: ' + action)
        console.log(JSON.stringify(result, null, 2))
    })().catch(e => { console.error(e.message); process.exitCode = 1 })
}
