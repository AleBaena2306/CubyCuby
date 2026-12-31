"""Modelos y muestras de estilo en Blender. Uso: python3 arte.py primer|cubo|sellos|exporta|efectos [muestras]"""
import bpy, bmesh, math, sys, random
import numpy as np
from shapely.geometry import Polygon, Point, box, LineString
from shapely.ops import unary_union
from shapely import affinity
from datos import *
from formas import *
import os; AQUI = os.path.dirname(os.path.abspath(__file__)); QUE = sys.argv[1]; MUESTRAS = int(sys.argv[2]) if len(sys.argv) > 2 else 48
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; col = sc.collection
lin = lambda h: tuple((lambda v: v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4)(int(h[k:k + 2], 16) / 255) for k in (0, 2, 4)) + (1,)

def mat(nombre, hexa, rug=.3, arruga=0, escala=1.0, brillo=.35):
    m = bpy.data.materials.new(nombre); m['hex'] = hexa; m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; p = n['Principled BSDF']
    p.inputs['Base Color'].default_value = lin(hexa); p.inputs['Roughness'].default_value = rug; p.inputs['Coat Weight'].default_value = brillo; p.inputs['Coat Roughness'].default_value = .12
    p.inputs['Subsurface Weight'].default_value = .12; p.inputs['Subsurface Radius'].default_value = (.12, .08, .06); p.inputs['Subsurface Scale'].default_value = .3 * escala
    if arruga:                                                 # arrugas suaves de lona hinchada
        t = n.new('ShaderNodeTexNoise'); c = n.new('ShaderNodeTexCoord'); b = n.new('ShaderNodeBump'); t.inputs['Scale'].default_value = 1.6 / escala; t.inputs['Detail'].default_value = 2
        l.new(c.outputs['Object'], t.inputs['Vector']); l.new(t.outputs['Fac'], b.inputs['Height']); b.inputs['Strength'].default_value = arruga; b.inputs['Distance'].default_value = .25 * escala; l.new(b.outputs['Normal'], p.inputs['Normal'])
    return m
def obj(nombre, me, m=None, donde=col):
    o = bpy.data.objects.new(nombre, me); donde.objects.link(o)
    if m: me.materials.append(m)
    return o
def torno(nombre, perfil, seg):
    """Revoluciona un perfil (r, z). El primero o el ultimo con r = 0 cierra la tapa."""
    bm = bmesh.new(); an = []
    for r, z in perfil: an.append([bm.verts.new((0, 0, z))] if r == 0 else [bm.verts.new((r * math.cos(2 * math.pi * i / seg), r * math.sin(2 * math.pi * i / seg), z)) for i in range(seg)])
    for a, b in zip(an, an[1:]):
        for i in range(seg):
            j = (i + 1) % seg; f = [a[i % len(a)], a[j % len(a)], b[j % len(b)], b[i % len(b)]]; f = list(dict.fromkeys(f))
            if len(f) > 2: bm.faces.new(f)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new(nombre); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    return me
arco = lambda cx, cz, r, a0, a1, n: [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cz + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]
def tapa(seg, n):   # el pulsador: cupula gorda de borde blando
    return torno('Pulsador', [(.36, -.1)] + arco(.24, .2, .12, 0, 62, n) + [(.17, .345), (0, .36)], seg)
def aro(seg, n): return torno('Aro', arco(.42, .0, .06, -10, 190, n), seg)

def hinchado(nombre, pol, alto, gordo, res=5):
    """Convierte una silueta en un cuerpo hinchado: curva 2D con bisel redondo."""
    cu = bpy.data.curves.new(nombre, 'CURVE'); cu.dimensions = '2D'; cu.fill_mode = 'BOTH'; dentro = pol.buffer(-gordo, 12)
    for g in getattr(dentro, 'geoms', [dentro]):
        for an in [g.exterior] + list(g.interiors):
            L = an.length; n = max(24, int(L / .035)); s = cu.splines.new('POLY'); s.points.add(n - 1); s.use_cyclic_u = True
            for i in range(n): q = an.interpolate(L * i / n); s.points[i].co = (q.x, q.y, 0, 1)
    cu.extrude = max(0, alto / 2 - gordo); cu.bevel_depth = gordo; cu.bevel_resolution = res
    o = bpy.data.objects.new(nombre, cu); col.objects.link(o); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); me.name = nombre
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.002); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    return me
def abomba(o, pol, vox=.045, sube=.2, it=6):
    m = o.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = vox; m.use_smooth_shade = True
    k = o.modifiers.new('s', 'SMOOTH'); k.factor = .5; k.iterations = max(1, it // 2)
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = me
    for v in me.vertices:
        d = min(1, max(0, pol.boundary.distance(Point(v.co.x, v.co.y))) / .5); v.co.z += (1 if v.co.z > .02 else 0) * sube * math.sqrt(d * (2 - d))
    k = o.modifiers.new('s', 'SMOOTH'); k.factor = .5; k.iterations = it
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = me
    for p in me.polygons: p.use_smooth = True
def sello(nombre, f, hexa, asa='F7F3EA', x=0, y=0, z=0, esc=1.0):
    """Sello = cuerpo hinchado con la silueta + anillo de costura + asa redonda."""
    fino = f in ('estrella', 'mano', 'corona'); p = bpy.data.objects.new(nombre, None); col.objects.link(p); c = contorno(f); m = mat(nombre, hexa, .26, .25)
    fino = f in ('estrella', 'mano', 'corona'); a = obj(nombre + '_cuerpo', hinchado(nombre, c, .62, .11 if fino else .2), m); abomba(a, c, .032 if fino else .045, .16 if fino else .2, 4 if fino else 8); a.location.z = .31; a.parent = p
    cos = obj(nombre + '_costura', hinchado(nombre + '_c', c.buffer(.06 if fino else .035), .07, .034, 3), mat(nombre + 'c', asa, .4)); cos.location.z = .3; cos.parent = p
    y0 = {'corazon': .1, 'mano': -.32, 'corona': -.2}.get(f, 0); r0 = .4 if f == 'donut' else 0
    if f == 'donut':
        for k in (0, 90):
            t = bpy.data.meshes.new('x'); bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=12, radius=.17); bm.to_mesh(t); bm.free()
            for q in t.polygons: q.use_smooth = True
            for s in (-1, 1): o = obj(nombre + '_boya', t, None); o.location = (s * .7 * math.cos(math.radians(k)), s * .7 * math.sin(math.radians(k)), .68); o.parent = p
            t.materials.append(mat('b', asa, .3))
    else:
        h = obj(nombre + '_asa', torno('asa', [(.2, .5), (.15, .62), (.13, .78)] + arco(.0, 1.0, .27, -58, 90, 9)[:-1] + [(0, 1.27)], 24), mat(nombre + 'a', asa, .25)); h.location.y = y0; h.location.z = .16; h.parent = p
    if nombre == 'muelle':
        cu = bpy.data.curves.new('esp', 'CURVE'); cu.dimensions = '3D'; q = cu.splines.new('POLY'); q.points.add(95); cu.bevel_depth = .05; cu.bevel_resolution = 3
        for i in range(96): t = i / 95; q.points[i].co = (.24 * math.cos(t * 8 * math.pi), .24 * math.sin(t * 8 * math.pi), .66 + t * .5, 1)
        e = obj(nombre + '_espiral', cu, mat('esp', '2B3A55', .3)); e.parent = p; h.location.z = .42
    if nombre == 'hucha':
        for dx, dy in ((0, -.55),):
            e = cojin(nombre + '_ranura', -.3, -.06, .3, .06, mat('ran', '6B3A00', .5), .04, .83, .06); e.location.y = dy; e.parent = p
    if nombre == 'yunque':
        t = bpy.data.meshes.new('banda'); bpy.data.meshes.remove(t); h.scale = (1.35, 1.35, .95); h.data.materials[0] = mat('pes', 'C7CEDB', .2)
        for dx in (-.68, .68):
            for dy in (-.68, .68): e = obj(nombre + '_remache', torno('rem', [(.13, 0)] + arco(.0, .0, .13, 10, 90, 4)[:-1] + [(0, .13)], 16), h.data.materials[0]); e.location = (dx, dy, .74); e.parent = p
    p.location = (x, y, z); p.scale = (esc,) * 3; return p
def rejilla(nombre, pts, malla, m, z=0, alt=None):
    me = bpy.data.meshes.new(nombre); me.from_pydata([(x, y, z + (alt(x, y) if alt else 0)) for x, y in pts], [], []); padre = obj(nombre, me); h = obj(nombre + '_i', malla.copy(), None); h.data.materials.clear(); h.data.materials.append(m); h.parent = padre; padre.instance_type = 'VERTS'; padre.show_instancer_for_render = False; return padre
def cojin(nombre, x0, y0, x1, y1, m, r=.3, z=0, alto=1.2, g=.05):
    """Panel hinchado de un tono: caja de canto redondo."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); me = bpy.data.meshes.new(nombre); bm.to_mesh(me); bm.free(); o = obj(nombre, me, m)
    for v in me.vertices: v.co = ((x0 + g if v.co.x < 0 else x1 - g), (y0 + g if v.co.y < 0 else y1 - g), z - (alto if v.co.z < 0 else 0))
    b = o.modifiers.new('b', 'BEVEL'); b.width = r; b.segments = 6
    for p in me.polygons: p.use_smooth = True
    return o
def acolchado(x0, y0, x1, y1, lado, sube):
    """Altura de la lona: cojines cosidos, con valle en cada costura."""
    nx, ny = max(1, round((x1 - x0) / lado)), max(1, round((y1 - y0) / lado))
    cx, cy = [round(x0 + i * (x1 - x0) / nx) for i in range(nx + 1)], [round(y0 + i * (y1 - y0) / ny) for i in range(ny + 1)]   # las costuras caen entre pulsadores
    def h(x, y):
        a = max(i for i in range(nx) if cx[i] <= x + 1e-9); b = max(i for i in range(ny) if cy[i] <= y + 1e-9)
        u = (x - cx[a]) / (cx[a + 1] - cx[a]) * 2 - 1; v = (y - cy[b]) / (cy[b + 1] - cy[b]) * 2 - 1
        return sube * math.sqrt(max(0, (1 - u ** 4) * (1 - v ** 4)))
    return h
def lona(nombre, x0, y0, x1, y1, h, m, paso=5):
    nx, ny = (x1 - x0) * paso, (y1 - y0) * paso; vs = [(x0 + i / paso, y0 + j / paso, h(min(x0 + i / paso, x1 - 1e-6), min(y0 + j / paso, y1 - 1e-6)) if 0 < i < nx and 0 < j < ny else -.1) for i in range(nx + 1) for j in range(ny + 1)]
    fs = [(i * (ny + 1) + j, (i + 1) * (ny + 1) + j, (i + 1) * (ny + 1) + j + 1, i * (ny + 1) + j + 1) for i in range(nx) for j in range(ny)]
    me = bpy.data.meshes.new(nombre); me.from_pydata(vs, [], fs); o = obj(nombre, me, m)
    for p in me.polygons: p.use_smooth = True
    return o
def luces(d, clave=1000, mundo=.55, cielo='CFE9FF'):
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = lin(cielo); w.node_tree.nodes['Background'].inputs[1].default_value = mundo
    for pos, e, s in (((-1.0, -1.1, 1.9), clave, .7), ((1.6, -.5, .9), clave * .28, 1.2), ((.2, 1.5, 1.1), clave * .3, 1.0)):
        L = bpy.data.lights.new('l', 'AREA'); L.energy = e * d * d; L.size = s * d; o = bpy.data.objects.new('l', L); col.objects.link(o); o.location = [v * d for v in pos]; mira(o, (0, 0, 0))
def mira(o, a):
    from mathutils import Vector
    o.rotation_euler = (Vector(a) - o.location).to_track_quat('-Z', 'Y').to_euler()
def camara(pos, a, lente, foco=None, f=4):
    c = bpy.data.cameras.new('c'); c.lens = lente; c.clip_end = 5000; o = bpy.data.objects.new('c', c); col.objects.link(o); o.location = pos; mira(o, a); sc.camera = o
    if foco: c.dof.use_dof = True; c.dof.focus_distance = foco; c.dof.aperture_fstop = f
def render(ruta, w, h):
    sc.render.engine = 'CYCLES'; cy = sc.cycles; cy.samples = MUESTRAS; cy.use_denoising = True; cy.max_bounces = 5; cy.device = 'CPU'; sc.render.resolution_x, sc.render.resolution_y = w, h; sc.render.resolution_percentage = int(sys.argv[3]) if len(sys.argv) > 3 else 100; sc.view_settings.view_transform = 'Standard'; sc.view_settings.look = 'None'
    sc.render.filepath = ruta; bpy.ops.render.render(write_still=True)
osc = lambda h, k: ''.join(f'{max(0, min(255, round(int(h[i:i + 2], 16) * k))):02X}' for i in (0, 2, 4))
def cla(h, k): return ''.join(f'{round(int(h[i:i + 2], 16) + (255 - int(h[i:i + 2], 16)) * k):02X}' for i in (0, 2, 4))
def mascara(f, n):
    p = affinity.scale(contorno(f), n / 2, n / 2, origin=(0, 0)); return [(i, j) for i in range(n) for j in range(n) if p.contains(Point(i + .5 - n / 2, j + .5 - n / 2))]

if QUE == 'primer':          # lo que se ve jugando: vertical, sello corazon sobre tres tonos
    cara = 'rosa'; base = CARAS[2][3]; T = [tono(base, i, 12) for i in range(12)]
    zonas = [((-16, -26, 3, 5), T[2]), ((3, -26, 16, 14), T[5]), ((-16, 5, 3, 30), T[4]), ((3, 14, 16, 30), T[1])]
    dentro = set()
    for f, cx, cy, n in (('corazon', -8, -8, 11), ('corazon', 3, -7, 11), ('corazon', -8, 4, 11), ('estrella', 4, 8, 9)):
        for i, j in mascara(f, n): dentro.add((cx + i, cy + j))
    tp, ar = tapa(28, 5), aro(28, 6)
    for k, ((x0, y0, x1, y1), c) in enumerate(zonas):
        A = acolchado(x0, y0, x1, y1, 9.5, .75); lona(f'panel{k}', x0, y0, x1, y1, A, mat(f'lona{k}', c, .3, .3, 2.5))
        cel = [(x, y) for x in range(x0, x1) for y in range(y0, y1)]; pos = lambda l: [(x + .5, y + .5) for x, y in l]
        rejilla(f'aro{k}', pos(cel), ar, mat(f'ma{k}', osc(c, .86), .35), .0, A)
        rejilla(f'fuera{k}', pos([q for q in cel if q not in dentro]), tp, mat(f'mf{k}', cla(c, .32), .2, brillo=.6), .02, A)
        rejilla(f'dentro{k}', pos([q for q in cel if q in dentro]), tp, mat(f'md{k}', osc(c, .7), .4), -.31, A)
    s = sello('Corazon', 'corazon', 'FFC629', x=-2.4, y=3.2, z=3.2, esc=4.7); s.rotation_euler = (math.radians(4), math.radians(8), math.radians(8))
    luces(26, 13, .75, 'FFFFFF'); camara((0, -21, 31), (0, .6, 0), 50); render(AQUI + '/out/muestra_juego.png', 1080, 1920)

if QUE == 'cubo':            # el cubo entero, con sus 480.000 pulsadores visibles de verdad
    E_ = .01; tp = tapa(8, 1); H = 2.0; r = random.Random(4)
    from mathutils import Matrix, Euler
    caras = [('amarillo', (math.pi / 2, 0, 0), (0, -H, 0)), ('rosa', (math.pi / 2, 0, math.pi / 2), (H, 0, 0)), ('azul', (0, 0, 0), (0, 0, H))]
    for nom, rot, loc in caras:
        c = next(x for x in CARAS if x[0] == nom); zs = ZONAS[nom]; padre = bpy.data.objects.new(nom, None); col.objects.link(padre); padre.rotation_euler = rot; padre.location = loc
        hun = np.zeros((400, 400), bool); f_ = cojin('fondo' + nom, -H, -H, H, H, mat('fondo' + nom, osc(c[3], .72), .6, brillo=0), .01, -.012, .05, 0); f_.parent = padre
        if nom == 'amarillo':
            for x, y, w, h in zs[:13]: hun[x:x + w, y:y + h] = 1
        huellas = {'amarillo': [('circulo', 30, 26)], 'rosa': [('corazon', 44, 13), ('flor', 36, 8)], 'azul': [('estrella', 52, 12)]}[nom]
        for f, n, k in huellas:
            ms = mascara(f, n)
            for _ in range(k):
                a, b_ = r.randrange(0, 400 - n), r.randrange(0, 400 - n)
                for i, j in ms: hun[a + i, b_ + j] = 1
        for k, (x, y, w, h) in enumerate(zs):
            t = tono(c[3], k, len(zs)); g = .022
            o = cojin(f'{nom}{k}', x * E_ - H - 0, y * E_ - H, (x + w) * E_ - H, (y + h) * E_ - H, mat(f'l{nom}{k}', t, .34, .3, .25), .02, 0, .12, .002); o.modifiers['b'].width = min(.012, w * E_ * .2, h * E_ * .2); o.parent = padre
            X, Y = np.meshgrid(np.arange(x, x + w), np.arange(y, y + h), indexing='ij'); S = hun[x:x + w, y:y + h]
            for est, msk, mm, zz in (('f', ~S, mat(f'f{nom}{k}', cla(t, .12), .4, brillo=.15), 0), ('d', S, mat(f'd{nom}{k}', osc(t, .5), .6, brillo=0), -.0033)):
                if not msk.any(): continue
                P_ = [((a + .5) * E_ - H, (b_ + .5) * E_ - H) for a, b_ in zip(X[msk], Y[msk])]; q = rejilla(f'{est}{nom}{k}', P_, tp, mm, zz); q.children[0].scale = (E_ * (1.34 if est == 'd' else 1),) * 2 + (E_,); q.parent = padre
    # tubos hinchados en las aristas y bolas en las esquinas
    R = .2; D = H + .045; tub = mat('tubo', 'EFEBE4', .3, .5, .5); bol = mat('bola', 'FF7A2F', .25, .25, .5)
    def tubo(a, b_):
        from mathutils import Vector
        a, b_ = Vector(a), Vector(b_); L = (b_ - a).length; n = 5; pr = []
        for k in range(n):                            # gajos: el tubo se estrecha en cada costura
            for u in range(9): t = u / 8; pr.append((R * (.9 + .1 * math.sin(math.pi * t) ** .5), (k + t) / n * L))
        o = obj('tubo', torno('tubo', pr, 32), tub); o.location = a; o.rotation_euler = (b_ - a).to_track_quat('Z', 'Y').to_euler()
    for s1 in (-D, D):
        for s2 in (-D, D): tubo((-D, s1, s2), (D, s1, s2)); tubo((s1, -D, s2), (s1, D, s2)); tubo((s1, s2, -D), (s1, s2, D))
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=40, v_segments=24, radius=R * 1.42); me = bpy.data.meshes.new('bola'); bm.to_mesh(me); bm.free(); me.materials.append(bol)
    for p in me.polygons: p.use_smooth = True
    for a in (-D, D):
        for b_ in (-D, D):
            for c_ in (-D, D): o = obj('bola', me); o.location = (a, b_, c_)
    su = bpy.data.meshes.new('suelo'); su.from_pydata([(-60, -60, 0), (60, -60, 0), (60, 60, 0), (-60, 60, 0)], [], [(0, 1, 2, 3)]); o = obj('suelo', su, mat('suelo', 'BFE3FF', .6, brillo=0)); o.location.z = -D - R * 1.42
    luces(6, 11, .8, 'FFFFFF'); L = bpy.data.lights.new('f', 'AREA'); L.energy = 420; L.size = 6; o = bpy.data.objects.new('f', L); col.objects.link(o); o.location = (4, -10, 4); mira(o, (0, 0, 0)); camara((8.2, -11.6, 7.4), (0, 0, -.16), 72); render(AQUI + '/out/muestra_cubo.png', 1400, 1400)

LISTA = [(s[0], s[3], c) for s, c in zip(SELLOS[1:], ['2FA4FF', 'FF7A2F', '35D07F', 'FF4F9A', 'E8384F', 'FFC629', '8E5BFF'])] + [('flotador', 'donut', 'FF6FB1'), ('hucha', 'circulo', 'FFB02E'), ('muelle', 'cuadrado', '35D07F'), ('yunque', 'cuadrado', '55607A'), ('corona', 'corona', 'FFC629')]
if QUE == 'sellos':
    for i, (n, f, c) in enumerate(LISTA):
        o = sello(n, f, c, x=(i % 4 - 1.5) * 2.75, y=(1 - i // 4) * 2.9); o.rotation_euler.z = math.radians(-6)
    su = bpy.data.meshes.new('suelo'); su.from_pydata([(-60, -60, 0), (60, -60, 0), (60, 60, 0), (-60, 60, 0)], [], [(0, 1, 2, 3)]); obj('suelo', su, mat('suelo', 'DCEFFF', .6, brillo=0))
    luces(9, 13, .75, 'FFFFFF'); camara((0, -12, 18), (.05, -.1, .2), 64); render(AQUI + '/out/muestra_sellos.png', 1500, 1200)

tri = lambda o: sum(len(p.vertices) - 2 for p in o.data.polygons)
def une(raiz, tope):
    hs = [h for h in bpy.data.objects if h.parent == raiz]; dg = bpy.context.evaluated_depsgraph_get(); bpy.context.view_layer.update(); L = []
    for h in hs:
        dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(h.evaluated_get(dg)); me.transform(raiz.matrix_world.inverted() @ h.matrix_world); q = bpy.data.objects.new(h.name + '_m', me); col.objects.link(q); L.append(q); n = tri(q); lim = tope if 'cuerpo' in h.name else 320
        if n > lim:
            d = q.modifiers.new('d', 'DECIMATE'); d.ratio = lim / n; me2 = bpy.data.meshes.new_from_object(q.evaluated_get(bpy.context.evaluated_depsgraph_get())); q.modifiers.clear(); q.data = me2
    for h in hs: bpy.data.objects.remove(h)
    bpy.ops.object.select_all(action='DESELECT')
    for q in L: q.select_set(True)
    bpy.context.view_layer.objects.active = L[0]; bpy.ops.object.join(); o = L[0]; nom = raiz.name; bpy.data.objects.remove(raiz); o.name = nom
    for p in o.data.polygons: p.use_smooth = True
    return o

if QUE == 'exporta':         # piezas para Unity: un FBX por pieza y un .blend con todo
    import os; S = AQUI + '/out/CubyCuby_Arte'; os.makedirs(S + '/FBX', exist_ok=True)
    piezas = [obj('Pulsador_cerca', tapa(16, 3), mat('Pulsador', 'FFD75E', .2)), obj('Pulsador_lejos', tapa(8, 1), bpy.data.materials['Pulsador']), obj('Aro_cerca', aro(16, 4), mat('Aro', 'E0A81F', .35)), obj('Aro_lejos', aro(8, 2), bpy.data.materials['Aro'])]
    R = 1; pr = [(0, 0)] + [(R * (.9 + .1 * math.sin(math.pi * u / 8) ** .5), u / 8 * 4) for u in range(9)] + [(0, 4)]
    piezas += [obj('Tubo_tramo', torno('Tubo', pr, 20), mat('Lona_tubo', 'EFEBE4', .3)), obj('Bola_esquina', torno('Bola', [(0, -1.42)] + arco(0, 0, 1.42, -80, 80, 10) + [(0, 1.42)], 24), mat('Lona_bola', 'FF7A2F', .25))]
    for n, f, c in LISTA: piezas.append(une(sello('Sello_' + n, f, c) if n not in ('muelle', 'hucha', 'yunque') else sello(n, f, c), 1400))
    for o in piezas:
        if not o.name.startswith(('Sello_', 'Pul', 'Aro', 'Tubo', 'Bola')): o.name = 'Sello_' + o.name
        for k in o.data.materials: k.name = 'C_' + k['hex']      # el juego lee el color del nombre del material
    try: bpy.ops.preferences.addon_enable(module='io_scene_fbx')
    except Exception as e: print('fbx', e)
    for i, o in enumerate(piezas):
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.export_scene.fbx(filepath=f'{S}/FBX/{o.name}.fbx', use_selection=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, object_types={'MESH'}, mesh_smooth_type='FACE', use_mesh_modifiers=True)
        print('PIEZA', o.name, tri(o), 'triangulos', [round(v, 2) for v in o.dimensions], len(o.data.materials), 'materiales')
    for i, o in enumerate(piezas): o.location = (i % 6 * 3.4, -(i // 6) * 5, 0)
    bpy.ops.wm.save_as_mainfile(filepath=S + '/CubyCuby_piezas.blend', compress=True)

# ---------- Juguetes de las habilidades y de los martillos ----------
# Convenio: la cara del cubo es el plano xy y z sale hacia fuera. La punta o la base que toca la cara esta en el origen.
def junta(nombre, partes):
    p = bpy.data.objects.new(nombre, None); col.objects.link(p)
    for o in partes: o.parent = p
    return une(p, 1400)
def gajos(nombre, perfil, seg, colores, mats):
    """Torno con los gajos de colores alternos."""
    me = torno(nombre, perfil, seg); o = obj(nombre, me)
    for h in colores: me.materials.append(mats[h])
    n = seg // (len(colores) * max(1, seg // (len(colores) * 2)))
    for f in me.polygons:
        a = math.atan2(f.center.y, f.center.x) % (2 * math.pi); f.material_index = int(a / (2 * math.pi) * 8 + 1e-6) % len(colores)
    return o
def bola(nombre, r, pos, m, u=18, v=12):
    t = bpy.data.meshes.new(nombre); bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=u, v_segments=v, radius=r); bm.to_mesh(t); bm.free()
    for q in t.polygons: q.use_smooth = True
    o = obj(nombre, t, m); o.location = pos; return o
def de_pie(o, y=0):
    """Una silueta hecha en xy se pone de pie, mirando a la camara (-y)."""
    o.rotation_euler.x = math.pi / 2; o.location.y = y; return o
def juguetes():
    from mathutils import Euler
    M = lambda h, r=.28: mat('j' + h, h, r); C = {h: M(h) for h in ('E8384F', 'FFC629', '2FA4FF', 'FFFFFF', '35D07F', 'FF4F9A', 'FF7A2F', '2B2D52', 'FFF3C4')}; L = []
    # Martillo de feria: cabeza de fuelle sobre el eje z y mango hacia -y.
    fuelle = [(.36 + .07 * math.sin(math.pi * k / 4.5) ** 2, .34 + .52 * k / 18) for k in range(19)]
    maza = lambda n, z0, z1: obj(n, torno(n, [(0, z0)] + [(.5 - .1 + .1 * math.cos(math.radians(a)), z0 + .1 + .1 * math.sin(math.radians(a))) for a in range(-90, 1, 18)] + [(.5 - .1 + .1 * math.cos(math.radians(a)), z1 - .1 + .1 * math.sin(math.radians(a))) for a in range(0, 91, 18)] + [(0, z1)], 20), C['E8384F'])
    mango = obj('mango', torno('mango', [(0, .3), (.16, .3), (.16, 1.6), (.21, 1.66), (.21, 2.15), (0, 2.15)], 14), C['2FA4FF']); mango.rotation_euler.x = math.pi / 2; mango.location.z = .6
    L.append(junta('Fx_martillo', [maza('cuerpo_m1', 0, .36), obj('cuerpo_fuelle', torno('fuelle', fuelle, 18), C['FFC629']), maza('cuerpo_m2', .84, 1.2), mango, bola('pomo', .29, (0, -2.2, .6), C['FFC629'], 14, 9)]))
    # Rayo: la punta clavada en el pulsador.
    r = Polygon([(0, 0), (.62, 1.3), (.2, 1.3), (.72, 2.7), (-.28, 2.7), (-.62, 1.0), (-.12, 1.0)]).buffer(-.05).buffer(.1, 6)
    L.append(junta('Fx_rayo', [de_pie(obj('cuerpo_r', hinchado('r', r, .42, .14, 4), C['FFC629'])), de_pie(obj('rb', hinchado('rb', r.buffer(.07), .16, .06, 3), C['FFFFFF']))]))
    # Pelota de playa, centrada.
    p = gajos('cuerpo_pel', [(0, -1)] + [(math.cos(math.radians(a)), math.sin(math.radians(a))) for a in range(-78, 79, 12)] + [(0, 1)], 32, ['E8384F', 'FFFFFF', '2FA4FF', 'FFFFFF', 'FFC629', 'FFFFFF', '35D07F', 'FFFFFF'], C); p.rotation_euler = Euler((.5, .35, 0))
    L.append(junta('Fx_pelota', [p]))
    # Rodillo: cilindro tumbado sobre el eje y, de largo 1 y radio 1, centrado.
    c = gajos('cuerpo_rod', [(0, -.5), (.6, -.5), (.9, -.485), (1, -.45), (1, .45), (.9, .485), (.6, .5), (0, .5)], 32, ['FF4F9A', 'FFFFFF'], C); c.rotation_euler.x = math.pi / 2
    L.append(junta('Fx_rodillo', [c]))
    # Ficha de domino de pie; cae hacia +y.
    caja = lambda n, x0, x1, y0, y1, z0, z1, m, g: (lambda o: o)(cubo_blando(n, x0, x1, y0, y1, z0, z1, m, g))
    pun = [(-.24, 1.5), (.24, 1.5), (0, 1.27), (-.24, 1.04), (.24, 1.04), (-.24, .56), (.24, .24)]
    L.append(junta('Fx_domino', [caja('f', -.5, .5, -.17, .17, 0, 1.8, C['FFFFFF'], .1), caja('raya', -.38, .38, -.19, .19, .87, .93, C['FF4F9A'], .02)] + [bola(f'p{i}', .09, (x, y, z), C['2B2D52'], 8, 5) for i, (x, z) in enumerate(pun) for y in (-.16, .16)]))
    # Nube.
    L.append(junta('Fx_nube', [bola(f'n{i}', r_, q, C['FFFFFF']) for i, (r_, q) in enumerate([(.52, (0, 0, .5)), (.4, (-.55, .02, .4)), (.38, (.56, 0, .38)), (.3, (-.95, 0, .3)), (.28, (.95, 0, .28)), (.36, (-.22, .1, .78)), (.32, (.3, .05, .74))])]))
    # Flecha tumbada que apunta a +y.
    f = Polygon([(-.2, -.7), (.2, -.7), (.2, .05), (.55, .05), (0, .75), (-.55, .05), (-.2, .05)]).buffer(-.04).buffer(.1, 6); e = obj('cuerpo_fl', hinchado('fl', f, .5, .17, 4), C['35D07F']); e.location.z = .3; g = obj('fb', hinchado('fb', f.buffer(.07), .16, .06, 3), C['FFFFFF']); g.location.z = .3
    L.append(junta('Fx_flecha', [e, g]))
    # Llama de pie, con el corazon amarillo.
    ll = lambda k: Polygon([(k * x, k * z) for x, z in [(0, 0), (.4, .06), (.66, .36), (.68, .74), (.5, 1.16), (.42, .92), (.3, 1.3), (.04, 1.95), (-.08, 1.5), (-.34, 1.12), (-.42, 1.36), (-.66, .86), (-.68, .4), (-.42, .07)]]).buffer(-.06 * k, 8).buffer(.16 * k, 10).buffer(-.05 * k, 8)
    L.append(junta('Fx_llama', [de_pie(obj('cuerpo_l1', hinchado('l1', ll(1), .5, .19, 4), C['FF7A2F'])), de_pie(obj('cuerpo_l2', hinchado('l2', ll(.58), .3, .13, 4), C['FFC629']), -.2)]))
    return L
def cubo_blando(n, x0, x1, y0, y1, z0, z1, m, g):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); me = bpy.data.meshes.new(n); bm.to_mesh(me); bm.free(); o = obj(n, me, m)
    for v in me.vertices: v.co = (x0 if v.co.x < 0 else x1, y0 if v.co.y < 0 else y1, z0 if v.co.z < 0 else z1)
    b = o.modifiers.new('b', 'BEVEL'); b.width = g; b.segments = 4
    for p in me.polygons: p.use_smooth = True
    return o

if QUE == 'efectos':
    S = AQUI + '/out/CubyCuby_Efectos'; os.makedirs(S + '/FBX', exist_ok=True); piezas = juguetes()
    for o in piezas:
        for k in o.data.materials: k.name = 'C_' + k['hex']
    try: bpy.ops.preferences.addon_enable(module='io_scene_fbx')
    except Exception as e: print('fbx', e)
    import json; mallas = {}
    for o in piezas:
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        bpy.ops.export_scene.fbx(filepath=f'{S}/FBX/{o.name}.fbx', use_selection=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, object_types={'MESH'}, mesh_smooth_type='FACE', use_mesh_modifiers=True)
        me = o.data; me.calc_loop_triangles(); co = [[round(c, 4) for c in v.co] for v in me.vertices]; print('PIEZA', o.name, tri(o), 'triangulos', [round(min(c[k] for c in co), 2) for k in range(3)], [round(max(c[k] for c in co), 2) for k in range(3)], len(me.materials), 'materiales')
        mallas[o.name] = dict(v=co, n=[[round(c, 3) for c in v.normal] for v in me.vertices], m=[k['hex'] for k in me.materials], t=[[t.material_index] + list(t.vertices) for t in me.loop_triangles])
    json.dump(mallas, open(S + '/mallas.json', 'w'))
    for i, o in enumerate(piezas): o.location = ((i % 4 - 1.5) * 3.1, (1 - i // 4) * 3.6 - 1.2, 1 if o.name in ('Fx_pelota', 'Fx_rodillo') else 0)
    bpy.ops.wm.save_as_mainfile(filepath=S + '/CubyCuby_efectos.blend', compress=True)
    su = bpy.data.meshes.new('suelo'); su.from_pydata([(-60, -60, 0), (60, -60, 0), (60, 60, 0), (-60, 60, 0)], [], [(0, 1, 2, 3)]); obj('suelo', su, mat('suelo', 'DCEFFF', .6, brillo=0))
    luces(9, 13, .75, 'FFFFFF'); camara((0, -14, 13), (0, .1, .6), 56); render(S + '/muestra.png', 1500, 1000)
