from ses import *
import sys, shutil
sel=sys.argv[1:]
shutil.rmtree('fr',True) if not sel else None
s=Ses(2); s.show=True
def esc(n,save):
    if sel and n not in sel: return False
    shutil.rmtree('fr/'+n,True); s.dir=None; s.load(save); s.step(14); s.rec('fr/'+n); return True
if esc('01','a0'):
    s.tick(8)
    for x,y in ((122,330),(197,366),(160,292),(232,330),(122,402),(197,292)): s.tap(x,y,9)
    s.tick(6)
if esc('02','a4'):
    s.tick(4)
    for x,y in ((95,262),(190,262),(262,330),(120,340),(205,395),(95,420)): s.tap(x,y,13)
    s.tick(4)
if esc('03','s_circ'):
    s.tick(8); s.tap(60,590,26); s.shot('fr/tienda.jpg')
    s.tap(270,424 if len(sys.argv)<9 else 424,30); s.tap(180,200,26); s.tap(110,330,20); s.tap(220,400,24)
if esc('04','a13'):
    s.tick(4)
    for x,y in ((120,250),(230,300),(120,380),(240,410),(180,330),(90,300)): s.tap(x,y,17)
    s.tick(10)
if esc('05','b_a12'):
    s.tick(6)
    for x,y in ((180,300),(110,380),(250,360),(180,240),(100,300),(250,280)): s.tap(x,y,15)
    s.tick(50)
if esc('06','o8'):
    s.tick(4); s.tap(50,112,26); s.drag(260,360,90,330,30); s.tick(16); s.tap(50,112,20)
def golpea(sitios,veces,espera):
    """Los golpes previos, sin grabar; despues, el que hunde, grabado."""
    s.dir=None; s.show=False
    for x,y in sitios:
        for _ in range(veces): s.press(x,y); s.step(2); s.up(); s.step(espera)
    s.show=True; s.dir='fr/'+cur; s.alpha=0
cur=''
def esc2(n,save):
    global cur; cur=n; return esc(n,save)
if esc2('07','o8'):
    p=[(130,250),(250,300),(180,400)]; golpea(p,3,20); s.tick(4)
    for q in p: s.tap(*q,20)
    s.tick(8)
if esc2('08','m11'):
    s.dir=None; s.drag(180,300,120,430,16); s.step(20); p=[(120,250),(250,320),(130,420)]; golpea(p,4,26); s.tick(4)
    for q in p: s.tap(*q,22)
    s.tick(8)
if esc2('09','b_z11'):
    s.tick(4); s.hold(190,300,330); s.tick(120)
if esc2('10','v11'):
    s.dir=None; s.drag(300,280,130,330,16); s.step(24); p=[(120,240),(250,290),(120,360)]; golpea(p,6,28); s.tick(4)
    for q in p: s.tap(*q,24)
    s.tick(8); s.tap(50,112,24); s.drag(290,380,70,320,44); s.tick(34)
for d in sorted(os.listdir('fr')): 
    if os.path.isdir('fr/'+d): print(d,len(os.listdir('fr/'+d)))
