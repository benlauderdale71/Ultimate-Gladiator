// QA sheet. Use the actual Windows camera frames without retouching.
const sharp = require('sharp'), fs = require('fs'), path = require('path');
const base = process.argv[2] || 'Unity/Builds/Windows';
const roster = JSON.parse(fs.readFileSync('Unity/Logs/RosterGuide.json','utf8'));
const players = roster.map((f,i)=>({...f,id:i+1})).filter(f=>f.group==='NATIONS');
async function render(){
    if(players.length!==15)throw Error('Incomplete Nations page');
    const width=478,height=522,gap=10,side=38,firstY=124;
    const W=5*(width+gap)-gap+side*2,H=firstY+3*(height+84)+24;
    const layers=[];
    let caption='<svg width="'+W+'" height="'+H+'" xmlns="http://www.w3.org/2000/svg">';
    function type(x,y,size,text,color,align='start',font='Georgia'){
        caption+='<text x="'+x+'" y="'+y+'" text-anchor="'+align+'" fill="'+color+'" font-size="'+size+'" font-family="'+font+'">'+text.replaceAll('&','&amp;').replaceAll('<','&lt;')+'</text>';
    }
    type(side,78,52,'NATIONS','#f4d5a4');
    type(side+292,74,26,'GLADIATORS    /    BLOODLINES OF WAR','#d9c6ac','start','Segoe UI');
    type(W-side,74,26,'IN-GAME CAPTURES     /     WINDOWS    •    JADE GATE','#c2c7c9','end','Segoe UI');
    caption+='<path stroke="#937350" stroke-width="2" d="M38 101H'+(W-side)+'"/>';
    for(const [i,f] of players.entries()){
        const x=side+(i%5)*(width+gap),y=firstY+Math.floor(i/5)*(height+84);
        const frame=sharp(path.join(base,'Checks','Menu-'+f.id+'.jpg'));
        const info=await frame.metadata();
        if(info.width!==1440||info.height!==810)throw Error('Unexpected camera size');
        const input=await frame.extract({left:202,top:122,width,height}).png().toBuffer();
        layers.push({input,left:x,top:y});
        type(x+width/2,y+height+35,30,f.story.title.replace(' WARRIOR',''),'#fae5c0','middle');
        type(x+width/2,y+height+64,21,f.weapon,'#c3cad4','middle','Segoe UI');
    }
    layers.push({input:Buffer.from(caption+'</svg>'),left:0,top:0});
    await sharp({create:{width:W,height:H,channels:3,background:'#12151b'}}).composite(layers).jpeg({quality:96,chromaSubsampling:'4:4:4'}).toFile(path.join(base,'Nations.jpg'));
    console.log('Packed',players.length,'Windows captures');
}
render().catch(e=>{console.error(e);process.exitCode=1;});
