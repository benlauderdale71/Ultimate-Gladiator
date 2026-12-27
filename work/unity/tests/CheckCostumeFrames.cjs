'use strict';
// Optional inputs include still images, directories of stills or MP4 files (set FFMPEG for a custom path).
// Detect the solid compiler placeholder under a darkened round-result overlay too.
const fs=require('node:fs'), path=require('node:path'), assert=require('node:assert/strict');
const read=f=>fs.readFileSync(path.resolve(__dirname,'../../..',f),'utf8');
const assets='Unity/Assets/Resources/';
const fighters=JSON.parse(read(assets+'Bloodlines.json')).entries;
const trims=read('Unity/Assets/Scripts/CostumeFinish.cs');
const hems=[...trims.matchAll(/new Hem\(Border\.(\w+), (0x[0-9A-F]{6}), (\d+), (\d+)\), \/\/ (\d+) (.+)/g)];
assert.equal(hems.length,fighters.length);
const names=s=>s.normalize('NFKD').replace(/\p{Mark}/gu,'').replaceAll('æ','ae');
for(const [i,[,kind,dye,height,repeats,id,name]] of hems.entries()){
    const fighter=fighters[i];
    assert.equal(Number(id),i+1);
    assert.equal(fighter.number,i+1);
    assert.equal(names(fighter.name),names(name));
    assert.ok(height>=300&&height<=1100 && repeats>=16&&repeats<=48, name);
    assert.ok(kind&&Number(dye)>0,name);
}
assert.equal(new Set(hems.map(h=>h.slice(1,5).join('-'))).size,hems.length);
assert.equal(new Set(hems.map(h=>h[1])).size,12);
const atlas='CinemaHDRP/Assets/Resources/PrincipalAtlas.shader';
// PrincipalLook uses numeric pass indices. The chart is drawn first, then
// both UV borders are padded with pass 2 before pass 1 paints each map.
const atlasStages=[['project','chartFragment'],['vert_img','paint'],['vert_img','padChart']];
const look=read('CinemaHDRP/Assets/PrincipalLook.cs');
assert.match(look,/bake\.SetPass\(\s*0\s*\)/);
assert.match(look,/Graphics\.Blit\(\s*tex\s*,\s*map\s*,\s*bake\s*,\s*1\s*\)/);
for(const [region,target] of ['edge','tags'].entries()){
    const dispatch=new RegExp('bake\\.SetFloat\\(\\s*"_PadRegions"\\s*,\\s*'+region+
        '\\s*\\);\\s*Graphics\\.Blit\\(\\s*chart\\s*,\\s*'+target+'\\s*,\\s*bake\\s*,\\s*2\\s*\\)');
    assert.match(look,dispatch,'Missing atlas padding for '+target);
}
const arcade='Armaments AthleteSkin BootLeather Dermis Fibres FieldPortrait Forge Hoplite Lamellar Mantle Menpo Pigment Sculpt Wardrobe'.split(' ');
const scenery='ArenaPlate CinemaScenery FilmLens FilmStage Guardian Sparks WetFloor'.split(' ');
let passes=0;
for(const file of [...arcade.concat(scenery).map(x=>assets+x+'.shader'),atlas]){
    const programs=[...read(file).matchAll(/CGPROGRAM([\s\S]*?)ENDCG/g)];
    const sculpt=file===assets+'Sculpt.shader',portrait=file===assets+'FieldPortrait.shader';
    if(portrait){
        assert.match(programs[0][1],/#pragma fragment depthOnly/);
        assert.match(programs[1][1],/#pragma fragment portrait/);
        assert.match(read(file),/ColorMask 0 ZWrite On ZTest LEqual[\s\S]*ZWrite Off ZTest Equal/);
    }
    assert.equal(programs.length,file===atlas?atlasStages.length:(sculpt||portrait)?2:1,file);
    if(file===atlas){
        const stages=programs.map(([,body])=>['vertex','fragment'].map(stage=>{
            const directives=[...body.matchAll(new RegExp('^\\s*#pragma\\s+'+stage+'\\s+(\\w+)','gm'))];
            assert.equal(directives.length,1,file+' '+stage);
            return directives[0][1];
        }));
        assert.deepEqual(stages,atlasStages,'Unexpected PrincipalAtlas pass order or entry point');
        assert.match(programs[0][1],/SV_Target0\b[\s\S]*SV_Target1\b/);
        assert.match(programs[2][1],/\b_PadRegions\b/);
    }
    if(sculpt){
        assert.match(programs[0][1],/#pragma fragment coverage/);
        assert.match(programs[1][1],/#pragma fragment shadeVisible/);
        for(const [,pass] of programs)assert.match(pass,/#pragma domain evaluateSurface/);
        assert.match(read(file),/ZWrite Off ZTest Equal/);
    }
    for(const [,body] of programs){
        assert.match(body,/^\s*#pragma\s+editor_sync_compilation\b/m,file);
        passes++;
    }
}
for(const file of [assets+'WindowsSurface.cginc',assets+'FieldPortrait.shader',atlas]){
    const code=read(file);
    assert.match(code,/tailoredFinish\(/,file);
    if(!file.endsWith('.cginc')){
        for(const call of ['saffronSleeve(','beardRegion(','inkHair(','eyeSocket('])assert.ok(code.includes(call),file+' '+call);
    }
}
for(const file of ['Unity/Assets/Scripts/FighterSurface.cs','CinemaHDRP/Assets/PrincipalLook.cs']){
    assert.match(read(file),/CostumeFinish\.Bind\(.+fighter\.number\)/,file);
}
const sets=read('Unity/Assets/Scripts/CinemaSets.cs');
const profiles=[...sets.matchAll(/\((0x[0-9a-f]{6}),Carving\.(\w+)\)/g)];
const venues=read('Unity/Assets/Scripts/ArenaHud.cs').match(/Stages\s*=\s*\{([^}]+)\}/)[1].match(/"[^"]+"/g);
assert.equal(profiles.length,venues.length);
assert.equal(new Set(profiles.map(m=>m[1])).size,venues.length);
assert.equal(new Set(profiles.map(m=>m[2])).size,7);
assert.match(sets,/scenerySurface\.SetVector\("_Inlay", CinemaSetBuilder\.InlayFor\(arena\)\)/);
assert.match(read(assets+'CinemaScenery.shader'),/field=fret\(uv\)/);
// Work in the same indigo wrap frame as the actor's chest and belly.
// Its seam must stay inside the outer stitched edges throughout a turn.
const wrapY=Number(hems[50][3])*.001;
for(let n=-390;n<=390;n++){
    const x=n*.001, y=wrapY+.106*Math.abs(x)-.015*Math.cos(10*x);
    const turn=y-.106*Math.abs(x)+.015*Math.cos(10*x);
    assert.ok(turn-.019>.661 && turn+.019<.771 && y+.019<.84);
}
// A small block must maintain both chroma and brightness, which rejects steel
// highlights, blue fabric, particles and the thin health bar over a fight.
function placeholder(data,width,height){
    const runs=new Int16Array(width), level=new Uint8Array(width);
    for(let y=0,p=0;y<height;y++){
        let streak=0,prev=0;
        for(let x=0;x<width;x++,p+=3){
            const r=data[p],g=data[p+1],b=data[p+2];
            const shade=r<=18&&g>=68&&Math.abs(g-b)<=14?1:
                        g<=26&&r>=95&&Math.abs(r-b)<=35?-1:0;
            if(!shade){runs[x]=0;streak=0;continue;}
            if(Math.sign(runs[x])!==shade||Math.abs(b-level[x])>9){
                level[x]=b;
                runs[x]=0;
            }
            runs[x]+=shade;
            if(Math.abs(runs[x])<8){streak=0;continue;}
            if(Math.sign(streak)!==shade||Math.abs(prev-b)>9){streak=0;prev=b;}
            streak+=shade;
            if(Math.abs(streak)>=16)return {color:shade>0?'cyan':'magenta',x:x-15,y:y-7};
        }
    }
    return null;
}
const block=rgb=>placeholder(Buffer.alloc(32*16*3,Buffer.from(rgb)),32,16);
assert.equal(block([0,107,111]).color,'cyan');
assert.equal(block([0,255,255]).color,'cyan');
assert.equal(block([246,8,249]).color,'magenta');
assert.equal(block([13,63,98]),null);
assert.equal(block([170,183,174]),null);
assert.equal(placeholder(Buffer.alloc(32*16*3,Buffer.from([0,90,90,0,140,140])),32,16),null);
// Downsample the entire take for large, solid placeholder silhouettes.
// A 16 by 8 block here covers 96 by 48 UHD pixels. Keep the finer
// full-size check above for small defects in selected stills.
async function scanMovie(file,errors){
    const w=640,h=360,bytes=w*h*3,buffer=Buffer.allocUnsafe(bytes);
    const child=require('node:child_process').spawn(process.env.FFMPEG||'ffmpeg',
        ['-nostdin','-hide_banner','-loglevel','error','-xerror','-threads','3',
         '-i',file,'-an','-vf','scale=640:360:flags=area','-vsync','0','-pix_fmt','rgb24','-f','rawvideo','-'],
        {stdio:['ignore','pipe','inherit'],windowsHide:true});
    const done=require('node:events').once(child,'close');
    let count=0,used=0;
    for await(const data of child.stdout){
        let start=0;
        while(start<data.length){
            const n=Math.min(bytes-used,data.length-start);
            data.copy(buffer,used,start,start+n);
            used+=n;start+=n;
            if(used!==bytes)continue;
            const flag=placeholder(buffer,w,h);
            if(flag)errors.push({file,frame:count,...flag});
            used=0;count++;
        }
    }
    const [code]=await done;
    assert.equal(code,0,'Decode failed for '+file);
    assert.ok(count>0 && !used,'Incomplete movie frame for '+file);
    console.log(path.basename(file),count,'frames, checked at 640 x 360');
    return count;
}
async function inspect(inputs){
    const files=inputs.flatMap(f=>{
        if(!fs.statSync(f).isDirectory())return [f];
        const images=fs.readdirSync(f).filter(p=>/\.(jpe?g|png|webp)$/i.test(p));
        assert.ok(images.length,'No frames in '+f);
        return images.map(p=>path.join(f,p));
    });
    const errors=[];
    let count=0;
    for(const file of files){
        if(/\.mp4$/i.test(file)){count+=await scanMovie(file,errors);continue;}
        count++;
        const {data,info}=await require('sharp')(file).removeAlpha().toColourspace('srgb').raw().toBuffer({resolveWithObject:true});
        assert.equal(info.channels,3);
        const match=placeholder(data,info.width,info.height);
        if(match)errors.push({file,...match});
    }
    console.log('Costumes checked',hems.length,'venues',venues.length,'synchronous passes',passes,'frames scanned',count,'suspect frames',errors.length);
    if(errors.length){console.error(errors.slice(0,10));process.exitCode=1;}
}
inspect(process.argv.slice(2)).catch(e=>{console.error(e);process.exitCode=1;});
