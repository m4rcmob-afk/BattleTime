"""Prepare the static WebGL player after WebReleaseBuilder finishes."""
import json
import hashlib
import subprocess
from datetime import datetime, timezone
from pathlib import Path

root = Path(__file__).resolve().parents[1]
player = root / 'Web/game'
build = player / 'Build'
assets = {}
previous_path = player / 'build-info.json'
previous = json.loads(previous_path.read_text(encoding='utf-8')) if previous_path.exists() else {}

def digest(path):
    result = hashlib.sha256()
    with path.open('rb') as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b''):
            result.update(chunk)
    return result.hexdigest()

def asset(suffix):
    matches = list(build.glob('*' + suffix))
    if len(matches) != 1:
        raise RuntimeError(f'Expected one {suffix} file, got {len(matches)}')
    return file_asset(matches[0])

def file_asset(path):
    checksum = digest(path)
    assets[path.name] = {'sha256': checksum, 'bytes': path.stat().st_size}
    return 'Build/' + path.name + '?v=' + checksum[:16]

def prepare_data():
    matches = list(build.glob('*.data.unityweb'))
    if len(matches) == 1:
        path = matches[0]
        data = {'name': path.name, 'sha256': digest(path), 'bytes': path.stat().st_size, 'parts': []}
        if path.stat().st_size <= 100 * 1024 * 1024:
            return file_asset(path), [], data
        with path.open('rb') as stream:
            for index in range(1000):
                chunk = stream.read(48 * 1024 * 1024)
                if not chunk:
                    break
                part = build / (path.name + '.part' + str(index + 1).zfill(2))
                part.write_bytes(chunk)
                data['parts'].append(part.name)
        path.unlink()
    elif not matches and previous.get('data', {}).get('parts'):
        data = previous['data']
    else:
        raise RuntimeError(f'Expected one data file or a prepared split build, got {len(matches)}')
    parts = []
    combined = hashlib.sha256()
    size = 0
    for name in data['parts']:
        if Path(name).name != name:
            raise RuntimeError('Invalid data part name')
        path = build / name
        url = file_asset(path)
        parts.append({'url': url, **assets[path.name]})
        with path.open('rb') as stream:
            for chunk in iter(lambda: stream.read(1024 * 1024), b''):
                combined.update(chunk)
                size += len(chunk)
    if combined.hexdigest() != data['sha256'] or size != data['bytes']:
        raise RuntimeError('Split data failed integrity validation')
    return 'Build/' + data['name'], parts, data

data_url, data_parts, data_info = prepare_data()

config = {
    'dataUrl': data_url,
    'frameworkUrl': asset('.framework.js.unityweb'),
    'codeUrl': asset('.wasm.unityweb'),
    'streamingAssetsUrl': 'StreamingAssets',
    'companyName': 'Los brawhallas',
    'productName': 'BattleTime',
    'productVersion': '1.0',
    'devicePixelRatio': 1,
}
if data_parts:
    config['dataParts'] = data_parts
    config['dataBytes'] = data_info['bytes']
loader = asset('.loader.js')
source_commit = subprocess.run(['git', 'rev-parse', 'HEAD'], cwd=root,
                               check=True, capture_output=True, text=True).stdout.strip()
build_id = hashlib.sha256(json.dumps(assets, sort_keys=True).encode()).hexdigest()[:16]
release = {
    'buildId': build_id,
    'sourceCommit': source_commit,
    'builtAtUtc': datetime.now(timezone.utc).isoformat(),
    'unityVersion': (root / 'ProjectSettings/ProjectVersion.txt').read_text().splitlines()[0].split(': ', 1)[1],
    'assets': assets,
    'data': data_info,
}
if previous.get('buildId') == build_id:
    release['sourceCommit'] = previous['sourceCommit']
    release['builtAtUtc'] = previous['builtAtUtc']
config['productVersion'] = '1.0-' + build_id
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
let dataBlobUrl=null;
function releaseData(){if(dataBlobUrl){URL.revokeObjectURL(dataBlobUrl);dataBlobUrl=null;}}
function report(state,extra={}){if(window.parent!==window)window.parent.postMessage({type:'battletime-loader',state,...extra},location.origin);}
function fail(message){releaseData();console.error('BattleTime:',message);document.getElementById('label').textContent='La carga se ha interrumpido';document.getElementById('progress').hidden=true;document.getElementById('error').style.display='block';overlay.style.display='flex';report('error');}
canvas.addEventListener('keydown',e=>{if(['ArrowUp','ArrowDown','ArrowLeft','ArrowRight',' '].includes(e.key))e.preventDefault();});
const config=__CONFIG__;
const splitData=!!config.dataParts?.length;
function progress(value){document.getElementById('progress').value=value;document.getElementById('label').textContent='Cargando '+Math.round(value*100)+' %';report('progress',{progress:value});}
async function prepareData(){
  if(!splitData)return;
  const buffers=[];let loaded=0;
  for(const part of config.dataParts){
    const response=await fetch(part.url,{cache:'force-cache'});
    if(!response.ok)throw new Error('No se pudo descargar una parte del juego.');
    const buffer=await response.arrayBuffer();
    if(buffer.byteLength!==part.bytes)throw new Error('Descarga incompleta. Vuelve a intentarlo.');
    const checksum=Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',buffer))).map(value=>value.toString(16).padStart(2,'0')).join('');
    if(checksum!==part.sha256)throw new Error('No se pudo verificar la descarga. Vuelve a intentarlo.');
    buffers.push(buffer);loaded+=buffer.byteLength;progress(.65*loaded/config.dataBytes);
  }
  dataBlobUrl=URL.createObjectURL(new Blob(buffers,{type:'application/octet-stream'}));
  config.dataUrl=dataBlobUrl;config.cacheControl=url=>url===dataBlobUrl?'no-store':'must-revalidate';
  delete config.dataParts;delete config.dataBytes;
}
config.showBanner=(message,type)=>{if(type==='error')fail(message);else console.warn(message);};
const script=document.createElement('script');script.src=__LOADER__;
script.onerror=()=>fail('No se pudo descargar el cargador.');
script.onload=()=>prepareData().then(()=>createUnityInstance(canvas,config,value=>progress(splitData ? .65+.35*value : value))).then(instance=>{releaseData();window.unityInstance=instance;overlay.style.display='none';canvas.focus();report('ready');}).catch(fail);
document.body.appendChild(script);
</script></body></html>
'''
(player / 'index.html').write_text(template.replace('__CONFIG__', json.dumps(config, ensure_ascii=False)).replace('__LOADER__', json.dumps(loader)), encoding='utf-8')
(player / 'build-info.json').write_text(json.dumps(release, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print('Web player prepared:', ', '.join(p.name for p in build.iterdir()))
print('Build:', build_id, 'Source:', source_commit)
