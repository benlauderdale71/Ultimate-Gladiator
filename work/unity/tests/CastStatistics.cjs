'use strict'
// These are whole-frame image statistics. They are sensitive to movement,
// JPEG noise and silhouettes. None of them estimates perceived realism.
const assert = require('node:assert/strict')
function measure(rgb,width,height) {
  assert(width>=5 && height>=5 && rgb.length===3*width*height)
  const luma = new Float32Array(width*height)
  let chroma=0, clipped=0, fine=0, contrast=0
  for(let i=0,k=0;i<rgb.length;i+=3,k++){
    const r=rgb[i],g=rgb[i+1],b=rgb[i+2]
    luma[k]=.2126*r+.7152*g+.0722*b
    const hi=Math.max(r,g,b)
    chroma+=hi-Math.min(r,g,b)
    if(hi===255) clipped++
  }
  for(let y=2;y<height-2;y++)for(let x=2;x<width-2;x++){
    const k=y*width+x
    const mean=.25*(luma[k-1]+luma[k+1]+luma[k-width]+luma[k+width])
    fine+=Math.abs(luma[k]-mean)
    const dx=luma[k-2]-luma[k+2],dy=luma[k-2*width]-luma[k+2*width]
    contrast+=Math.sqrt(dx*dx+dy*dy)
  }
  const area=(height-4)*(width-4)
  return {fine:fine/area,contrast:contrast/area,chroma:chroma/luma.length,clipped:100*clipped/luma.length}
}
function compare(a,b) {
  const diffs={}
  for (const key of ['fine','contrast','chroma']) {
    diffs[key]=a[key]>0?100*(b[key]/a[key]-1):null
  }
  return {...diffs,clipBefore:a.clipped,clipAfter:b.clipped}
}
module.exports={measure,compare}
