'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const assets=path.resolve(__dirname,'../../../Unity/Assets');
const read=file=>fs.readFileSync(path.join(assets,file));
const resource=file=>read('Resources/'+file);
const field=resource('FieldPortrait.shader').toString(),portrait=resource('Portrait.cginc').toString();
const cast=resource('CastStudy.cginc').toString(),groom=read('Scripts/FighterFibres.cs').toString();
const clamp=(x,a=0,b=1)=>Math.min(b,Math.max(a,x));
function ramp(a,b,x){const t=clamp((x-a)/(b-a));return t*t*(3-2*t)}

// Validate that the handoff between consecutive pairs of mip samples
// is continuous even if the brighter and darker texels alternate.
assert.ok(cast.includes('1-smoothstep(.22,.98,lod)'));
assert.ok(cast.includes('lerp(courtLuma(wider),courtLuma(tone),smoothstep(.04,.96,lod))'));
function detail(lod,samples){
    const level=Math.floor(lod),wide=samples[level+1];
    const tone=samples[level]+(lod-level)*(wide-samples[level]);
    const sharp=clamp((tone-wide)/(.03+wide),-.5,.5)*(1-ramp(.22,.98,lod));
    const socket=wide+(tone-wide)*ramp(.04,.96,lod);
    return [sharp,1-ramp(.02,.124,socket),tone*(1+.56*sharp)];
}
let changes=0;
for(let mask=0;mask<32;mask++)for(const light of [.035,.089,.31,1.1]){
    const samples=Array.from({length:5},(_,i)=>(mask>>i)&1?light:.004);
    for(let level=1;level<=3;level++){
        const a=detail(level-1e-8,samples),b=detail(level+1e-8,samples);
        assert.ok(a.every((v,i)=>Math.abs(v-b[i])<1e-6));
        changes++;
    }
}
assert.ok(portrait.includes('3.25*clamp(4*light.x,-1,1)'));
const fill=x=>3.25*clamp(4*x,-1,1);
for(let i=-10000;i<10000;i++)assert.ok(Math.abs(fill(i/10000)-fill((i+1)/10000))<.001301);

// Test both repaired irises and normal eyes, including the fractional
// aperture values. The early return must leave all three masks unchanged.
assert.ok(field.includes('if(abs(p.x)>=17 || abs(p.z)>=17 || abs(p.y)>=10 || d>=8)return;'));
assert.ok(field.includes('if(_Blink>0 && zone>0)'));
let checks=0,skips=0;
for(const w of [0,.62,.68,.79,1])for(const blink of [0,.01,.5,1])
for(const x of [0,10,14,15.6,16.99,17,18])for(const z of [0,12,13,16.99,17,18])
for(const y of [-14,-10,-9.99,-7.8,-6,-3,0,4,7,7.8,9.99,10,14])
for(const d of [.1,2,4,5.99,6,7.99,8,9]){
    const lower=-3.58*w+.014*x*x,upper=4.55*w-.023*x*x;
    const lid=upper+blink*(lower-1.3-upper),blur=clamp(d*.47,.59,2.6);
    const zone=(1-ramp(10.6,15.6,x))*(1-ramp(3.1,6,d))*(1-ramp(6,17,z))*(w>=.1)*ramp(-blur,blur,y-lower);
    const wet=zone*ramp(-blur,blur,lid-y);
    const closing=zone*(1-ramp(-blur,blur,y-upper))*ramp(-blur,blur,y-lid)*clamp(blink*4);
    const tint=(1-ramp(5,13,z))*(1-ramp(10,17,x))*(1-ramp(4.7,7.8,Math.abs(y)))*(1-ramp(4.1,8,d))*(1-blink);
    if(x>=17||z>=17||Math.abs(y)>=10||d>=8){
        assert.equal(wet+closing+tint,0);
        skips++;
    }
    if(!blink||!zone)assert.equal(closing,0);
    checks++;
}

// Use the actual Viking triangle indices, scan-fit positions, random
// phases and barycentric weights, before pose and animation.
assert.ok(groom.includes('group=131*centre.x+24*centre.y;'));
assert.ok(groom.includes('anchors[k+9]*=.91f+.085f*strandScatter[i].y;'));
const mesh=resource('Models/3.bytes'),scan=resource('Desktop/ScanFit.bytes');
const guides=resource('Desktop/Groom.bytes'),eye=resource('Desktop/Face3.bytes').readFloatLE(24)*.001;
const start=scan.readUInt32LE(16),count=mesh.readUInt32LE(4);
assert.equal(scan.readUInt32LE(20)-start,count*6);
const first=guides.readUInt32LE(16),end=guides.readUInt32LE(20);
const coord=(i,c)=>mesh.readFloatLE(16+12*i+c*4)+scan.readInt8(start+6*i+c)/8000;
let total=0,offset=0,span=0,base=0;
const corners=new Set(),roots=new Set();
for(let i=first;i<end;i++){
    const pos=88+i*12;
    if(guides[pos+11]!==2)continue;
    const a=guides.readUInt16LE(pos),b=guides.readUInt16LE(pos+2),c=guides.readUInt16LE(pos+4);
    assert.ok(Math.max(a,b,c)<count);
    const s=guides[pos+6]/255,t=guides[pos+7]/255,h=1-s-t;
    const interp=k=>coord(a,k)*s+coord(b,k)*t+coord(c,k)*h;
    const x=interp(0),y=interp(1),pick=guides[pos+10]/255;
    const phase=pick*6.28,braid=ramp(.089,.036,Math.abs(x));
    const width=.19+.34*pick,narrow=width*(.91+.085*Math.cos(phase*3.58));
    const length=(22+45*pick+ramp(.184,.129,eye-y)*(33+22*pick))*
        (1+braid*.057*Math.sin(131*x+24*y)+.066*Math.sin(phase*15.34));
    assert.ok(length>=19&&length<=138&&narrow>.15&&narrow<width);
    corners.add(a);roots.add(Math.round(x*100000)+','+Math.round(y*100000));
    total++;span+=narrow;base+=width;
    offset+=1000*Math.hypot(x-coord(a,0),y-coord(a,1));
}
assert.ok(total>10000&&roots.size>corners.size&&span<base);
console.log(changes+' mip crossings, 20000 light steps, '+checks+' eye cases ('+skips+' safe skips).');
console.log(total+' Norse guides, '+corners.size+' first corners, '+roots.size+' distinct XY roots at 0.01 mm. Mean XY offset '+(offset/total).toFixed(2)+' mm. Width change '+(100*(span/base-1)).toFixed(1)+'%.');
