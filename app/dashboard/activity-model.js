(function(root){
 function selfDeath(e,player){if(e.Kind==='death')return e.Target===player;const name=String(player??'').replace(/[.*+?^${}()|[\]\\]/g,'\\$&');return new RegExp('^(?:c?lan member )?'+name+' (?:was killed|has died|died)(?:[ .]|$)','i').test(e.Text??'')||/^(?:You|ou) (?:have been killed|have died|died)\b/i.test(e.Text??'');}
 function create(){let zeros=0,zeroAt='',wasDead=false,lifeAt=-Infinity,revivedUntil=0;return function step(s,now){
  const events=s?.session?.events??[],source=Date.parse(s?.sourceAt??s?.lastCapture??''),lag=Number.isFinite(source)?Math.max(0,now-source):Infinity;
  const live=!!s?.active&&now-Date.parse(s.at)<2000&&lag<3000;
  const signals=events.map(e=>({at:Date.parse(e.At),dead:selfDeath(e,s?.player),alive:e.Kind==='revive'&&e.Target===s?.player||e.Kind==='damage_out'&&e.Actor===s?.player||e.Kind==='skill'&&(!e.Actor||e.Actor===s?.player)}));
  if(s?.life)signals.push({at:Date.parse(s.life.at),dead:s.life.state==='dead',alive:s.life.state==='alive'});
  for(const e of signals.sort((a,b)=>a.at-b.at))if(e.at>lifeAt&&e.at<=now&&(e.dead||e.alive)){if(wasDead&&e.alive&&now-e.at<3000)revivedUntil=now+1800;wasDead=e.dead;lifeAt=e.at;}
  const hp=s?.vitals?.HP,hpAt=s?.vitalsAt?.HP??s?.sourceAt??s?.lastCapture,hpTime=Date.parse(hpAt);
  const hudLive=(s?.hudActive===true||live)&&now-Date.parse(s.at)<2000;
  const validHP=hudLive&&now-hpTime>=0&&now-hpTime<5000&&Number.isFinite(hp?.current)&&hp.current>=0&&hp.max>0&&hp.current<=hp.max;
  if(validHP&&hpAt!==zeroAt){zeroAt=hpAt;zeros=hp.current===0?zeros+1:0;if(hpTime>lifeAt){if(hp.current===0&&zeros>=2){wasDead=true;lifeAt=hpTime;}else if(hp.current>0){if(wasDead)revivedUntil=now+1800;wasDead=false;lifeAt=hpTime;}}}
  const recent=events.filter(e=>{const age=now-Date.parse(e.At);return age>=0&&age<4500});
  const hit=recent.filter(e=>(e.Kind==='damage_out'&&e.Actor===s.player)||(e.Kind==='damage_in'&&e.Target===s.player));
  const heal=recent.filter(e=>e.Kind==='heal'&&(!e.Target||e.Target===s.player)).at(-1);
  const fast=s?.fastCombat,fastLive=!!fast&&['damage_out','damage_in'].includes(fast.kind)&&fast.value>0&&now-Date.parse(fast.at)>=0&&now-Date.parse(fast.at)<2500&&now-Date.parse(s.at)<2000;
  const amount=hit.filter(e=>now-Date.parse(e.At)<2000).reduce((n,e)=>n+e.Value,0),intensity=(live||fastLive)&&!wasDead?Math.min(1,Math.log10(1+Math.max(amount,fastLive?fast.value:0))/4):0;
  const state=wasDead?'dead':validHP&&hp.current/hp.max<.15&&hp.current>0?'critical':fastLive?'combat':!live?'waiting':now<revivedUntil?'revive':heal&&now-Date.parse(heal.At)<1200?'heal':hit.length?'combat':validHP&&hp.current===0?'unknown':'idle';
  const skill=recent.filter(e=>e.Kind==='skill').at(-1),cast=s?.cast;
  const observedCast=live&&!wasDead&&cast?.active&&now-Date.parse(cast.at)<1000,measured=observedCast&&Number.isFinite(cast.progress)&&cast.progress>=0&&cast.progress<=1;
  const skillFresh=live&&!wasDead&&skill&&now-Date.parse(skill.At)<2400;
  const bar=observedCast?{mode:measured?'casting':'casting-unknown',progress:measured?cast.progress:0,label:(cast.name||'Habilidad')+' · casteando'}:skillFresh?{mode:'used',progress:1,label:skill.Name+' · uso detectado'}:{mode:'off',progress:0,label:wasDead?'DEAD · sin habilidad activa':live?'Esperando habilidad':'Sin lectura activa'};
  return {live,fastLive,lag,state,intensity,bar,lifeStale:wasDead&&!validHP&&now-lifeAt>=3000};
 };}
 const api={create};if(typeof module!=='undefined')module.exports=api;else root.LiveActivity=api;
})(typeof window!=='undefined'?window:globalThis);
