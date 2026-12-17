(function(root){
 function create(){let zeros=0,zeroAt='',wasDead=false,revivedUntil=0;return function step(s,now){
  const events=s?.session?.events??[],source=Date.parse(s?.sourceAt??s?.lastCapture??''),lag=Number.isFinite(source)?Math.max(0,now-source):Infinity;
  const live=!!s?.active&&now-Date.parse(s.at)<2000&&lag<3000;
  const recent=events.filter(e=>{const age=now-Date.parse(e.At);return age>=0&&age<4500});
  const hp=s?.vitals?.HP,hpAt=s?.vitalsAt?.HP??s?.sourceAt??s?.lastCapture;
  const validHP=live&&Number.isFinite(hp?.current)&&hp.current>=0&&hp.max>0;
  if(validHP&&hpAt!==zeroAt){zeroAt=hpAt;zeros=hp.current===0?zeros+1:0;}
  const dead=validHP&&hp.current===0&&zeros>=2;
  if(wasDead&&validHP&&hp.current>0)revivedUntil=now+1800;
  if(validHP)wasDead=dead;
  const hit=recent.filter(e=>(e.Kind==='damage_out'&&e.Actor===s.player)||(e.Kind==='damage_in'&&e.Target===s.player));
  const heal=recent.filter(e=>e.Kind==='heal').at(-1);
  const amount=hit.filter(e=>now-Date.parse(e.At)<2000).reduce((n,e)=>n+e.Value,0);
  const intensity=Math.min(1,Math.log10(1+amount)/4);
  const state=!live?'waiting':dead?'dead':validHP&&hp.current/hp.max<.15?'critical':now<revivedUntil?'revive':heal&&now-Date.parse(heal.At)<1200?'heal':hit.length?'combat':validHP&&hp.current===0?'unknown':'idle';
  const skill=recent.filter(e=>e.Kind==='skill').at(-1),cast=s?.cast;
  const observedCast=live&&cast?.active&&now-Date.parse(cast.at)<1000;const measured=observedCast&&Number.isFinite(cast.progress)&&cast.progress>=0&&cast.progress<=1;
  const skillFresh=live&&skill&&now-Date.parse(skill.At)<2400;
  const bar=observedCast?{mode:measured?'casting':'casting-unknown',progress:measured?cast.progress:0,label:(cast.name||'Habilidad')+' · casteando'}:skillFresh?{mode:'used',progress:1,label:skill.Name+' · uso detectado'}:{mode:'off',progress:0,label:live?'Esperando habilidad':'Sin lectura activa'};
  return {live,lag,state,intensity,bar};
 };}
 const api={create};if(typeof module!=='undefined')module.exports=api;else root.LiveActivity=api;
})(typeof window!=='undefined'?window:globalThis);
