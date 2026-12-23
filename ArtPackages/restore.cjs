'use strict';
const fs = require('node:fs'), path = require('node:path'), crypto = require('node:crypto');
const manifest = require('./manifest.json');
for (const item of manifest) {
  const hash = crypto.createHash('sha256');
  const review = item.family === 'review';
  const output = path.resolve(__dirname, review ? '../Unity' : '../outputs/ArtPackages', item.filename);
  const write = !process.argv.includes('--check') && !fs.existsSync(output);
  if (write) fs.mkdirSync(path.dirname(output), {recursive:true});
  const tmp = output + '.partial';
  const fd = write ? fs.openSync(tmp, 'wx') : null;
  try {
    for (const part of item.parts) {
      const data = fs.readFileSync(path.join(__dirname,part));
      hash.update(data);
      if (write) fs.writeFileSync(fd,data);
    }
    if (hash.digest('hex') !== item.sha256) throw Error('Archive mismatch for '+item.filename);
  } finally { if (write) fs.closeSync(fd); }
  if (write) fs.renameSync(tmp,output);
  if (fs.existsSync(output) && crypto.createHash('sha256').update(fs.readFileSync(output)).digest('hex') !== item.sha256)
    throw Error('Existing output differs, left untouched: '+output);
  console.log('Verified',item.filename);
}
