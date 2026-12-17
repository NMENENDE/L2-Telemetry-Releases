function limit(promise, ms, onTimeout) {
 let timer;
 return Promise.race([promise,new Promise((_,reject)=>{timer=setTimeout(()=>{onTimeout?.();reject(Object.assign(new Error('Tiempo agotado'),{code:'UPDATE_TIMEOUT'}));},ms);})]).finally(()=>clearTimeout(timer));
}
async function checkUpdates(app,report=()=>{},deps={}) {
 if(!app.isPackaged)return 'Modo local · actualizaciones automáticas disponibles en la instalación';
 const updater=deps.updater??require('electron-updater').autoUpdater;
 const Token=deps.CancellationToken??require('builder-util-runtime').CancellationToken;
 const token=new Token();let downloaded=false;
 const onError=()=>{};
 const progress=p=>report({text:'Descargando actualización · '+Math.round(p.percent??0)+'%',progress:p.percent??0,ready:false});
 updater.autoDownload=false;updater.autoInstallOnAppQuit=false;updater.allowPrerelease=false;updater.allowDowngrade=false;
 updater.on('error',onError);updater.on('download-progress',progress);
 try {
  report({text:'Buscando actualizaciones…',ready:false,progress:10});
  const result=await limit(updater.checkForUpdates(),deps.checkTimeout??15000);
  if(!result)throw Object.assign(new Error('Sin respuesta'),{code:'EMPTY_RESPONSE'});
  if(!result.isUpdateAvailable)return 'Versión '+app.getVersion()+' · al día';
  report({text:'Nueva versión '+result.updateInfo.version+' · descargando…',ready:false,progress:15});
  const files=await limit(updater.downloadUpdate(token),deps.downloadTimeout??600000,()=>token.cancel());
  if(!files?.length)throw Object.assign(new Error('Descarga incompleta'),{code:'EMPTY_DOWNLOAD'});
  downloaded=true;
  report({text:'Actualización verificada · reiniciando para instalar…',ready:false,progress:100});
  // electron-updater verifies the package checksum and configured publisher before this point.
  updater.quitAndInstall(false,true);
  return null;
 } catch(error) {
  if(!downloaded)token.cancel();
  const code=String(error?.code??'');deps.log?.({at:new Date().toISOString(),code:code||'UPDATE_ERROR',message:String(error?.message??'').split('\n')[0].slice(0,400)});
  if((code==='ERR_XML_MISSED_ELEMENT'&&/No published versions on GitHub/i.test(error.message))||code==='ERR_UPDATER_LATEST_VERSION_NOT_FOUND'||code==='ERR_UPDATER_NO_PUBLISHED_VERSIONS')return 'Todavía no hay una versión publicada · podés iniciar';
  if(code==='UPDATE_TIMEOUT')return 'La búsqueda o descarga tardó demasiado · podés iniciar y reintentar al abrir';
  if(code==='ERR_UPDATER_INVALID_SIGNATURE'||/checksum|sha512/i.test(String(error?.message)))return 'No se pudo verificar la actualización · se conserva esta versión';
  return 'No se pudo actualizar · se conserva la versión '+app.getVersion()+' · reintento al abrir';
 } finally {updater.removeListener('download-progress',progress);updater.removeListener('error',onError);}
}
module.exports={checkUpdates};
