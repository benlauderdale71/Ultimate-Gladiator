// Run after Gladiators > Photograph the roster. Pack by permanent publication
// number so search, the two cursors and the guide all refer to the same face.
const sharp=require('sharp'), fs=require('fs'), path=require('path');
const base=process.argv[2]||'Unity/Logs/Portraits';
(async()=>{
 const w=208,h=146,tiles=[],seen=new Set();
 for(let i=0;i<114;i++){
   const frame=sharp(path.join(base,(i+1)+'.png'),{failOn:'error'});
   const info=await frame.metadata();
   if(info.width!==440||info.height!==310)throw Error('Invalid studio frame '+(i+1));
   const input=await frame.resize(w,h).modulate({brightness:1.08,saturation:.94}).sharpen({sigma:.68}).png().toBuffer();
   const digest=require('crypto').createHash('sha256').update(input).digest('hex');
   if(seen.has(digest))throw Error('Repeated portrait '+(i+1));
   seen.add(digest);
   tiles.push({left:i%19*w,top:Math.floor(i/19)*h,input});
 }
 if(tiles.length!==114) throw Error('portrait count');
 const atlas=await sharp({create:{width:w*19,height:h*6,channels:3,background:'#161414'}}).composite(tiles).jpeg({quality:96,chromaSubsampling:'4:4:4'}).toBuffer();
 fs.writeFileSync('Unity/Assets/Resources/CourtPortraits.bytes',atlas);
 await sharp(atlas).resize(1520).toFile('Unity/Logs/Atlas.jpg');
})();
