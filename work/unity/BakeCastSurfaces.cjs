// Pack the straight-on texture studies into rig space before import.
// Each row stores pupil midpoint, pupil span and lip seam in source pixels.
// Run from the repository root with node and sharp. Originals are working
// art in Unity/Logs. The shipped JPEG pages have no external dependencies.
const fs=require('fs'), sharp=require('sharp');
const landmarks=[
  [[645,576,254,650,847]], // 51
  [[159,140,84,158,239],[477,142,89,477,241],[786,140,83,788,239],[1102,143,81,1104,236],[163,446,88,164,548],[474,448,91,476,553],[785,450,83,787,546],[1103,451,89,1102,552],[166,760,83,167,851],[476,758,85,477,856],[788,764,85,788,863],[1101,760,84,1101,850],[163,1077,81,166,1171],[475,1076,82,478,1173],[784,1072,82,787,1165],[1100,1083,83,1103,1170]], // 49 50 52 53 54 55 56 57 58 59 60 6 31 32 33 35
  [[165,139,74,168,223],[479,143,74,484,224],[789,137,74,789,215],[1109,141,83,1109,227],[167,444,75,169,526],[478,450,78,480,534],[793,444,75,793,525],[1110,444,74,1110,521],[166,748,77,170,826],[481,747,73,483,827],[791,748,79,789,836],[1112,748,78,1110,835],[172,1071,76,174,1155],[483,1068,76,482,1153],[789,1068,80,789,1156],[1111,1069,74,1112,1153]], // 9 22 24 39 42 44 45 46 47 48 64 65 69 73 77 95
  [[159,125,86,162,215],[470,126,84,472,214],[786,128,94,788,223],[1103,124,87,1106,219],[166,432,90,168,527],[478,434,86,482,529],[794,433,88,797,530],[1106,434,84,1108,522],[166,751,87,167,844],[477,758,84,479,859],[791,756,86,793,851],[1109,751,84,1110,836],[163,1074,87,165,1177],[477,1066,88,478,1163],[787,1071,88,788,1155],[1110,1082,83,1113,1178]], // 2 3 7 8 10 11 12 15 16 18 19 21 25 26 29 30
  [[164,156,84,165,243],[475,152,90,476,247],[788,159,91,789,255],[1101,157,90,1103,255],[168,472,87,169,557],[485,475,80,486,562],[788,451,89,791,546],[1107,462,90,1108,565],[164,765,88,171,861],[477,758,83,480,844],[792,769,88,792,866],[1108,769,86,1113,864],[170,1081,87,171,1181],[481,1067,86,482,1166],[787,1081,91,789,1184],[1103,1081,89,1105,1190]], // 34 36 37 38 101 102 103 104 105 106 107 108 109 110 111 112
  [[163,135,87,165,231],[472,124,92,475,225],[789,133,91,790,232],[1101,132,90,1102,234],[162,441,87,164,547],[475,434,89,477,529],[788,438,91,790,533],[1106,437,91,1109,535],[167,752,86,169,850],[475,751,88,476,854],[787,758,86,790,860],[1106,759,88,1106,861],[166,1077,91,167,1180],[475,1067,92,476,1170],[790,1071,89,790,1173],[1102,1072,92,1103,1180]], // 61 62 63 66 67 68 70 72 74 75 76 78 79 81 82 83
  [[160,131,92,161,237],[474,129,92,475,222],[786,129,89,788,224],[1098,124,90,1101,216],[167,439,92,171,530],[477,442,87,479,542],[787,439,90,789,538],[1102,442,87,1105,546],[167,749,86,169,841],[475,741,87,476,831],[788,758,87,789,856],[1103,753,89,1105,850],[163,1073,89,165,1176],[473,1073,87,475,1169],[788,1082,91,790,1186],[1104,1071,95,1106,1171]], // 84 85 86 87 88 89 90 91 92 93 94 96 97 98 99 100
  [[162,129,88,164,223],[474,131,86,475,228],[791,132,87,793,226],[1102,133,92,1106,234],[172,447,88,174,542],[474,443,88,477,535],[786,437,97,789,533],[1101,434,92,1103,542],[163,768,88,165,869],[475,773,86,478,864],[792,774,87,794,878]], // 5 13 14 20 23 40 43 71 80 113 114
];
const out='Unity/Assets/Resources/Faces';
fs.mkdirSync(out,{recursive:true});
const clamp=(v,a,b)=>Math.min(b,Math.max(a,v));
async function bake(i){
  const name=i?'group'+i+'Photo':'RikishiFront';
  const input=Buffer.from(fs.readFileSync('Unity/Logs/'+name+'.base64','ascii'),'base64');
  const {data,info}=await sharp(input).removeAlpha().toColourspace('srgb').raw().toBuffer({resolveWithObject:true});
  if(info.width!==1254 || info.height!==1254 || info.channels!==3)throw Error(JSON.stringify(info));
  // Keep the whole single-actor sheet on page 0. The fragment stage also
  // reads his ear, tied hair, and a clear cheek sample for hands and arms.
  if(!i){
    const page=await sharp(input).resize(1024,1024).jpeg({quality:96,chromaSubsampling:'4:4:4'}).toBuffer();
    fs.writeFileSync(out+'/Study0.bytes',page);
    console.log(0,page.length);
    return;
  }
  const n=256,full=1024,span=192,height=84,src=info.width,cell=src/4;
  const image=Buffer.alloc(full*full*3);
  landmarks[i].forEach(([ex,ey,eyes,lx,ly],k)=>{
    const col=k%4,row=k>>2;
    for(let y=0;y<n;y++){
      const dy=(y+.5)*span/n-height;
      const lip=60;
      const skew=clamp(dy/lip,0,1);
      const py=ey+(ly-ey)*(dy+Math.max(0,-dy)*.11+Math.max(0,dy-lip)*-.15)/lip;
      const v=clamp(py,row*cell+2,(row+1)*cell-3), v0=Math.floor(v), dv=v-v0;
      for(let x=0;x<n;x++){
        const dx=(x+.5)*span/n-span*.5;
        const px=ex+dx*eyes/64+(lx-ex)*skew;
        const u=clamp(px,col*cell+2,(col+1)*cell-3), u0=Math.floor(u),du=u-u0;
        const from=(v0*src+u0)*3,to=((row*n+y)*full+col*n+x)*3;
        for(let c=0;c<3;c++){
          const j=from+c,r=j+src*3;
          image[to+c]=Math.round((data[j]*(1-du)+data[j+3]*du)*(1-dv)+(data[r]*(1-du)+data[r+3]*du)*dv);
        }
      }
    }
  });
  const page=await sharp(image,{raw:{width:full,height:full,channels:3}}).jpeg({quality:94,chromaSubsampling:'4:4:4'}).toBuffer();
  fs.writeFileSync(out+'/Study'+i+'.bytes',page);
  console.log(i,page.length);
}
(async()=>{for(let i=0;i<landmarks.length;i++)await bake(i)})();
