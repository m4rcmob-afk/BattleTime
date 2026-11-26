"""Prepare the static WebGL player after WebReleaseBuilder finishes."""
import json
from pathlib import Path

root = Path(__file__).resolve().parents[1]
player = root / 'Web/game'
build = player / 'Build'

def asset(suffix):
    matches = list(build.glob('*' + suffix))
    if len(matches) != 1:
        raise RuntimeError(f'Expected one {suffix} file, got {len(matches)}')
    return 'Build/' + matches[0].name

config = {
    'dataUrl': asset('.data.unityweb'),
    'frameworkUrl': asset('.framework.js.unityweb'),
    'codeUrl': asset('.wasm.unityweb'),
    'streamingAssetsUrl': 'StreamingAssets',
    'companyName': 'Los brawhallas',
    'productName': 'BattleTime',
    'productVersion': '1.0',
    'devicePixelRatio': 1,
}
loader = asset('.loader.js')
template = '''<!doctype html>
<html lang="es"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover">
<meta name="theme-color" content="#08070d"><title>BattleTime — Jugar</title>
<link rel="icon" href="../favicon.svg">
<style>
*{box-sizing:border-box}html,body{margin:0;width:100%;height:100%;overflow:hidden;background:#000;color:#eee;font:16px/1.6 system-ui,sans-serif}
body{display:flex;align-items:center;justify-content:center}canvas{display:block;width:min(100vw,177.7778vh);height:min(100vh,56.25vw);outline:0;touch-action:none}
#loading{position:fixed;inset:0;display:flex;align-items:center;justify-content:center;flex-direction:column;gap:20px;background:#08070d;text-align:center;padding:24px}
.heart{width:40px;height:36px;background:#ffcf4a;clip-path:polygon(0 13%,13% 0,37% 0,50% 17%,63% 0,87% 0,100% 13%,100% 50%,50% 100%,0 50%)}
progress{width:min(300px,80vw);height:8px;accent-color:#ffcf4a}p{margin:0;color:#bdb4ca}a{color:#ffcf4a}#error{display:none;max-width:550px}button{background:#ffcf4a;color:#17100a;border:0;padding:12px 22px;font:inherit;cursor:pointer}
</style></head><body>
<canvas id="unity-canvas" width="1920" height="1080" tabindex="0" aria-label="BattleTime. Usa flechas o WASD para moverte y Z o Enter para confirmar."></canvas>
<div id="loading" role="status"><div class="heart" aria-hidden="true"></div><strong>BATTLE<span style="color:#ffcf4a">TIME</span></strong><p id="label">Preparando la batalla…</p><progress id="progress" max="1" value="0"></progress><div id="error"><p>No se pudo iniciar el juego. Recarga la página o prueba un navegador con WebGL 2.</p><button onclick="location.reload()">Reintentar</button> <a href="../">Volver al sitio</a></div></div>
<script>
'use strict';
const canvas=document.getElementById('unity-canvas');
const overlay=document.getElementById('loading');
function report(state,extra={}){if(window.parent!==window)window.parent.postMessage({type:'battletime-loader',state,...extra},location.origin);}
function fail(message){console.error('BattleTime:',message);document.getElementById('label').textContent='La carga se ha interrumpido';document.getElementById('progress').hidden=true;document.getElementById('error').style.display='block';overlay.style.display='flex';report('error');}
canvas.addEventListener('keydown',e=>{if(['ArrowUp','ArrowDown','ArrowLeft','ArrowRight',' '].includes(e.key))e.preventDefault();});
const config=__CONFIG__;
config.showBanner=(message,type)=>{if(type==='error')fail(message);else console.warn(message);};
const script=document.createElement('script');script.src=__LOADER__;
script.onerror=()=>fail('No se pudo descargar el cargador.');
script.onload=()=>createUnityInstance(canvas,config,value=>{document.getElementById('progress').value=value;document.getElementById('label').textContent='Cargando '+Math.round(value*100)+' %';report('progress',{progress:value});}).then(instance=>{window.unityInstance=instance;overlay.style.display='none';canvas.focus();report('ready');}).catch(fail);
document.body.appendChild(script);
</script></body></html>
'''
(player / 'index.html').write_text(template.replace('__CONFIG__', json.dumps(config, ensure_ascii=False)).replace('__LOADER__', json.dumps(loader)), encoding='utf-8')
print('Web player prepared:', ', '.join(p.name for p in build.iterdir()))
