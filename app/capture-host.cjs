const path=require('node:path');
function createCaptureHost({spawn,fs,exe,data,onChange=()=>{},log=()=>{},later=setTimeout,cancel=clearTimeout}){
 let child=null,paused=false,closing=false,retries=0,retryTimer=null,lastExit=null;
 const control=name=>path.join(data,name+'.capture');
 const remove=name=>{if(fs.existsSync(control(name)))fs.unlinkSync(control(name))};
 const state=()=>({running:!!child,paused,retrying:!!retryTimer,lastExit});
 const changed=()=>onChange(state());
 function schedule(){if(closing||paused||retryTimer||retries>=3)return;const delay=[1000,3000,10000][retries++];retryTimer=later(()=>{retryTimer=null;start(false)},delay);changed()}
 function start(manual=false){if(closing||child||paused)return;if(manual)retries=0;if(retryTimer){cancel(retryTimer);retryTimer=null}remove('stop');remove('pause');
  try{const proc=spawn(exe,['--data',data],{windowsHide:true,stdio:'ignore'});child=proc;lastExit=null;let ended=false;
   const finish=reason=>{if(ended)return;ended=true;if(child===proc)child=null;lastExit=reason;log({event:'capture-exit',reason});changed();schedule()};
   proc.once('error',error=>finish(String(error.code??error.message)));proc.once('exit',(code,signal)=>finish(signal??code));changed();
  }catch(error){lastExit=String(error.code??error.message);log({event:'capture-start-error',reason:lastExit});changed();schedule()}
 }
 function setPaused(value){paused=!!value;if(retryTimer){cancel(retryTimer);retryTimer=null}if(paused)fs.writeFileSync(control('pause'),'pause');else{remove('pause');start(true)}changed()}
 function stop(){closing=true;if(retryTimer){cancel(retryTimer);retryTimer=null}fs.writeFileSync(control('stop'),'stop');const proc=child;if(!proc)return Promise.resolve();return new Promise(resolve=>{let done=false;const end=()=>{if(done)return;done=true;cancel(timeout);resolve()};const timeout=later(()=>{proc.kill();end()},5000);proc.once('exit',end);proc.once('error',end)})}
 return {start,setPaused,stop,state};
}
module.exports={createCaptureHost};
