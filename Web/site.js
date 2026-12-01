(() => {
  'use strict';
  const player=document.getElementById('player');
  const cover=document.getElementById('player-cover');
  const loading=document.getElementById('player-loading');
  const status=document.getElementById('player-status');
  const progress=document.getElementById('load-progress');
  const percent=document.getElementById('load-percent');
  const full=document.getElementById('fullscreen');
  const error=document.getElementById('load-error');
  let frame=null,watchdog=null,loadAttempt=0;
  function fail(message){
    clearTimeout(watchdog);loading.hidden=true;error.hidden=false;
    status.textContent=message||'No se pudo cargar BattleTime.';
  }
  async function load(){
    const attempt=++loadAttempt;
    if(frame)frame.remove();error.hidden=true;cover.hidden=true;loading.hidden=false;
    progress.value=0;percent.textContent='0 %';
    let playerUrl='game/';
    try{
      const response=await fetch('game/build-info.json',{cache:'no-store'});
      if(response.ok){const release=await response.json();if(/^[a-f0-9]{16}$/.test(release.buildId))playerUrl+='?v='+release.buildId;}
    }catch{}
    if(attempt!==loadAttempt)return;
    frame=document.createElement('iframe');frame.title='BattleTime — juego completo';frame.src=playerUrl;
    frame.allow='autoplay; fullscreen; gamepad';frame.allowFullscreen=true;
    frame.addEventListener('error',()=>fail('No se pudo abrir el juego.'));
    player.append(frame);full.disabled=false;status.textContent='Cargando el juego. La primera vez puede tardar más.';
    watchdog=setTimeout(()=>{status.textContent='La carga está tardando más de lo habitual. Puedes seguir esperando o abrir el juego aparte.';},180000);
  }
  document.getElementById('load-game').addEventListener('click',load);
  document.getElementById('retry-load').addEventListener('click',load);
  full.addEventListener('click',async()=>{
    try{if(document.fullscreenElement)await document.exitFullscreen();else if(player.requestFullscreen)await player.requestFullscreen();else window.open('game/','_blank','noopener');}
    catch{status.textContent='Este navegador no permite pantalla completa. Puedes abrir el juego aparte.';}
  });
  document.getElementById('exit-fullscreen').addEventListener('click',()=>document.exitFullscreen().catch(()=>{}));
  document.addEventListener('fullscreenchange',()=>{full.textContent=document.fullscreenElement?'Salir de pantalla completa':'Pantalla completa';});
  window.addEventListener('message',event=>{
    if(event.origin!==location.origin||!frame||event.source!==frame.contentWindow)return;
    const data=event.data;if(!data||data.type!=='battletime-loader')return;
    if(data.state==='progress'){const value=Math.max(0,Math.min(1,Number(data.progress)||0));progress.value=value;percent.textContent=Math.round(value*100)+' %';}
    else if(data.state==='ready'){clearTimeout(watchdog);loading.hidden=true;status.textContent='Juego listo. Haz clic dentro para activar el sonido y comenzar.';frame.focus();}
    else if(data.state==='error')fail('El juego no pudo iniciarse. Inténtalo de nuevo o ábrelo aparte.');
  });
})();
