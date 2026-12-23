// Run after the Windows player's -testRoster -uhdStills pass.
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const sharp = require('sharp');
const root = path.resolve(process.argv[2] || 'Unity/Builds/RosterPreview', 'Checks');
const read = file => fs.readFileSync(path.join(root, file), 'utf8').replace(/^\uFEFF/,'').trim().split(/\r?\n/);
const stills = [1,13,17,22,23,24,26,32,34,36,40,43,51,56,70,71,74,103,107];
async function check() {
    const [header, ...rows] = read('Contact.csv');
    const ids = new Set();
    assert.equal(header, 'number,grips,vertices,hand_mm,hand_clip,arm_mm,arm_clip,nearest_gap_mm');
    const errors = [];
    let grips=0, armed=0, samples=0, hand=0, arm=0, gap=0;
    for (const row of rows) {
        const fields = row.split(',');
        assert(fields.length===8 && fields.every(s => s.trim()!=='' && Number.isFinite(+s) && +s>=0),row);
        const [id,holds,vertices,handDepth,action,armDepth,armAction,distance] = fields.map(Number);
        assert(Number.isInteger(id) && id>0 && id<=114 && !ids.has(id),row);
        ids.add(id);
        assert(fs.statSync(path.join(root, 'Menu-'+id+'.jpg')).size>5000);
        if (id>=49 && id<=60) {
            assert.equal(holds+vertices,0, 'Unexpected weapon on '+id);
            continue;
        }
        armed++;
        assert(holds>=145 && vertices>=holds*100,'No contact coverage on '+id);
        grips+=holds;
        samples+=vertices;
        hand = Math.max(hand,handDepth);
        arm = Math.max(arm,armDepth);
        gap = Math.max(gap,distance);
        if (handDepth>0) errors.push({id,action,handDepth});
        if (armDepth>0) errors.push({id,armAction,armDepth});
        if (distance>1.5) errors.push({id,nearestPadGap:distance});
    }
    assert.equal(ids.size,114);
    assert.equal(armed,102);
    console.log({roster:ids.size,armed,grips,samples,hand,arm,gap,errors});
    if (process.argv.includes('--uhd')) {
        for (const id of stills) {
            const file = path.join(root,'UHD','Guard-'+id+'.png');
            const {width,height,format}=await sharp(file).metadata();
            assert(width===3840 && height===2160 && format==='png',file);
            const image=await sharp(file).resize(288,162).removeAlpha().raw().toBuffer();
            let pink=0, lit=0, dark=0;
            for(let p=0;p<image.length;p+=3) {
                const r=image[p],g=image[p+1],b=image[p+2];
                if(r>215 && b>210 && g<40)pink++;
                if(Math.max(r,g,b)>120)lit++;
                if(Math.max(r,g,b)<66)dark++;
            }
            assert(pink<80 && lit>800 && dark>800,'Bad render or missing shader in '+file);
        }
        console.log(stills.length+' rendered UHD frames checked');
    }
    if(errors.length)throw Error('Inspect listed hands or sleeves in the corresponding clips');
}
check().catch(e=>{console.error(e.message);process.exitCode=1;});
