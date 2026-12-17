// Tileable workshop surfaces. All texture, motif and weave construction happens offline.
// Tangent slope XY in RG, relative lightness and cavity response in B.
const sharp=require('sharp'),fs=require('node:fs')
const folder=__dirname+'/', N=512, W=N*3, fmt={width:W,height:W,channels:3}
const {abs,min,max,sqrt,sin,cos,floor,hypot,exp,pow,PI}=Math, tau=2*PI
let seed=61029
const rnd=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296)
const sat=t=>max(0,min(1,t)), sm=t=>sat(t)**2*(3-2*sat(t)), clamp=t=>Math.round(max(0,min(255,t)))
const ix=(x,y)=>((y&511)<<9)+(x&511), mod=(v,k)=>v-k*floor(v/k), frac=v=>v-floor(v), gauss=x=>exp(-x*x)
const field=()=>new Float32Array(N*N), noise=field()
for(let i=0;i<noise.length;i++)noise[i]=rnd()*2-1
function n(x,y,xc,yc=xc,o=0){
 const u=x*xc/N,v=y*yc/N,iu=floor(u),iv=floor(v),tx=sm(u-iu),ty=sm(v-iv)
 const k=(iu%xc+xc)%xc, l=(iv%yc+yc)%yc, off=21*xc+13*yc+163*o, row=27*yc+53*o+47*xc
 const x0=off+k,x1=off+((k+1)%xc),y0=row+l,y1=row+((l+1)%yc)
 return (1-ty)*((1-tx)*noise[ix(x0,y0)]+tx*noise[ix(x1,y0)])+ty*((1-tx)*noise[ix(x0,y1)]+tx*noise[ix(x1,y1)])
}
const f=(x,y,X,Y=X)=>n(x,y,X,Y)*.9+n(x,y,2*X,2*Y)*.52+n(x,y,4*X,4*Y)*.28+n(x,y,8*X,8*Y)*.18
let height=field(),value=field()
function each(cb){for(let y=0,i=0;y<N;y++)for(let x=0;x<N;x++,i++)cb(x,y,i)}
const image=Buffer.alloc(W*W*3),tileIndex=(j,x,y)=>3*(W*(N*floor(j/3)+y)+N*(j%3)+x)
// Broad strokes have a milled shoulder. Small marks are radial caps.
function stroke(path,width,h,b,type='paint',opts={}){
 const H=opts.H||height,B=opts.B||value
 const steps=opts.steps||96, groove=opts.groove??.44
 for(let i=0;i<=steps;i++){
  const t=i/steps, [xx,yy,s=1,p=1]=path(t),rr=width*s
  if(rr<.06)continue
  const edge=rr+.8
  for(let y=Math.ceil(yy-edge);y<=yy+edge;y++)for(let x=Math.ceil(xx-edge);x<=xx+edge;x++){
   const dist=sqrt((x-xx)**2+(y-yy)**2)
   if(dist>edge)continue
   const m=sm((rr+.72-dist)/1.35),a=sat(dist/rr),k=ix(x,y)
   const ball=sqrt(max(0,1-a*a))
   const force=h*p, c=b*p
   if(type==='metal'){
    const taper=sm((1-a)*3.2)
    const hh=force*(.2*ball+.67*taper+.13*gauss((a-.39)*5.3))
    if(hh>H[k]){H[k]=hh; B[k]=m*(c*(.73+.27*gauss((a-.55)*8))-.33*(1-taper))}
   }else if(type==='cut'){
    const slope=gauss(1.74*a), hh=force*slope*m
    if(hh<H[k]){H[k]=hh;B[k]=c*slope*m}
   }else if(type==='high'){
    const hh=force*m*ball
    if(hh>H[k]){H[k]=hh;B[k]=c*m*(.62+.38*ball)}
   }else{
    const weight=m*min(1,groove+ball)
    H[k]+=weight*(force*(.35+.65*ball)-H[k])
    B[k]+=weight*(c-B[k])
   }
  }
 }
}
function line(x,y,u,v,w,h,b,t,o){
 const d=hypot(v-y,u-x);stroke(a=>[x+(u-x)*a,y+(v-y)*a],w,h,b,t,{steps:Math.ceil(d*1.45)+1,...o})
}
function circle(x,y,r,w,h,b,t,o){
 stroke(a=>[x+r*cos(tau*a),y+r*sin(tau*a)],w,h,b,t,{steps:floor(r*9)+1,...o})
}
function bead(x,y,w,h,b,t='high',o){stroke(()=>[x,y],w,h,b,t,{steps:1,...o})}
function scratches(count,l0,l1,w,depth,col,vertical=false){
 const H=field(),B=field(),O={H,B}
 for(let i=0;i<count;i++){
   const x=rnd()*N,y=rnd()*N,a=vertical?PI*.5+.18*(rnd()-.5):rnd()*tau
   const l=l0+l1*rnd()**3,dx=l*cos(a),dy=l*sin(a)
   const force=.28+.75*rnd(),bend=(rnd()-.5)*.084, radius=w*(.38+.85*rnd())
   stroke(t=>[x+t*dx+bend*dy*sin(t*PI),y+t*dy-bend*dx*sin(t*PI),.28+.72*sin(t*PI)**.55,.71+.29*cos(17*t+a)],radius,-depth*force,col*(rnd()<.18?-.4:force),'cut',{H,B,steps:Math.ceil(l*1.8)})
 }
 each((x,y,i)=>{height[i]+=H[i];value[i]+=B[i]})
}
function steel(){
 each((x,y,i)=>{
  const patina=f(x,y,5), cloud=f(x-33,y,13), pit=Math.max(0,f(x,y,43)-.77)
  const polishing=n(x+9*sin(tau*y/N),y,57,6)+.5*n(x,y,211,12)+.23*noise[i]
  const worn=sm((cloud+.32*patina+.37)*1.25)
  height[i]=1.42*patina+.27*cloud-.77*pit+.11*polishing+.046*noise[i]
  value[i]=.046*patina+.08*cloud-.32*pit+.14*worn+.042*polishing+.033*noise[i]
 })
 scratches(625,8,106,1.53,.82,-.57)
 scratches(263,16,132,1.24,.46,.48,true)
 scratches(35,8,77,2.8,.96,-.51)
}
function relief(){
 // Interwoven split ribbons with two alternating overpasses per cycle. Thin chisel work
 // follows the strips, preserving hard boundaries around the embossed feather scrolls.
 for(let band=0;band<3;band++){
  const cy=band*N/3
  for(let k of [-1,1]){
   const y=cy+k*75
   line(0,y,N,y,3.2,2.5,.3,'metal')
   line(0,y+k*6.1,N,y+k*6.1,1.65,1.6,.3,'metal')
   for(let x=0;x<512;x+=11.64)bead(x,y-k*7.6,3.3,2.7,.4)
  }
  for(let i=0;i<4;i++){
   const cx=i*128
   for(let s of [-1,1]){
    const leaf=(u,v)=>[cx+s*u,cy+s*v]
    stroke(t=>{
     const a=PI*(1.46-1.88*t),r=21*(1-.83*t)
     return leaf(8+r*cos(a),17+r*sin(a)).concat(.34+.63*sin(PI*t)**.42)
    },4.7,3.7,.4,'metal',{steps:156})
    for(let j=0;j<3;j++){
     stroke(t=>leaf(4+33*t+j*5.2,-1+t*(7.2+j*8.5)+6.1*sin(PI*t)).concat(.12+sin(PI*t)**.71),3.35,2.5,.2,'metal')
    }
    for(let j=-1;j<=1;j++){
     const offset=29*j
     stroke(t=>leaf(64+t*offset,60-t*(29-13*abs(j))).concat(.09+sin(PI*t)**.78),5.6,3.46,.37,'metal')
    }
    bead(cx+64*s,cy+60*s,3.3,3,.4)
   }
   bead(cx,cy,5,5,.55)
  }
  for(const over of [false,true])for(let k=0;k<4;k++)for(let pole of [-1,1]){
   const L=k*128-9,R=k*128+137
   for(let x=L;x<=R;x++)for(let y=floor(cy-68);y<=cy+68;y++){
    if(x<k*128||x>=(k+1)*128)continue
    const t=PI*x/128,vy=48*cos(t)*pole,dy=-48*PI/128*sin(t)*pole
    const a=abs((y-cy)-vy)/sqrt(1+dy*dy)
    const isOver=pole*(k%2?-1:1)>0
    if(isOver!==over||a>12)continue
    const idx=ix(x,y),m=sm((12-a)*.85)
    const plait=sm(1-abs(vy)/15)
    const depth=(isOver?1:-1)*1.3*plait
    height[idx]=(4.5+depth-1.48*gauss((a-5.26)/1.08)+1.27*gauss((a-8.27)/1.21))*sm((10.5-a)/2.4)
    value[idx]=(.21+.08*depth+.07*cos(x*tau*130/512)-.62*gauss((a-5.12)*.81)+.14*gauss((a-8.15)/1.7))*m-.56*sm((a-8.8)/1.92)
   }
  }
 }
 each((x,y,i)=>{
  const pat=f(x,y,11),oxide=f(x+7,y+33,45),base=1-sm(height[i]*1.14)
  height[i]+=.32*pat+.18*oxide+.073*noise[i]
  value[i]+=-.235*base+.135*pat+.07*oxide+.071*noise[i]
 })
 scratches(313,3,39,1.3,.37,-.26)
}
function edge(x,y,m){
 const u=x*m/N,v=y*m/N,ii=floor(u),jj=floor(v)
 let a=23,b=564,w=0
 for(let j=jj-1;j<=jj+1;j++)for(let i=ii-1;i<=ii+1;i++){
  const h=ix((i+m)%m,(j+m)%m)
  const r=noise[h+3051],dx=i+.5+.473*noise[h]-u,dy=j+.5+.473*r-v,d=dx*dx+dy*dy
  if(d<a){b=a;a=d;w=r}else if(d<b)b=d
 }
 return [sqrt(b)-sqrt(a),w]
}
function leather(){
 each((x,y,i)=>{
   const fold=f(x,y,5,8),crease=f(x+13,y,14,25)
   const u=x+8*fold+1.44*crease,v=y+6*f(x-45,y,6,7)+1.7*n(x,y,21)
   const [e,r]=edge(u,v,31),[p,q]=edge(x+1.4*crease,y+1.6*fold,87)
   const wrink=exp(-e*18)*sm((.85-r)*.84),pore=exp(-p*6)
   const cut=gauss((fold+.15*crease)*8.85)
   const oil=n(x,y,89)+noise[i]*.5
   height[i]=1.03*fold+.28*crease-.81*wrink-.55*pore-.4*cut+.095*oil+.087*q
   value[i]=.085*fold+.083*crease-.445*wrink-.243*pore-.131*cut+.069*oil+.035*q
 })
 scratches(75,4,55,2.1,.49,.34)
}
function twill(){
 each((x,y,i)=>{
   const cv=f(x,y,6),displace=n(x,y,35,12),strand=n(x,y,51,52)
   const u=(x+3.26*cv+.46*displace+.29*strand)/8,v=(y+1.99*f(x+83,y,14)+.141*strand)/6.4
   const sign=mod(u,16)<8?1:-1
   const cross=mod(floor(u)*sign+floor(v),4)<2
   const dx=frac(u)-.5,dy=frac(v)-.5
   const a=cross?dx:dy,b=cross?dy:dx
   const core=sqrt(1-4*a*a)
   const twist=.5+.5*sin(tau*(3.33*a+1.12*b))
   const fiber=.59*core+.11*twist+.22*(1-4*b*b)+.07*noise[i]
   height[i]=1.12*cv+1.48*fiber+.37*strand
   value[i]=.63*fiber+.052*cv-.24+.13*strand+(cross?-.117:.086)+.10*noise[i]
 })
}
function mail(){
 // Interlocking alternating rings, tilted against one another; draw the nearest
 // fragment of each wire, including the small overlapped rivet at the head.
 const Z=field();Z.fill(-16);value.fill(-.85)
 for(let j=0;j<26;j++)for(let k=0;k<12;k++){
   const sign=j%2?1:-1,cx=(k+(j%2)*.5)*N/12+rnd()*1.5-.75,cy=j*N/26+1.58*rnd()
   const a=22.6+1.66*rnd(),b=18.55+rnd(),w=3.32+.44*rnd(),lift=2.97*rnd()-1.49,skew=.202*sign+.071*rnd()
   const br=.161*rnd()-.062,rot=rnd()*tau
   for(let yy=floor(cy-25);yy<=cy+25;yy++)for(let xx=floor(cx-33);xx<=cx+33;xx++){
    const dx=xx-cx,dy=yy-cy,px=(dx+skew*dy)/a,py=dy/b
    const d=sqrt(px*px+py*py),l=1/max(.01,d),e=(d-1)*a*b/sqrt((px*px*b*b+py*py*a*a)*l*l)
    const rivet=gauss((px-cos(rot))*6)*gauss((py-sin(rot))*4)
    const dd=e/(w+1.1*rivet)
    if(abs(dd)>1)continue
    const rel=sqrt(1-dd*dd),z=sign*(dx*.158+dy*.68)+w*rel+lift+1.3*rivet,ii=ix(xx,yy)
    if(z<Z[ii])continue
    Z[ii]=z;height[ii]=1.56+rel*w+.195*z+.96*rivet
    value[ii]=-.49+.73*rel+.021*z+br+rivet*.29+.054*cos(py*13+rot)
   }
 }
 each((x,y,i)=>{
   const d=f(x,y,10),speck=n(x,y,158)+noise[i]*.67
   height[i]+=d+.12*speck
   value[i]+=.1*d+.073*speck
 })
}

function fur(){
 // Wind-tossed clumps built from longer guard hair and fine undercoat.
 const tuft=field(),light=field(),Z=field()
 Z.fill(-4)
 for(let j=0;j<8;j++)for(let k=0;k<15;k++){
  const x=(k+(j%2)*.5)*N/15+12*(rnd()-.5),y=j*N/8+45*(rnd()-.5)
  const len=80+67*rnd(),dx=22*f(x,y,3)+30*(rnd()-.5),curl=24*(rnd()-.5),bright=.38*rnd()-.19
  const wave=t=>dx*t+curl*sin(PI*t)
  for(let i=0;i<65;i++){
   const side=58*(rnd()-.5),bend=.47*(rnd()-.5),size=i<52?1.45+1.6*rnd():.5+.37*rnd(),grow=len*(.68+.44*rnd())
   const tone=bright+.46*rnd()-.23-abs(side)*.004,roll=rnd()*6.28
   for(let h=0;h<=grow;h++){
    const q=h/grow,s=(1-q)**.49
    const px=x+wave(q)+side*(1-.6*q)+bend*38*q+.569*sin(q*5.3+roll),py=y+h-abs(side)*.45+tone*19,w=s*size+.43
    for(let xx=floor(px-w);xx<=px+w;xx++){
      const a=abs(xx-px)/w
      if(a>1)continue
      const f=ix(xx,floor(py)),root=.58+min(.42,2*q),edge=sm((1-a)*3.4)
      const high=.49*edge+.26*tone+.34*(1-a*a)+.86*q+.56*root-.025*abs(side)
      if(high>Z[f]){
        Z[f]=high;tuft[f]=.53*(1-a*a)+.36*edge+.021*h-.039*abs(side)
        light[f]=(.156*edge+.136*(1-a)+tone-.25*(1-q)+.11*root)-.008*abs(side)
      }
    }
   }
  }
 }
 each((x,y,i)=>{
   const v=f(x,y,4,4),u=x+8.59*f(x,y,5,5)+1.51*f(x,y,7,14),z=f(u,y,49,3),fil=n(u,y,184,9)+.53*n(u+5,y,267,5)
   height[i]=v*1.2+tuft[i]*.72+z*.71+noise[i]*.062+.51*fil
   value[i]=.48*light[i]+v*.16+z*.29+noise[i]*.039+.18*fil
 })
}
function timber(){
 each((x,y,i)=>{
   const broad=f(x,y,3,2),stretch=n(x,y,17,2)
   let u=x+9*broad+2.3*stretch+.67*f(x,y,49,8),eye=0
   for(const [cx,cy,rx,ry] of [[86,109,42,78],[338,366,31,56],[457,161,13,34]]){
    let dx=mod(x-cx+256,N)-256,dy=mod(y-cy+256,N)-256
    const w=(dx/rx)**2+(dy/ry)**2
    u+=dx*(1.71*exp(-1.52*w)+.53*exp(-.35*w))
    eye+=exp(-w*6)*(.85+.52*cos(sqrt(w)*24)+.19*cos(sqrt(w)*74))
   }
   const ring=frac(u*19/N+.48*n(u,y,9,1)),fibre=f(u,y,38,6),k=sm((ring-.76)*3.54)*(1-sm((ring-.96)*32))
   const fine=n(u,y,187,3)+.21*n(u,y,325,6)
   const dull=max(0,grain(u,y))
   function grain(a,b){return .59*f(a,b,40,7)+.38*noise[i]-.39}
   height[i]=1.32*broad+.47*stretch-.48*k-1.57*eye-.23*fibre+.34*fine-.52*dull
   value[i]=.21*broad+.047*stretch-.219*k-.35*eye-.12*fibre+.138*fine-.38*dull+.05*noise[i]
 })
 scratches(55,8,38,1,.41,.21,true)
}
function brocade(){
 // Pairs of reversed palmettes and curling stems on a half-drop damask repeat.
 for(let j=0;j<4;j++)for(let i=0;i<2;i++){
   const cx=i*256+(j%2)*128,cy=j*128
   for(let q=0;q<4;q++){
    const a=q*PI/2,s=sin(a),c=cos(a)
    const M=(u,v)=>[cx+c*u-s*v,cy+s*u+c*v]
    for(const side of [-1,1]){
      stroke(t=>M(side*(68*t+4.7*sin(t*tau)),104-39*t-19*sin(t*tau)).concat(.37+.53*sin(t*PI)),3.61,1.47,.39,'metal')
      stroke(t=>{
       const r=17*(1-.71*t),A=t*1.72*PI+PI*.24
       return M(side*(38-r*cos(A)),46+r*sin(A)).concat(.71+.22*sin(t*PI))
      },3.36,1.26,.54,'metal',{steps:121})
      for(let k=0;k<3;k++){
       const v=37-9*k
       stroke(t=>M(side*(6+17*t+k*4.8+6*sin(t*PI)),v+19*t+6.4*sin(t*PI)).concat(.12+sin(t*PI)**.68),3.78,1.42,.54,'metal')
      }
      stroke(t=>M((19+3.2*sin(2*PI*t))*sin(PI*t)*side,9+70*t).concat(.45+.47*sin(t*PI)),2.43,1.31,.45,'metal')
      for(let h=1;h<=7;h++)bead(...M(h*7.1*side,83-4.75*h),1.75,1.33,.44)
    }
    stroke(t=>M(0,11+55*t).concat(.05+sin(t*PI)**.74),7.73,2,.69,'metal')
    bead(...M(0,83),4.3,2,.6)
   }
   circle(cx,cy,11,2,2,.6,'metal')
   bead(cx,cy,5.35,2.21,.66)
 }
 each((x,y,i)=>{
  const warp=f(x,y,5),thread=.53*cos(tau*(x*.25+warp*.5))+.45*cos(tau*(y*.3125+warp*.43))
  const strand=.41*n(x,y,34,126)+.61*n(x,y,179,17)
  height[i]+=warp+.35*thread+.215*strand+.125*noise[i]
  value[i]+=.073*warp+.123*thread+.135*strand+.088*noise[i]
 })
}
function lacquer(){
 // Seigaiha fan scales. Resolve edges analytically at the tile boundaries.
 each((x,y,i)=>{
   const X=x+1.77*f(x,y,4),Y=y+1.44*f(x+17,y,4)
   let found=false
   for(let k=floor(Y/32)+3;k>=floor(Y/32);k--){
    const dy=.81*(k*32-Y),dx=mod(X-(k%2)*64+64,128)-64,r=sqrt(dx*dx+dy*dy)
    if(dy<0||r>64)continue
    const b1=gauss((r-61)*.49),b2=gauss((r-54)*.84),g=gauss((r-44)*.86)
    const arc=gauss((r-34)*.53)+gauss((r-21)*.55)+gauss((r-11)*.52)
    const dark=gauss((r-57)*.48)+gauss((r-63.5)*.45)+gauss((r-28)*.47)
    const a=Math.atan2(dx,dy),dot=gauss((r-49)*.7)*gauss((frac(a*7.38+.5)-.5)*4.25)
    height[i]=1.18*b1+.71*b2-.46*g+.7*arc-.71*dark+.87*dot-.006*r
    value[i]=.64*b1+.37*b2-.28*g+.26*arc-.24*dark+.66*dot-.023*r/64
    found=true;break
   }
   if(!found)throw Error('unclosed waves')
   const patina=f(x,y,11),fine=n(x,y,38)+noise[i]*.7
   height[i]+=.43*patina+.092*fine
   value[i]+=.117*patina+.059*fine
 })
 scratches(140,3,41,1.12,.29,-.285)
}
const targets=[
 [20,27],[34,51],[28,32],
 [29,34],[43,51],[32,34],
 [25,33],[31,43],[25,38]
]
function bake(j){
 const [sigH,sigV]=targets[j],dx=field(),dy=field()
 let x2=0,v=0,v2=0
 each((x,y,i)=>{
   const at=(a,b)=>height[ix(x+a,y+b)]
   dx[i]=.5*(at(-1,0)-at(1,0))+.12*(at(-2,0)-at(2,0))+.049*(at(-4,0)-at(4,0))
   dy[i]=.5*(at(0,-1)-at(0,1))+.12*(at(0,-2)-at(0,2))+.049*(at(0,-4)-at(0,4))
   const cavity=.25*(at(3,0)+at(-3,0)+at(0,3)+at(0,-3))-height[i]
   value[i]+=-.102*max(0,cavity)+.042*max(0,-cavity)
   x2+=dx[i]*dx[i]+dy[i]*dy[i]
   v+=value[i];v2+=value[i]**2
 })
 v/=N*N
 const kg=sigH/sqrt(x2/(2*N*N)),kv=sigV/sqrt(v2/(N*N)-v*v)
 each((x,y,i)=>{
   const l=tileIndex(j,x,y)
   const f=kg/sqrt(1+(dx[i]*dx[i]+dy[i]*dy[i])*(kg/124)**2)
   image[l]=clamp(128+dx[i]*f)
   image[l+1]=clamp(128+dy[i]*f)
   image[l+2]=clamp(135+(value[i]-v)*kv)
 })
}
function render(raw){
 const out=Buffer.alloc(raw.length),weights=[[.62,.69,.74],[.77,.56,.26],[.46,.27,.16],[.23,.31,.4],[.53,.56,.61],[.43,.36,.29],[.51,.31,.19],[.59,.34,.14],[.58,.15,.108]]
 for(let j=0;j<9;j++)each((x,y)=>{
   const i=tileIndex(j,x,y),nx=(raw[i]-128)/135,ny=(raw[i+1]-128)/135,nz=sqrt(max(.01,1-nx*nx-ny*ny)),albedo=raw[i+2]/135
   const spec=[0,1,4,8].includes(j)
   const ray=max(0,-.42*nx-.66*ny+.623*nz),shine=max(0,-.24*nx-.37*ny+.897*nz)**(spec?29:16)
   const a=(.24+.74*ray)*albedo
   for(let k=0;k<3;k++)out[i+k]=clamp((weights[j][k]*a+shine*(spec?.57:.132))*255)
 })
 return out
}
async function main(){
 for(const [j,op] of [steel,relief,leather,twill,mail,fur,timber,brocade,lacquer].entries()){
   height=field();value=field();op();bake(j)
   console.log('baked',op.name)
 }
 // Align edge samples before lossy chroma subsampling. Prevent a hard tile seam
 // after hardware filtering while maintaining a periodic footprint on the model.
 for(let tile=0;tile<9;tile++)for(let u=0;u<N;u++)for(let c=0;c<3;c++)for(let axis=0;axis<2;axis++){
  const left=(t)=>tileIndex(tile,axis?u:t,axis?t:u)+c
  for(let edge=0;edge<2;edge++){
   const a=left(edge),b=left(N-edge-1),mid=(image[a]+image[b])/2
   const q=edge===0?.74:.21
   image[a]=clamp(image[a]+q*(mid-image[a]));image[b]=clamp(image[b]+q*(mid-image[b]))
  }
 }
 const enc=await sharp(image,{raw:fmt}).webp({quality:95,smartSubsample:true,effort:5}).toBuffer()
 fs.writeFileSync(folder+'atlas.webp',enc)
 const buf=await sharp(enc).raw().toBuffer()
 const preview=render(buf)
 await sharp(preview,{raw:fmt}).resize(909,909).png().toFile(folder+'sample.png')
 await sharp(preview,{raw:fmt}).png().toFile(folder+'detail.png')
 for(let j=0;j<9;j++){
   const sum=[0,0,0],square=[0,0,0],err=[0,0,0]
   each((x,y)=>{const base=tileIndex(j,x,y);for(let c=0;c<3;c++){const a=buf[base+c];sum[c]+=a;square[c]+=a*a;err[c]+=(a-image[base+c])**2}})
   const avg=sum.map(a=>a/(N*N)),dev=square.map((a,c)=>sqrt(a/(N*N)-avg[c]**2))
   console.log(j,avg.map(Math.round),dev.map(Math.round),err.map(a=>Math.round(sqrt(a/(N*N)))))
 }
 console.log('atlas size',enc.length)
}
main().catch(e=>{console.error(e);process.exitCode=1})

