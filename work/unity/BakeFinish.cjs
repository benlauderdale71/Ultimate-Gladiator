'use strict'
// Four seamless height fields in physical units. Red and green carry signed
// relief slopes. Blue stores the local pigment and roughness variation.
const fs=require('node:fs'),path=require('node:path'),sharp=require('sharp')
const out=path.resolve(__dirname,'../../Unity/Assets/Resources/Desktop')
const N=384,T=2*Math.PI, {floor,sin,cos,exp,min,max,sqrt}=Math
const tile=(v,n)=>(v%n+n)%n
function hash(x,y,s){
  let z=Math.imul(x,1637381)^Math.imul(y,812233)^Math.imul(s,15485863)
  z=Math.imul(z^(z>>>16),0x7feb352d);z=Math.imul(z^(z>>>15),0x846ca68b)
  return ((z^(z>>>16))>>>0)/4294967296
}
const curve=f=>f*f*(3-2*f)
function noise(u,v,w,h=w,seed=131){
  const x=floor(u*w),y=floor(v*h),a=curve(u*w-x),b=curve(v*h-y)
  const at=(i,j)=>hash(tile(i,w),tile(j,h),seed)-.5
  return (1-b)*((1-a)*at(x,y)+a*at(x+1,y))+b*((1-a)*at(x,y+1)+a*at(x+1,y+1))
}
function cell(u,v,scale){
  const x=u*scale,y=v*scale
  let a=8,b=8
  for(let j=floor(y)-1;j<=floor(y)+1;j++)for(let i=floor(x)-1;i<=floor(x)+1;i++){
    const f=tile(i,scale),g=tile(j,scale)
    const p=i+.12+.76*hash(f,g,41)-x,q=j+.12+.76*hash(f,g,317)-y,d=p*p+q*q
    if(d<a){b=a;a=d}else if(d<b)b=d
  }
  return [sqrt(a),sqrt(b)-sqrt(a)]
}
const fields={
  Dermis(u,v){
    const [r,e]=cell(u+.007*noise(u,v,29),v+.006*noise(v,u,13),51)
    return .24*noise(u,v,14)+.29*noise(u,v,47)+.13*noise(u,v,142)
        -.57*exp(-r*r*62)-.18*exp(-e*27)
  },
  Twill(u,v){
    // Stagger the raised warp by one pick on each row, over two, under one.
    const x=48*u+.14*noise(u,v,9),y=48*v+.11*noise(u,v,15)
    const warp=cos(T*x),weft=cos(T*y),phase=cos(T*(floor(x+.5)-floor(y+.5))/3)
    return .22*(phase>.1?weft:warp)+.13*(weft+warp)+.1*noise(u,v,64,13)
        +.09*noise(u,v,7)+.055*sin(T*(x*3+y))
  },
  Forging(u,v){
    const [r,e]=cell(u,v,13),p=cell(u,v,38)[0]
    const grain=noise(u,v,5,161)+noise(u,v,17,256)*.48
    const groove=noise(u,v,4,48)
    return .43*noise(u,v,9)+.25*noise(u,v,34)+.09*grain-.36*max(0,1-3.4*r*r)
        -.43*exp(-p*p*98)-.26*exp(-groove*groove*610)*max(0,noise(v,u,15)*3)
  },
  Hide(u,v){
    const a=u+.024*noise(u,v,11)+.005*noise(v,u,47)
    const b=v+.023*noise(v,u,9)+.004*noise(u,v,33)
    const [r,e]=cell(a,b,27),fold=cell(a,b,7)[1]
    return .26*noise(u,v,13)+.23*noise(u,v,81)-.37*exp(-e*11)
        -.24*exp(-fold*37)+.095*cos(r*4)
  }
}
async function bake(){
  for(const [name,f] of Object.entries(fields)){
    const values=new Float64Array(N*N)
    let mean=0
    for(let i=0;i<N*N;i++)mean+=values[i]=f((i%N)/N,floor(i/N)/N)
    mean/=N*N
    const h=(x,y)=>values[tile(y,N)*N+tile(x,N)]-mean
    const buf=Buffer.alloc(3*N*N)
    const encode=a=>max(0,min(255,128+Math.round(a*188)))
    for(let y=0;y<N;y++)for(let x=0;x<N;x++){
      const i=3*(N*y+x)
      buf[i]=encode(h(x-1,y)-h(x+1,y))
      buf[i+1]=encode(h(x,y-1)-h(x,y+1))
      buf[i+2]=encode(h(x,y))
    }
    const file=path.join(out,name+'.bytes')
    if(process.argv.includes('--check')){
      const pixels=await sharp(fs.readFileSync(file)).raw().toBuffer()
      if(!pixels.equals(buf))throw Error(name+' differs from source')
    }else fs.writeFileSync(file,await sharp(buf,{raw:{width:N,height:N,channels:3}}).png().toBuffer())
    console.log(name,N,fs.statSync(file).size)
  }
}
bake().catch(e=>{console.error(e);process.exitCode=1})
