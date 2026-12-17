const assert=require('assert/strict'),{EventEmitter}=require('events'),{createCaptureHost}=require('../app/capture-host.cjs');
function fixture(){const files=new Set(),children=[],timers=new Map();let seq=0;const fs={existsSync:p=>files.has(p),unlinkSync:p=>files.delete(p),writeFileSync:p=>files.add(p)};const host=createCaptureHost({fs,exe:'capture.exe',data:'data',spawn:()=>{const child=new EventEmitter();child.kill=()=>child.emit('exit',1);children.push(child);return child},later:fn=>{timers.set(++seq,fn);return seq},cancel:id=>timers.delete(id)});const tick=()=>{const [id,fn]=timers.entries().next().value;timers.delete(id);fn()};return {host,children,timers,tick,files}}
(async()=>{
let f=fixture();f.host.start();f.host.start();assert.equal(f.children.length,1);console.log('PASS repeated connect does not spawn duplicates');
f.children[0].emit('exit',0);assert.equal(f.host.state().running,false);assert.equal(f.host.state().retrying,true);f.tick();assert.equal(f.children.length,2);console.log('PASS unexpected clean exit reconnects');
f.host.setPaused(true);f.children[1].emit('exit',1);assert.equal(f.timers.size,0);f.host.setPaused(false);assert.equal(f.children.length,3);assert(f.host.state().running);console.log('PASS resume starts a missing worker');
const stopping=f.host.stop();f.children[2].emit('exit',0);await stopping;assert.equal(f.timers.size,0);console.log('PASS shutdown does not restart');
f=fixture();f.host.start();for(let i=0;i<4;i++){f.children.at(-1).emit('exit',1);if(i<3)f.tick()}assert.equal(f.timers.size,0);assert.equal(f.children.length,4);f.host.setPaused(false);assert.equal(f.children.length,5);console.log('PASS bounded retries and manual retry');
f=fixture();f.host.start();f.children[0].emit('error',Object.assign(Error('missing'),{code:'ENOENT'}));f.children[0].emit('exit',1);assert.equal(f.timers.size,1);console.log('PASS error and exit schedule one replacement');
})().catch(e=>{console.error(e);process.exitCode=1});
