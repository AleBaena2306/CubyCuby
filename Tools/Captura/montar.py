from PIL import Image, ImageDraw, ImageFont, ImageFilter
import glob, numpy as np
F='/home/claude/cubycuby/Assets/CubyCuby/Resources/Fonts/Fredoka-SemiBold.ttf'
def fr(d,i): return Image.open(f'fr/{d}/{i:05d}.jpg').convert('RGB')
def movil(im,h=790,r=38):
    w=round(h*9/16); im=im.resize((w*2,h*2),Image.LANCZOS); m=Image.new('L',im.size,0); ImageDraw.Draw(m).rounded_rectangle((0,0,w*2-1,h*2-1),r*2,fill=255); return im.resize((w,h),Image.LANCZOS),m.resize((w,h),Image.LANCZOS)
def tres(ims,out):
    c=Image.new('RGB',(1600,900),'#E6DFD3'); W=round(790*9/16); g=(1600-3*W)//4
    for k,im in enumerate(ims):
        p,m=movil(im); x=g+k*(W+g); y=55; s=Image.new('L',c.size,0); s.paste(m,(x,y+14)); s=s.filter(ImageFilter.GaussianBlur(18)).point(lambda v:int(v*.32)); c.paste(Image.new('RGB',c.size,'#3b2f20'),(0,0),s); c.paste(p,(x,y),m)
    c.save(out,quality=88,optimize=True,progressive=True)
O=lambda n:Image.open(n).convert('RGB')
import sys
IDX=dict(a=('02',30),b=('04',30),c=('05',130),d=('07',62),e=('08',10),f=('10',9),g=('01',70),h=('08',70),i=('02',95))
if __name__=='__main__':
    P={k:fr(*v) for k,v in IDX.items()}
    tres([P['g'],P['h'],O('cubo_v11.png')],'shot-1.jpg'); tres([P['a'],P['b'],P['c']],'shot-2.jpg'); tres([P['d'],P['e'],P['f']],'shot-3.jpg'); tres([O('cubo_m11.png'),O('cubo_z11.png'),O('cubo_v11.png')],'shot-4.jpg'); tres([O(f'tienda{i}.png') for i in range(3)],'shot-5.jpg')
    # portada: cubo capturado + nombre del juego con su tipografia
    im=O('cubo_v11.png'); im=im.crop((90,540,1080-90,1500)); c=Image.new('RGB',(1600,1600),im.getpixel((5,5))); k=im.resize((1200,round(im.height*1200/im.width)),Image.LANCZOS); c.paste(k,(210,1600-k.height+40))
    d=ImageDraw.Draw(c); f=ImageFont.truetype(F,318); t='CubyCuby'; col=['#FF7A2F','#FFC629','#35D07F','#2FA4FF','#8E5BFF','#FF4F9A','#FF7A2F','#FFC629']; w=[f.getlength(q) for q in t]; x=(1600-sum(w))/2; y=104; xs=[]
    for q,a in zip(t,w): xs.append(x); x+=a
    for q,x in zip(t,xs): d.text((x,y+16),q,font=f,fill='#2B2D52',stroke_width=26,stroke_fill='#2B2D52')
    for q,x in zip(t,xs): d.text((x,y),q,font=f,fill='#2B2D52',stroke_width=26,stroke_fill='#2B2D52')
    for q,x,a in zip(t,xs,col): d.text((x,y),q,font=f,fill=a,stroke_width=8,stroke_fill='#FFFAF0')
    c.resize((800,800),Image.LANCZOS).save('cover.jpg',quality=90,optimize=True)
