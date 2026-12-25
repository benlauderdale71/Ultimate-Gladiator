// Read the main Unity editor's posture review. The rig-derived inventory
// and the intended handling for each publication are independent checks.
const assert=require('node:assert/strict');
const fs=require('node:fs'),path=require('node:path');
const assets=path.join(__dirname,'../../../Unity/Assets');
const roster=JSON.parse(fs.readFileSync(path.join(assets,'Resources/Bloodlines.json'),'utf8')).entries;
const expected=new Map();
for(const [grip,ids] of Object.entries({
    brace:[1,2,8,11,12,41],
    crossbar:[3,4,9],
    central:[6,13,22,37,101],
    loops:[19,21,30],
    suspension:[31,32,33,103,104,110,111,114],
    stave:[36]
})){
    for(const n of ids){
        assert(!expected.has(n),'Duplicate shield '+n);
        expected.set(n,grip);
    }
}
assert.equal(roster.length,114);
assert.equal(expected.size,26);
const equipped=roster.filter(e=>[0,3,4,6,7,8,17].includes(e.rig)&&!e.strikes?.length);
assert.deepEqual(new Set(equipped.map(e=>e.number)),new Set(expected.keys()));
console.log('Checked shield inventory against all 114 roster entries. Expected 26 boards.');
const arg=process.argv.slice(2).find(a=>!a.startsWith('--'));
if(!arg){
    console.log('Inventory only. Pass a shields.csv file to check live poses.');
    process.exit(0);
}
const text=fs.readFileSync(arg,'utf8').replace(/^\uFEFF/,'').trim().split(/\r?\n/);
assert.equal(text.shift(),'Number,Clip,Sample,Grip,WidthM,HeightM,PalmOffsetMm,BandOffsetMm,WristToElbow');
const read=new Map(),unique=new Set();
const faults=[];
let worstPalm=0,worstBand=0,braces=0;
for(const row of text){
    const fields=row.split(',');
    assert.equal(fields.length,9);
    const grip=fields[3];
    const [n,clip,sample,,w,h,palm,miss,station]=fields.map(Number);
    const key=n+'/'+clip+'/'+sample;
    assert(!unique.has(key),'Duplicate pose '+key);
    unique.add(key);
    assert.equal(grip,expected.get(n),'Incorrect hardware '+key);
    const values=[n,clip,sample,w,h,palm,miss,station];
    assert(values.every(Number.isFinite)&&w>0&&h>0&&palm>=0&&miss>=0,'Invalid measurement '+key);
    if(grip==='suspension')assert.equal(w,h,'Stretched Plains shield '+key);
    if(grip==='stave'||grip==='crossbar'||n===6||n===37)assert(h>w,'Wrong long board '+key);
    if(n===9)assert(w===.468&&h===.836,'Wrong Chertsey dimensions '+key);
    if(grip==='brace'){
        braces++;
        // The wrist and elbow segment must run through the centre of
        // the fitted strap. The arch has an internal radius of 69–76 mm.
        if(station<=0||station>=1||miss>2)faults.push(key+' strap offset '+miss+' mm at '+station);
        worstBand=Math.max(worstBand,miss);
    }else assert(miss===0&&station===0);
    worstPalm=Math.max(worstPalm,palm);
    if(palm>2)faults.push(key+' hand offset '+palm+' mm');
    read.set(n,(read.get(n)||0)+1);
}
assert(read.size>0,'No measured shields');
if(!process.argv.includes('--partial'))assert.deepEqual(new Set(read.keys()),new Set(expected.keys()));
console.log(read.size+' fighters, '+unique.size+' poses, '+braces+' braced poses. Maximum offsets in mm, hand '+worstPalm+', band '+worstBand+'.');
assert(!faults.length, faults.length+' shield failures. '+faults.slice(0,12).join(', '));
