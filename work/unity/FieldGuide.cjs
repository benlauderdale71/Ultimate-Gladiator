// Export the verified roster and the results of the game's computer trials.
const fs=require('fs'),sharp=require('sharp');
const roster=JSON.parse(fs.readFileSync('Unity/Logs/RosterGuide.json','utf8'));
require('./ProfileEvidence.cjs')(roster);
const trials=JSON.parse(fs.readFileSync('Unity/Logs/FieldTrials.json','utf8'));
const html=fs.readFileSync('work/unity/FieldGuide.html','utf8');
async function exportBook(){
 if(roster.length!==114||trials.length!==6441||trials.some(s=>!/^[abd]{64}$/.test(s)))throw Error('Incomplete data');
 const scene=await sharp('Unity/Assets/Resources/Arenas/0.bytes').resize(1550).jpeg({quality:88}).toBuffer();
 const captures=process.argv[3],cast=process.argv[4];
 const seen=new Set();
 // Pass the command export from CheckLive.ps1 --guide for a practice edition.
 const commands=process.argv[5]?JSON.parse(fs.readFileSync(process.argv[5],'utf8')):null;
 if(commands&&commands.length!==114)throw Error('Missing command profiles');
 if(cast){
   if(!captures)throw Error("Supply the menu capture directory before the cast proof directory");
   const log=fs.readFileSync(require('path').join(cast,'player.log'),'utf8');
   if(!/^CAST_COMPLETE count=114 errors=0$/m.test(log))throw Error('Unverified cast');
   for(const [,n] of log.matchAll(/^CAST_OK (\d+) /gm))seen.add(Number(n));
   if(seen.size!==114)throw Error('Incomplete cast');
 }
 const book=require('../../Unity/Assets/Resources/Bloodlines.json').entries;
 for(const [idx,f] of roster.entries()){
   if(commands){
     const c=commands[idx];
     if(c.number!==idx+1||c.title.toUpperCase()!==f.story.title.toUpperCase()
        ||c.moves.length!==56||new Set(c.moves.map(m=>m.code)).size!==56
        ||c.routes.length!==48||new Set(c.routes.map(r=>r.input)).size!==48||c.routes.some(r=>r.slots.length!==3||r.slots.some(i=>!c.moves[i])))
       throw Error('Command order or content mismatch '+(idx+1));
     f.commands={moves:c.moves,chains:c.routes};
   }
   if(captures){
     const entry=book[idx];
     if(entry.number!==idx+1||entry.label&&entry.label.toUpperCase()!==f.story.title.toUpperCase())
       throw Error("Guide order mismatch "+entry.number+" "+entry.label+" "+f.story.title);
     const path=require('path').join(captures,'Menu-'+entry.number+'.jpg');
     const im=sharp(path,{failOn:'error'});
     const {width:w,height:h}=await im.metadata();
     const width=Math.floor(h*.83),height=Math.floor(h*.86);
     const left=Math.max(0,Math.round(.294*w-width/2)),top=Math.round(.091*h);
     const image=await im.extract({left,top,width,height}).resize(525,544,{fit:"cover"}).jpeg({quality:90}).toBuffer();
     f.cover=image.toString("base64");
     f.frames=[];
     if(cast){
       if(!seen.has(entry.number))throw Error('Unverified fighter '+entry.number);
       for(const [dir,label] of [['FaceProof','Face'],['CastProof','Full stance']]){
         const file=require('path').join(cast,dir,String(entry.number).padStart(3,'0')+'.jpg');
         const jpg=fs.readFileSync(file);
         await sharp(jpg,{failOn:'warning'}).stats();
         f.frames.push({label,src:jpg.toString('base64'),view:dir});
       }
     }
     if(entry.bespoke){
       const motions=entry.strikes?[[5,entry.strikes[1]]]:[[6,'Close attack'],[7,'Distance attack']];
       for(const [clip,label] of motions){
         const file=require('path').join(captures,'Motion-'+entry.number+'-'+clip+'.jpg');
         const frame=await sharp(file,{failOn:'error'}).resize(980,551,{fit:'cover'}).jpeg({quality:88}).toBuffer();
         f.frames.push({label,src:frame.toString("base64")});
       }
     }
     continue;
   }
   if(f.story.id>=20)continue;
   let image=await sharp('Unity/Assets/Resources/Desktop/Portrait'+f.story.id+'.bytes').jpeg({quality:90}).toBuffer();
   f.cover=image.toString('base64');
 }
 const venues=[];
 const titles=fs.readFileSync('Unity/Assets/Scripts/ArenaHud.cs','utf8').split('string[] Stages = {')[1].split('};')[0].match(/"[^"]+"/g).map(JSON.parse);
 if(captures)for(const [i,label] of titles.entries()){
   const shot=await sharp(require('path').join(captures,'Arena-'+i+'.jpg'),{failOn:'error'}).resize(1280,720,{fit:'contain'}).jpeg({quality:91}).toBuffer();
   venues.push({label,src:shot.toString('base64')});
 }
 // The checked-in reference sample keeps the offline guide usable without local benchmark logs.
 const simulation=require('./SimulationSamples.json');
 if(simulation.matches.length!==935||simulation.special.overall.n!==3000)throw Error('Incomplete simulation sample');
 const data=JSON.stringify({roster,trials,venues,simulation}).replace(/</g,'\\u003c');
 const output=html.replace('@SCENE@',scene.toString('base64')).replace('@DATA@',()=>data);
 new Function(output.split('<script>')[1].split('</script>')[0]);
 const file=process.argv[2]||'outputs/Gladiators-Field-Guide.html';
 fs.writeFileSync(file,output);
 console.log(file,fs.statSync(file).size);
}
exportBook().catch(error=>{console.error(error);process.exitCode=1});
