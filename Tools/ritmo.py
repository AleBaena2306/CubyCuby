"""Pasa el simulador con las cifras del Excel y guarda el resumen para la pestana Ritmo. Uso: python3 ritmo.py hoja.xlsx ritmo.json"""
import sys, json, statistics as st
from sim import *
T = lee(sys.argv[1]); C = {k: v['Cara'] for k, v in T['Caras'].items()}
perf = {'Corriente': dict(vista=4, activo=.8), 'Experto': dict(vista=10, activo=.92), 'Tranquilo': dict(vista=2, activo=.62)}
runs = {n: [Partida(T, semilla=s, **k).juega() for s in (1, 2, 3)] for n, k in perf.items()}
med = lambda f: [f(runs[n]) for n in perf]
m = lambda g: med(lambda ps: round(st.mean(g(p) for p in ps), 1))
def fin(p, c): return next(t for t, k, x in p.log if k == 'cara' and x == c) / 60 if c != 'nucleo' else p.t / 60
def compra(p, s): return next((t for t, k, x in p.log if k == 'sello' and x == s), float('nan')) / 60
def hueco(p): ts = [0] + [c[0] for c in p.compras]; return max(b - a for a, b in zip(ts, ts[1:])) / 60
F = [['Duración total (minutos)'] + m(lambda p: p.t / 60), ['Pulsaciones en toda la partida'] + med(lambda ps: round(st.mean(p.golpes for p in ps))), ['Compras en toda la partida'] + med(lambda ps: round(st.mean(len(p.compras) for p in ps))),
     ['Rato más largo sin poder comprar (minutos)'] + m(hueco), ['Primera compra (segundos)'] + med(lambda ps: round(st.mean(p.compras[0][0] for p in ps)))]
F += [[f'Termina el color {C[c]} (minuto)'] + m(lambda p, c=c: fin(p, c)) for c in C]
F += [[f"Compra el sello {T['Sellos'][s]['Sello']} (minuto)"] + m(lambda p, s=s: compra(p, s)) for s in T['Sellos'] if s != 'dedo']
F += [[f"Duración si usa siempre {T['Habilidades'][h]['Habilidad']} (minutos)", round(st.mean(Partida(T, favorita=h, semilla=s).juega().t for s in (1, 2, 3)) / 60, 1), None, None] for h in T['Habilidades']]
q = [Partida(T, dureza=False, semilla=s).juega() for s in (1, 2, 3)]
F += [['Sin dureza: duración total (minutos)', round(st.mean(p.t for p in q) / 60, 1), None, None], ['Sin dureza: termina el Amarillo (minuto)', round(st.mean(fin(p, 'amarillo') for p in q), 1), None, None]]
json.dump(dict(perfiles=list(perf), filas=F, notas=['Medido con las cifras de fábrica: media de 3 partidas simuladas por columna. No se actualiza al editar la hoja.',
  'Corriente: aprovecha el 80 % del tiempo y elige el mejor de 4 sitios. Experto: 92 % y 10 sitios. Tranquilo: 62 % y 2 sitios.', 'El simulador compra siempre lo más barato y no cuenta animaciones, menús largos ni pausas. Falta medirlo con personas.']), open(sys.argv[2], 'w'), ensure_ascii=False)
for f in F: print(f)
