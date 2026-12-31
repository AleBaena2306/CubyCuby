from rec import *
import struct
class Ses(Rec):
    """Abre la build con una partida guardada."""
    def __init__(s,dpr=2,port=8123,build='/home/claude/rec/full'):
        super().__init__(build,360,640,dpr,port); s.n=0; s.dir=None
        s.p.goto(s.url); s.p.wait_for_function('window.__u||window.__err',timeout=240000); s.p.wait_for_timeout(6000)
        s.key=s.p.evaluate(DB+"(async()=>{const db=await open_();const k=await all(db);return k.find(x=>x.endsWith('PlayerPrefs'))||k[0]+'/PlayerPrefs'})()")
    def load(s,name,wait=3500):
        js=open(f'/home/claude/rec/saves/{name}.json').read().encode(); k=b'cubycuby.save'
        b=b'UnityPrf\0\0\1\0\0\0\x10\0'+bytes([len(k)])+k+b'\x80'+struct.pack('<i',len(js))+js
        s.p.goto(f'{s.url.rsplit("/",1)[0]}/play.json')
        s.p.evaluate(DB+"(async()=>{const db=await open_();const d=Uint8Array.from(atob('%s'),c=>c.charCodeAt(0));await new Promise(r=>{const t=db.transaction('FILE_DATA','readwrite');t.objectStore('FILE_DATA').put({timestamp:new Date(),mode:33206,contents:d},'%s');t.oncomplete=r});db.close()})()"%(base64.b64encode(b).decode(),s.key))
        s.p.goto(s.url); s.p.wait_for_function('window.__u||window.__err',timeout=240000); s.p.wait_for_timeout(wait); s.freeze(); s.step(3)
        s.p.evaluate("()=>{const d=document.createElement('div');d.id='t';d.style.cssText='position:fixed;width:46px;height:46px;margin:-23px;border-radius:50%;background:rgba(255,255,255,.35);border:3px solid rgba(255,255,255,.9);box-shadow:0 1px 6px rgba(0,0,0,.35);pointer-events:none;opacity:0;box-sizing:border-box';document.body.appendChild(d)}")
        s.pos=(180,360); s.down=False; s.alpha=0; s.show=False
    # ---- grabacion ----
    def rec(s,d): s.dir=d; s.n=0; os.makedirs(d,exist_ok=True)
    def tick(s,n=1):
        for _ in range(n):
            if s.show:
                s.alpha=min(1,s.alpha+.5) if s.down else max(0,s.alpha-.18)
                s.p.evaluate('([x,y,a])=>{const d=document.getElementById("t");d.style.left=x+"px";d.style.top=y+"px";d.style.opacity=a}',[s.pos[0],s.pos[1],s.alpha])
            s.step(1)
            if s.dir: s.shot(f'{s.dir}/{s.n:05d}.jpg',90); s.n+=1
    def press(s,x,y): s.pos=(x,y); s.p.mouse.move(x,y); s.p.mouse.down(); s.down=True
    def up(s): s.p.mouse.up(); s.down=False
    def tap(s,x,y,after=0): s.press(x,y); s.tick(3); s.up(); s.tick(after)
    def hold(s,x,y,frames): s.press(x,y); s.tick(frames); s.up()
    def drag(s,x0,y0,x1,y1,frames,wait=8):
        s.press(x0,y0); s.tick(wait)
        for i in range(1,frames+1):
            k=i/frames; k=k*k*(3-2*k); s.pos=(x0+(x1-x0)*k,y0+(y1-y0)*k); s.p.mouse.move(*s.pos); s.tick()
        s.up()
DB='''const open_=()=>new Promise(r=>{const q=indexedDB.open('/idbfs');q.onsuccess=()=>r(q.result)});const all=db=>new Promise(r=>{const q=db.transaction('FILE_DATA').objectStore('FILE_DATA').getAllKeys();q.onsuccess=()=>r(q.result)});'''
