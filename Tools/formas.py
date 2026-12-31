"""Siluetas de los sellos: la misma forma sirve para el modelo de Blender, el simulador y el juego."""
import math
import numpy as np
from shapely import affinity, contains_xy
from shapely.geometry import Polygon, Point, box, LineString
from shapely.ops import unary_union
def suave(p, r): return p.buffer(r, 12).buffer(-2 * r, 12).buffer(r, 12)
def contorno(f):
    """Siluetas de los sellos, en un cuadrado de lado 2."""
    if f == 'cuadrado': return box(-.72, -.72, .72, .72).buffer(.26, 12)
    if f == 'circulo': return Point(0, 0).buffer(1, 32)
    if f == 'donut': return Point(0, 0).buffer(1, 32).difference(Point(0, 0).buffer(.4, 24))
    if f == 'rombo': return Polygon([(0, .82), (.82, 0), (0, -.82), (-.82, 0)]).buffer(.16, 12)
    if f == 'flor': return suave(unary_union([Point(.58 * math.cos(math.radians(90 + 72 * i)), .58 * math.sin(math.radians(90 + 72 * i))).buffer(.4, 20) for i in range(5)] + [Point(0, 0).buffer(.5)]), .04)
    if f == 'corazon':
        t = np.linspace(0, 2 * math.pi, 90, endpoint=False); return suave(Polygon(np.c_[16 * np.sin(t) ** 3 / 17, (13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t) + 2.5) / 16]), .15)
    if f == 'estrella': return suave(Polygon([((1 if i % 2 == 0 else .52) * math.cos(math.radians(90 + 36 * i)), (1 if i % 2 == 0 else .52) * math.sin(math.radians(90 + 36 * i))) for i in range(10)]), .19)
    if f == 'mano':
        d = lambda x0, y0, x1, y1, r: LineString([(x0, y0), (x1, y1)]).buffer(r, 14)
        return suave(unary_union([box(-.48, -.72, .5, .1).buffer(.14), d(-.46, 0, -.58, .58, .15), d(-.14, 0, -.17, .82, .155), d(.18, 0, .22, .8, .155), d(.48, 0, .6, .55, .145), d(.4, -.45, .86, -.05, .155)]), .045)
    if f == 'corona': return suave(Polygon([(-.8, -.6), (.8, -.6), (.95, .62), (.42, .02), (0, .85), (-.42, .02), (-.95, .62)]), .16)

FORMAS = ['cuadrado', 'circulo', 'rombo', 'flor', 'corazon', 'estrella', 'mano', 'donut', 'corona']
_c = {}
def mascara_np(f, n):
    """Pulsadores que cubre la silueta con n de lado. Fila 0 = abajo."""
    n = max(1, int(round(n)))
    if (f, n) not in _c:
        if n <= 2: _c[f, n] = np.ones((n, n), bool)
        else:
            p = affinity.scale(contorno(f), n / 2, n / 2, origin=(0, 0)); c = np.arange(n) + .5 - n / 2; X, Y = np.meshgrid(c, c); _c[f, n] = contains_xy(p, X, Y)
    return _c[f, n]
def exporta(ruta):
    """formas.txt: nombre<TAB>x,y x,y ...<TAB>agujero..."""
    with open(ruta, 'w') as s:
        for f in FORMAS:
            p = contorno(f).simplify(.004); s.write('\t'.join([f] + [' '.join(f'{x:.4f},{y:.4f}' for x, y in list(a.coords)[:-1]) for a in [p.exterior] + list(p.interiors)]) + '\n')
