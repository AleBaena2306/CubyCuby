import sys,threading,http.server,functools,os
from playwright.sync_api import sync_playwright
H=type('H',(http.server.SimpleHTTPRequestHandler,),{'log_message':lambda s,*a:None})
s=http.server.ThreadingHTTPServer(('127.0.0.1',0),functools.partial(H,directory='.')); threading.Thread(target=s.serve_forever,daemon=True).start(); port=s.server_address[1]
with sync_playwright() as p:
    b=p.chromium.launch(args=['--use-angle=swiftshader','--enable-webgl','--ignore-gpu-blocklist','--enable-unsafe-swiftshader'])
    for n in sys.argv[1].split(','):
        g=b.new_page(viewport={'width':450,'height':800}); g.on('console',lambda c:print(n,c.text[:300])); g.on('pageerror',lambda e:print('ERR',e)); g.goto(f'http://127.0.0.1:{port}/v.html#{n}'); g.wait_for_function('window.ok',timeout=60000); os.makedirs('f_'+n,exist_ok=True)
        N=g.evaluate('draw(0)')
        for i in range(N): g.evaluate('i=>draw(i)',i); g.screenshot(path=f'f_{n}/{i:03d}.png')
        g.close()
