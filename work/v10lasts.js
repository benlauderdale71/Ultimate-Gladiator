// Bind-space footwear shared by the browser and Windows bakers. Coordinates
// are metres in the source rig. Each ring has its own heel and toe extents.
function footwear10(id,pt){
 const open=[0,6,8,9,10,11,17,19].includes(id)
 const split=id===1||id===18,combat=id===2
 const trim=(x,a,b)=>Math.max(a,Math.min(b,x))
 const out={positions:[],pattern:[],ink:[],indices:[],side:[],cut:id===7?0:open?.009:.111}
 if(id===7)return out
 // Finish colours in sRGB. Dark rubber, burnished leather, wrapped cloth,
 // pale rawhide and lacquered walking boots have different highlight widths.
 const hide=[0x804427,0x252733,0x494c45,0x634125,0x854627,0x48291c,0x793923,0,0x955721,0x693127,
  0x7b4120,0x734224,0x542e22,0x653c24,0x30272a,0x643925,0x522c1b,0x89582a,0x76242b,0x63341e][id]
 for(let side=0;side<2;side++){
  const sign=2*side-1,base=[],ankle=[]
  for(let i=0;i<pt.length;i+=3){
   const x=pt[i],y=pt[i+1],z=pt[i+2]
   if(sign*x<=0)continue
   if(y<.068)base.push([x,z])
   if(y>.113&&y<.164)ankle.push([x,z])
  }
  function bounds(p,k){let a=1,b=-1;for(const v of p){a=Math.min(a,v[k]);b=Math.max(b,v[k])}return [a,b]}
  const mid=([a,b])=>(a+b)*.5
  const [x0,x1]=bounds(ankle,0),[z0,z1]=bounds(ankle,1)
  const ax=(x0+x1)*.5,az=(z0+z1)*.5
  const front=bounds(base,1)[1],tip=mid(bounds(base.filter(v=>v[1]>front-.042),0))
  const turn=trim(Math.atan2(tip-ax,front-az),-.67,.67),sin=Math.sin(turn),cos=Math.cos(turn)
  const projected=base.map(([x,z])=>[(x-ax)*cos-(z-az)*sin,(z-az)*cos+(x-ax)*sin])
  const [lo,hi]=bounds(projected,0),[back,fore]=bounds(projected,1)
  const length=trim((fore-back)*1.035,id>=18?.248:.264,id===3?.348:.308)
  const heel=trim(-back,.055,id===3?.11:.085),toe=length-heel
  const half=trim(.52*(hi-lo),open?.055:.057,id===3?.095:open?.073:.071)
  const wide=trim(.54*(x1-x0),.045,id===3?.095:.072)
  const deep=trim(.52*(z1-z0),.05,id===3?.096:.078)
  const sole=open?.013:split?.016:combat?.026:.021
  const correction=trim(mid([lo,hi]),-.017,.017)
  const pale=id===14||split||open
  const edge=pale?0xb28a58:combat?0x333934:0x815331
  const tread=pale?0x4c3625:combat?0x151c20:0x301f17
  let last=-1
  const seg=48
  function add(x,y,z,color,material){
   const index=out.side.length
   out.positions.push(ax+x*cos+z*sin,y,az+z*cos-x*sin)
   out.pattern.push(x,(z+heel)/length)
   out.ink.push(color>>16,(color>>8)&255,color&255,material)
   out.side.push(side)
   return index
  }
  function link(start,count){
   if(last>=0)for(let k=0;k<count;k++){
    const next=(k+1)%count
    out.indices.push(last+k,last+next,start+k,last+next,start+next,start+k)
   }
   last=start
  }
  // Rounded asymmetric toe box, inward notch at the arch, broad ball,
  // bevelled heel, raised stitching ledge. The cuff follows the ankle.
  function ring(y,a,b,r,colour,mat,soleShape=1,edgeLift=0){
   const start=out.side.length
   for(let i=0;i<seg;i++){
    const t=2*Math.PI*i/seg,l=Math.cos(t),w=Math.sin(t),s=.5+.5*l
    const z=a+(b-a)*s
    const arch=Math.exp(-(((s-.39)/.144)**2))
    const shape=1+soleShape*(-.13*(1-s)-arch*(w*sign<0?.26:.12)-.076*Math.sin(s*Math.PI*2+.35))
    const x=r*shape*Math.sign(w)*Math.pow(Math.abs(w),.64)+soleShape*(correction*s-.008*sign*s*s*s)
    const rocker=soleShape*(.014*Math.pow(s,8)+.004*Math.pow(1-s,12))
    add(x,y+rocker+edgeLift*arch,z,colour,mat)
   }
   link(start,seg)
  }
  ring(.009,.015,.016,.001,tread,0)
  ring(.001,-heel+.004,toe-.005,half*.93,tread,0,1,open?0:.007)
  ring(.004,-heel,toe,half,tread,0,1,open?0:.006)
  ring(sole-.008,-heel,toe,half,tread,0,1,open?0:.004)
  ring(sole-.006,-heel,toe,half,tread,0)
  ring(sole-.004,-heel-.001,toe+.001,half+.001,edge,1)
  ring(sole,-heel,toe,half,edge,1)
  ring(sole+.001,-heel+.003,toe-.003,half-.002,hide,2)
  if(open){
   ring(sole+.002,-heel*.6,toe*.78,half*.7,hide,2)
   ring(sole+.002,.015,.016,.0004,hide,2)
   continue
  }
  const toeH=split?.044:combat?.060:.056
  ring(sole+.009,-heel+.004,toe-.005,half-.003,hide,2)
  ring(toeH-.015,-heel+.004,toe-.011,half-.003,combat?0x303934:hide,2)
  ring(toeH-.009,-heel+.005,toe-.019,half-.004,hide,2)
  ring(toeH,-heel+.005,toe-.038,half*.91,hide,2)
  ring(toeH+.008,-heel+.005,toe*.68,half*.89,hide,2,.74)
  ring(.084,-deep*.94,Math.max(deep,.118),wide*.93,hide,2,.53)
  ring(.098,-deep*.97,Math.max(deep,.101),wide*.97,hide,2,.39)
  ring(.121,-deep*.97,deep*1.13,wide,hide,2,.14)
  ring(.134,-deep,deep,wide,hide,2,0)
  ring(.14,-deep-.004,deep+.004,wide+.004,tread,3,0)
  ring(.15,-deep-.005,deep+.005,wide+.003,combat?0x242b2c:hide,3,0)
  ring(.155,-deep,deep,wide,hide,3,0)
  ring(.151,-deep*.66,deep*.66,wide*.65,tread,3,0)
  ring(.143,-.002,.002,.001,tread,3,0)
  // Raised laces or an ankle fastening, modelled as round cords.
  function cord(start,end,c,radius){
   last=-1
   for(let j=0;j<=12;j++){
    const t=j/12,k=out.side.length
    for(let u=0;u<6;u++){
     const a=Math.PI*u/3
     add(start[0]+t*(end[0]-start[0]),start[1]+t*(end[1]-start[1])+radius*Math.sin(a),
      start[2]+t*(end[2]-start[2])+.007*Math.sin(t*Math.PI)+radius*Math.cos(a),c,4)
    }
    link(k,6)
   }
  }
  if(combat||id===13||id===5){
   for(let k=0;k<4;k++){
    const y=.082+k*.011,z=.119-k*.011
    for(const direction of [-1,1])cord([-.024*direction,y,z],[.024*direction,y+.011,z-.011],combat?0x837e62:0xad8958,.0028)
   }
  }
 }
 return out
}
