'use strict'
// Read-only NVIDIA board telemetry. This includes other applications and
// loading screens. Never substitute board utilization for frame duration.
// node work/unity/tests/MeasureNvidia.cjs 120 [optional-stop-file] > gpu.csv
const {spawn} = require('node:child_process')
const fs = require('node:fs')
const seconds = Number(process.argv[2] || '120'), stop = process.argv[3]
if (!Number.isInteger(seconds) || seconds < 1 || seconds > 3600) throw Error('Use 1 to 3600 seconds')
const fields = 'timestamp,index,pstate,temperature.gpu,utilization.gpu,utilization.memory,memory.used,memory.total,clocks.gr,clocks.mem,power.draw'
const sensor = spawn('nvidia-smi', ['--query-gpu='+fields, '--format=csv,noheader,nounits', '--loop-ms=500'], {windowsHide:true,stdio:['ignore','pipe','inherit']})
const deadline = Date.now()+1000*seconds
let count=0, buffer='', stopped=false
process.stdout.write(fields+'\n')
const timer = setInterval(()=>{
  if (Date.now() >= deadline || (stop && fs.existsSync(stop))) {
    stopped=true
    clearInterval(timer)
    sensor.kill()
  }
},500)
sensor.stdout.setEncoding('utf8')
sensor.stdout.on('data',chunk=>{
  const lines=(buffer+chunk).split(/\r?\n/)
  buffer=lines.pop()
  for (const line of lines) {
    if (line.split(',').length !== fields.split(',').length) continue
    process.stdout.write(line+'\n')
    count++
  }
})
sensor.on('error',err=>{console.error(err.message);process.exitCode=1})
sensor.on('close',code=>{
  clearInterval(timer)
  if (!count || (!stopped && code!==0)) {
    console.error('No complete NVIDIA telemetry session')
    process.exitCode=1
  }
})
