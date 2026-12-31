"""Simulador: juega la partida entera sobre el millon de pulsadores leyendo las cifras del Excel."""
import sys, math, random
import numpy as np
from openpyxl import load_workbook
from collections import deque
from formas import mascara_np

def lee(path):
    wb = load_workbook(path); T = {}
    for n in ('Ajustes', 'Caras', 'Tonos', 'Sellos', 'Especiales', 'Habilidades', 'Mejoras'):
        ws = wb[n]; cab = [c.value for c in ws[1]]; k = cab.index('Id')
        T[n] = {r[k]: dict(zip(cab, r)) for r in ws.iter_rows(min_row=2, values_only=True) if r[k]}
    return T

def forma(f, s): return mascara_np(f, s)

class Partida:
    def __init__(s, T, vista=4, activo=.8, favorita=None, semilla=1, dureza=True, especial=True):
        s.T, s.vista, s.activo, s.fav = T, vista, activo, favorita; s.r = np.random.default_rng(semilla)
        s.aj = {k: v['Valor'] for k, v in T['Ajustes'].items()}
        s.caras = list(T['Caras']); s.cara = 0; s.t = 0; s.golpes = 0; s.aire = s.aj['Partida.AireInicial']; s.log = []; s.compras = []
        s.g, s.z = {}, {}
        for c in s.caras:
            zs = [(k, v) for k, v in T['Tonos'].items() if k.startswith(c + '.')]
            n = max(v['X'] + v['Ancho'] for _, v in zs); d = T['Caras'][c]['Dureza (golpes con fuerza 1)'] if dureza else 1
            s.g[c] = np.full((n, n), float(d)); s.z[c] = [dict(k=k, x=v['X'], y=v['Y'], w=v['Ancho'], h=v['Alto'], p=v['Premio'], v=v['Valor del premio'], hecho=False) for k, v in zs]
            assert sum(q['w'] * q['h'] for q in s.z[c]) == n * n
        s.sello = 'dedo'; s.ns = 0; s.lv = {k: 0 for k in T['Mejoras']}; s.lh = {}; s.esp = set(); s.uso_esp = especial
        s.perm = dict(AirePermanente=0, Enfriamiento=1, Fuerza=1); s.carga = 0; s.fiebre = 0; s.auto = 0; s.quedan = 1000000
        s.orden = list(T['Sellos']); s.hab = None
    def m(s, k):
        d = s.T['Mejoras'][k]; n = s.lv[k]
        return d['Valor inicial'] + d['Valor por nivel'] * n if d['Cómo crece'] == 'suma' else d['Valor inicial'] * d['Valor por nivel'] ** n
    def lado(s): d = s.T['Sellos'][s.sello]; return d['Lado inicial'] + d['Lado por nivel'] * s.ns
    def coste(s, d, n): return d['Coste del primer nivel'] * d['Encarece por nivel (multiplica)'] ** n
    # ---- golpes: mascara sobre la cara actual ----
    def aplica(s, G, y, x, m, f, mult):
        n = G.shape[0]; h, w = m.shape; y0, x0 = max(0, y), max(0, x); y1, x1 = min(n, y + h), min(n, x + w)
        if y1 <= y0 or x1 <= x0: return 0
        S = G[y0:y1, x0:x1]; q = m[y0 - y:y1 - y, x0 - x:x1 - x] & (S > 0); v = int(q.sum())
        S[q] -= f; c = int((S[q] <= 0).sum()); s.cobra(c, mult); return v
    def cobra(s, c, mult=1):
        s.quedan -= c; s.aire += c * s.T['Caras'][s.caras[s.cara]]['Aire por pulsador'] * s.m('aire') * (1 + s.perm['AirePermanente']) * mult
    def juega(s, tope=6 * 3600):
        while s.quedan > 0 and s.t < tope:
            c = s.caras[s.cara]; G = s.g[c]; zs = [z for z in s.z[c] if not z['hecho']]
            if not zs:
                s.cara += 1; s.log.append((s.t, 'cara', c)); s.foto = getattr(s,'foto',[]) + [(c, s.sello, s.lado(), round(s.m('fuerza')*s.perm['Fuerza'],1), int(s.m('copias')))]; continue
            z = zs[0]; V = G[z['y']:z['y'] + z['h'], z['x']:z['x'] + z['w']]
            D = s.T['Sellos'][s.sello]; E = dict(l=1, f=1, a=1, e=1, c=1); fm = D['Forma']; L = s.lado()
            F = s.m('fuerza') * s.perm['Fuerza']; copias = int(s.m('copias'))
            if s.uso_esp and s.esp and L >= 4:              # elige el sello especial que mas rinde en esta cara
                d = s.T['Caras'][c]['Dureza (golpes con fuerza 1)']
                def rinde(e):
                    q = s.T['Especiales'].get(e);  fu = F * (q['Fuerza (multiplica)'] if q else 1)
                    return forma(fm, L).sum() * (q['Superficie (respecto al mejor sello)'] if q else 1) / math.ceil(d / fu - 1e-9) / (q['Espera (multiplica)'] if q else 1) * (q['Aire (multiplica)'] if q else 1) ** .35 * (q['Carga de habilidad (multiplica)'] if q else 1) ** .45
                if (s.golpes % 40) == 0 or not hasattr(s, 'eq'): s.eq = max([None] + sorted(s.esp), key=rinde); s.usos = getattr(s,'usos',{}); s.usos.setdefault((c, s.eq), 0); s.usos[(c, s.eq)] += 1
                q = s.T['Especiales'].get(s.eq)
                if q: fm = q['Forma']; E = dict(l=math.sqrt(forma(D['Forma'], s.lado()).sum() * q['Superficie (respecto al mejor sello)'] / forma(q['Forma'], 24).mean()) / s.lado(), f=q['Fuerza (multiplica)'], a=q['Aire (multiplica)'], e=q['Espera (multiplica)'], c=q['Carga de habilidad (multiplica)'])
            L = max(1, round(L * E['l'])); F *= E['f']; M = forma(fm, L); h, w = M.shape
            # colocacion: mira 'vista' sitios y elige el mejor; las copias caen al lado
            idx = np.flatnonzero(V > 0)
            if len(idx) == 0: s.termina(z, V); continue
            hueco = int(s.aj['Pulsacion.SeparacionCopias']); off = [(0, 0), (0, w + hueco), (h + hueco, 0), (h + hueco, w + hueco)][:copias]
            mejor, bx, by = -1, 0, 0; n = G.shape[0]
            for i in s.r.choice(idx, min(s.vista, len(idx))):
                cy, cx = z['y'] + i // z['w'], z['x'] + i % z['w']; y = int(cy - s.r.integers(0, h)); x = int(cx - s.r.integers(0, w)); y = min(max(y, 0), n - h); x = min(max(x, 0), n - w)
                p = int((G[y:y + h, x:x + w][M] > 0).sum())
                if p > mejor: mejor, by, bx = p, y, x
            sy = -1 if by + 2 * h > n else 1; sx = -1 if bx + 2 * w > n else 1
            limpio = 1 + s.m('limpio') if M.sum() >= s.aj['Pulsacion.GolpeLimpioMinimo'] and mejor >= s.aj['Pulsacion.GolpeLimpioDesde'] * M.sum() else 1
            for oy, ox in off: s.aplica(G, by + oy * sy, bx + ox * sx, M, F, E['a'] * limpio)
            s.golpes += 1; espera = D['Espera (s)'] * E['e'] * s.m('enfriamiento') * s.perm['Enfriamiento']
            if s.fiebre > 0: espera /= s.aj['Habilidades.FiebreDivide']
            espera = max(espera, s.aj['Pulsacion.EsperaMinima']); dt = espera / s.activo; s.t += dt; s.fiebre = max(0, s.fiebre - espera)
            if s.hab and s.fiebre <= 0:
                s.carga += E['c']
                if s.carga >= s.T['Habilidades'][s.hab]['Carga (pulsaciones)']: s.carga = 0; s.lanza(G, z, V, by, bx, M, F, L, fm, E['a'])
            s.auto += s.m('martillos') * dt
            if s.auto >= 1:
                k = int(s.auto); s.auto -= k; s.azar(V, k, F)
            hechos = 1 - np.count_nonzero(V > 0) / V.size
            if hechos >= max(s.aj['Reventon.Minimo'], s.m('reventon')) or hechos == 1: s.termina(z, V)
            for o in s.z[c]:
                if o is not z and not o['hecho'] and s.golpes % 10 == 0:
                    W = G[o['y']:o['y'] + o['h'], o['x']:o['x'] + o['w']]
                    if 1 - np.count_nonzero(W > 0) / W.size >= max(s.aj['Reventon.Minimo'], s.m('reventon')): s.termina(o, W)
            s.compra()
        return s
    def azar(s, V, k, F):
        i = np.flatnonzero(V > 0)
        if len(i) == 0: return
        i = s.r.choice(i, min(k, len(i)), replace=False); p = V.ravel()[i] - F; V[np.unravel_index(i, V.shape)] = p; s.cobra(int((p <= 0).sum()))
    def lanza(s, G, z, V, y, x, M, F, L, fm, a):
        d = s.T['Habilidades'][s.hab]; p = d['Potencia inicial'] * d['Potencia por nivel (multiplica)'] ** s.lh[s.hab]; h = s.hab; cy, cx = y + M.shape[0] // 2, x + M.shape[1] // 2
        if h == 'cruz':
            w = max(1, round(L * s.aj['Habilidades.CruzAncho'])); l = int(round(p)) + L // 2
            m = np.zeros((2 * l + 1,) * 2, bool); m[l - w // 2:l - w // 2 + w] = 1; m[:, l - w // 2:l - w // 2 + w] = 1; s.aplica(G, cy - l, cx - l, m, F, a)
        elif h == 'rayos': s.azar(V, int(round(p)), F)
        elif h == 'giro': s.aplica(G, int(cy - p * L), int(cx - p * L), forma('circulo', max(1, 2 * p * L)), F, a)
        elif h == 'domino':
            k = int(round(p)); n = G.shape[0]; q = deque(); vis = set(); i = np.flatnonzero(V > 0)
            if len(i) == 0: return
            yy, xx = z['y'] + i // z['w'], z['x'] + i % z['w']; j = np.argmin((yy - cy) ** 2 + (xx - cx) ** 2); q.append((int(yy[j]), int(xx[j]))); vis.add(q[0]); c = 0; hechos = 0
            while q and hechos < k:
                u, v = q.popleft(); hechos += 1; G[u, v] -= F; c += G[u, v] <= 0
                for a1, b1 in ((u + 1, v), (u - 1, v), (u, v + 1), (u, v - 1)):
                    if 0 <= a1 < n and 0 <= b1 < n and (a1, b1) not in vis and G[a1, b1] > 0: vis.add((a1, b1)); q.append((a1, b1))
            s.cobra(int(c), a)
        elif h in ('pelota', 'lluvia'):
            pel = h == 'pelota'; l = max(1, round(L * s.aj['Habilidades.PelotaTamano' if pel else 'Habilidades.LluviaTamano'])); m = forma('circulo' if pel else fm, l)
            for _ in range(int(round(p))): s.aplica(G, z['y'] + int(s.r.integers(0, max(1, z['h'] - l + 1))), z['x'] + int(s.r.integers(0, max(1, z['w'] - l + 1))), m, F, a)
        elif h == 'rodillo': w = int(round(p)); s.aplica(G, cy - w // 2, z['x'], np.ones((w, z['w']), bool), F, a)
        elif h == 'fiebre': s.fiebre = p
    def termina(s, z, V):
        c = int((V > 0).sum()); V[:] = 0; s.cobra(c); z['hecho'] = True; s.log.append((s.t, 'tono', z['k'])); p, v = z['p'], z['v']
        if p == 'Aire': s.aire += v * V.size * s.T['Caras'][s.caras[s.cara]]['Aire por pulsador'] * s.m('aire') * (1 + s.perm['AirePermanente'])
        elif p == 'AirePermanente': s.perm[p] += v
        elif p == 'Enfriamiento': s.perm[p] *= 1 - v
        elif p == 'Fuerza': s.perm[p] *= 1 + v
        elif p == 'Sello': s.esp.add(v)
        elif p == 'Habilidad':
            s.lh[v] = 0
            if s.hab is None or v == s.fav: s.hab = v
    def compra(s):
        """Compra siempre lo mas barato que le sirve, como haria un jugador corriente."""
        while True:
            o = []; d = s.T['Sellos'][s.sello]; k = s.orden.index(s.sello)
            if s.ns < d['Niveles']: o.append((s.coste(d, s.ns), 'sello+'))
            if k + 1 < len(s.orden): o.append((s.T['Sellos'][s.orden[k + 1]]['Precio'], 'sello'))
            nec = s.T['Caras'][s.caras[min(s.cara + 1, len(s.caras) - 1)]]['Dureza (golpes con fuerza 1)']
            for u, d in s.T['Mejoras'].items():
                if s.lv[u] < d['Niveles'] and not (u == 'fuerza' and s.m('fuerza') * s.perm['Fuerza'] >= nec): o.append((s.coste(d, s.lv[u]), u))
            if s.hab and s.lh[s.hab] < s.T['Habilidades'][s.hab]['Niveles']: o.append((s.coste(s.T['Habilidades'][s.hab], s.lh[s.hab]), 'hab'))
            if not o: return
            c, u = min(o)
            if c > s.aire: return
            s.aire -= c; s.t += 1.5; s.compras.append((s.t, u, c))
            if u == 'sello+': s.ns += 1
            elif u == 'sello': s.sello = s.orden[k + 1]; s.ns = 0; s.log.append((s.t, 'sello', s.sello))
            elif u == 'hab': s.lh[s.hab] += 1
            else: s.lv[u] += 1

def resumen(p):
    f = [t for t, k, _ in p.log if k == 'cara'] ; f = f + [p.t]; dur = [round((b - a) / 60, 1) for a, b in zip([0] + f, f)]
    return f"{p.t/60:6.1f} min  caras {dur}  pulsaciones {p.golpes}  compras {len(p.compras)}  sello {p.sello}+{p.ns} fuerza {p.m('fuerza')*p.perm['Fuerza']:.0f} lv {p.lv} hab {p.hab}:{p.lh.get(p.hab)} aire {p.aire:.2g}"
if __name__ == '__main__':
    T = lee(sys.argv[1])
    p = Partida(T).juega(); print(resumen(p)); print(p.foto); print([(round(a/60,1), c) for a, b, c in p.log if b == 'sello']); print([(round(a), b) for a, b, _ in p.compras[:14]])
