const {EventEmitter}=require('events');const assert=require('assert/strict');const {checkUpdates}=require('../app/updater.cjs');
const app={isPackaged:true,getVersion:()=> '0.15.5'};class Token{cancel(){this.cancelled=true}}
function fake(check,download=()=>Promise.resolve(['setup.exe'])){const u=new EventEmitter();u.checkForUpdates=check;u.downloadUpdate=download;u.quitAndInstall=(silent,restart)=>{u.installed={silent,restart}};return u;}
async function run(label,u,verify,options={}){const messages=[];const result=await checkUpdates(app,s=>messages.push(s),{updater:u,CancellationToken:Token,...options});verify(result,u,messages);assert.equal(u.listenerCount('download-progress'),0);console.log('PASS '+label);}
(async()=>{
await run('versión vigente',fake(async()=>({isUpdateAvailable:false})),(r,u)=>{assert.match(r,/al día/);assert.equal(u.installed,undefined)});
await run('descarga antes de instalar',fake(async()=>({isUpdateAvailable:true,updateInfo:{version:'0.15.6'}})),(r,u)=>{assert.equal(r,null);assert.deepEqual(u.installed,{silent:false,restart:true});assert.equal(u.autoInstallOnAppQuit,false)});
await run('sin publicaciones',fake(async()=>{throw Object.assign(new Error(),{code:'ERR_UPDATER_NO_PUBLISHED_VERSIONS'})}),(r,u)=>{assert.match(r,/no hay una versión/);assert.equal(u.installed,undefined)});
await run('feed vacío de GitHub',fake(async()=>{throw Object.assign(new Error('No published versions on GitHub'),{code:'ERR_XML_MISSED_ELEMENT'})}),(r,u)=>{assert.match(r,/no hay una versión/);assert.equal(u.installed,undefined)});
await run('fallo de red permite iniciar',fake(async()=>{throw Error('offline')}),(r,u)=>{assert.match(r,/se conserva/);assert.equal(u.installed,undefined)});
await run('checksum rechazado no instala',fake(async()=>({isUpdateAvailable:true,updateInfo:{version:'0.15.6'}}),async()=>{throw Error('sha512 checksum mismatch')}),(r,u)=>{assert.match(r,/verificar/);assert.equal(u.installed,undefined)});
await run('firma rechazada no instala',fake(async()=>({isUpdateAvailable:true,updateInfo:{version:'0.15.6'}}),async()=>{throw Object.assign(new Error(),{code:'ERR_UPDATER_INVALID_SIGNATURE'})}),(r,u)=>{assert.match(r,/verificar/);assert.equal(u.installed,undefined)});
await run('timeout búsqueda',fake(()=>new Promise(()=>{})),(r,u)=>{assert.match(r,/tardó demasiado/);assert.equal(u.installed,undefined)},{checkTimeout:5});
let cancelled;await run('timeout descarga cancela',fake(async()=>({isUpdateAvailable:true,updateInfo:{version:'0.15.6'}}),t=>{cancelled=t;return new Promise(()=>{})}),(r,u)=>{assert.match(r,/tardó demasiado/);assert.equal(cancelled.cancelled,true);assert.equal(u.installed,undefined)},{downloadTimeout:5});
await run('descarga vacía no instala',fake(async()=>({isUpdateAvailable:true,updateInfo:{version:'0.15.6'}}),async()=>[]),(r,u)=>{assert.match(r,/se conserva/);assert.equal(u.installed,undefined)});
})().catch(e=>{console.error(e);process.exitCode=1});
