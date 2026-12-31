"""Graba una build web de Unity fotograma a fotograma con reloj virtual."""
import json, os, threading, http.server, functools, time, base64
from playwright.sync_api import sync_playwright
CLOCK='''(()=>{let t=1000;const cb=new Map();let id=0;const real=performance.now.bind(performance);window.__real=real;let live=true;let off=0;
const now=()=>live?real()+off:t;performance.now=now;const D0=Date.now();const RD=Date;Date.now=()=>D0+now();
const raf=window.requestAnimationFrame.bind(window);window.requestAnimationFrame=f=>{if(live)return raf(()=>f(now()));cb.set(++id,f);return id;};const caf=window.cancelAnimationFrame.bind(window);window.cancelAnimationFrame=i=>{cb.delete(i);};
window.__freeze=()=>{t=now();live=false;};window.__step=ms=>{t+=ms;const l=[...cb.values()];cb.clear();for(const f of l)f(t);return l.length;};})();'''
PAGE='''<!doctype html><body style="margin:0;background:#a4d6f5;overflow:hidden"><canvas id="unity-canvas" tabindex="-1" style="width:%dpx;height:%dpx;display:block"></canvas><script src="%s"></script><script>
createUnityInstance(document.querySelector('#unity-canvas'),{dataUrl:%s,frameworkUrl:%s,codeUrl:%s,streamingAssetsUrl:"StreamingAssets",companyName:"KP",productName:"rec",productVersion:"1",devicePixelRatio:%s,webglContextAttributes:{preserveDrawingBuffer:true}}).then(u=>{window.__u=u;}).catch(e=>{window.__err=String(e);});</script>'''
class Q(http.server.SimpleHTTPRequestHandler):
    def log_message(s,*a): pass
class Rec:
    def __init__(s,build,w,h,dpr,port=8123):
        m=json.load(open(build+'/play.json')); s.w,s.h=w,h
        open(build+'/_rec.html','w').write(PAGE%(w,h,m['loader'],json.dumps(m['data']),json.dumps(m['framework']),json.dumps(m['code']),dpr))
        srv=http.server.ThreadingHTTPServer(('127.0.0.1',port),functools.partial(Q,directory=build)); threading.Thread(target=srv.serve_forever,daemon=True).start()
        s.pw=sync_playwright().start(); s.br=s.pw.chromium.launch(args=['--use-angle=swiftshader','--enable-webgl','--ignore-gpu-blocklist','--enable-unsafe-swiftshader'])
        s.ctx=s.br.new_context(viewport={'width':w,'height':h},device_scale_factor=dpr); s.p=s.ctx.new_page(); s.log=[]
        s.p.on('console',lambda c:s.log.append(c.text)); s.p.on('pageerror',lambda e:s.log.append('ERR '+str(e))); s.p.add_init_script(CLOCK); s.url=f'http://127.0.0.1:{port}/_rec.html'
    def open(s,wait=8):
        t=time.time(); s.p.goto(s.url); s.p.wait_for_function('window.__u||window.__err',timeout=240000); print('carga',round(time.time()-t,1),s.p.evaluate('window.__err')); s.p.wait_for_timeout(wait*1000)
    def freeze(s): s.p.evaluate('__freeze()')
    def step(s,n=1,ms=1000/30):
        for _ in range(n): s.p.evaluate('ms=>__step(ms)',ms)
    def shot(s,path,q=92): s.p.screenshot(path=path,**({'type':'jpeg','quality':q} if path.endswith('jpg') else {}))
