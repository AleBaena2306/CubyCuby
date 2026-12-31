import struct, UnityPy, re
d=open('data.bin','rb').read(); hs=struct.unpack_from('<i',d,16)[0]; p=20; ent=[]
while p<hs: o,s,n=struct.unpack_from('<3i',d,p); p+=12; ent.append((d[p:p+n].decode(),d[o:o+s])); p+=n
print([(n,len(b)) for n,b in ent])
out=[]
for n,b in ent:
    if b[:7]==b'UnityFS':
        env=UnityPy.load(b); k=0
        for o in env.objects:
            if o.type.name=='TextAsset':
                t=o.read()
                if t.m_Name=='balance':
                    a=t.m_Script; t.m_Script=a.replace('Demo.Colores|Valor\t1','Demo.Colores|Valor\t7'); print('cambia',a!=t.m_Script); t.save(); k+=1
        b=env.file.save(packer='none'); print('fs',len(b),k)
    out.append((n,b))
hs=20+sum(12+len(n.encode()) for n,_ in out); o=hs; h=b'UnityWebData1.0\0'+struct.pack('<i',hs); body=b''
for n,b in out: e=n.encode(); h+=struct.pack('<3i',o+len(body),len(b),len(e))+e; body+=b
open('data_full.bin','wb').write(h+body)
