"""Cifras de fabrica del juego del cubo. Todo lo que hay aqui sale en el Excel."""
import colorsys, random
LADO, NUCLEO = 400, 200

def espiral(n, lado, ini):
    """Rectangulos que crecen en espiral desde un cuadrado ini x ini hasta llenar lado x lado."""
    x0 = y0 = 0; x1 = y1 = ini; out = [(x0, y0, x1, y1)]
    dirs = [i % 4 for i in range(n - 1)]
    nx, ny = sum(d % 2 == 0 for d in dirs), sum(d % 2 == 1 for d in dirs)
    kx = ky = 0
    for d in dirs:
        if d % 2 == 0:
            kx += 1; w = round(ini * (lado / ini) ** (kx / nx)); dlt = w - (x1 - x0)
            if d == 0: out.append((x1, y0, x1 + dlt, y1)); x1 += dlt
            else: out.append((x0 - dlt, y0, x0, y1)); x0 -= dlt
        else:
            ky += 1; h = round(ini * (lado / ini) ** (ky / ny)); dlt = h - (y1 - y0)
            if d == 1: out.append((x0, y1, x1, y1 + dlt)); y1 += dlt
            else: out.append((x0, y0 - dlt, x1, y0)); y0 -= dlt
    return [(a - x0, b - y0, c - a, e - b) for a, b, c, e in out]

def mosaico(n, lado, semilla, crece):
    """Cortes de lado a lado: n rectangulos de tamanos crecientes."""
    r = random.Random(semilla); pesos = [crece ** i for i in range(n)]; out = []
    def corta(p, x, y, w, h):
        if len(p) == 1: out.append((x, y, w, h)); return
        p = p[:]; r.shuffle(p); mejor = min(range(1, len(p)), key=lambda i: abs(sum(p[:i]) / sum(p) - .5) + r.random() * .15)
        a, b = p[:mejor], p[mejor:]; f = sum(a) / sum(p)
        if w >= h: c = max(4, min(w - 4, round(w * f / 2) * 2)); corta(a, x, y, c, h); corta(b, x + c, y, w - c, h)
        else: c = max(4, min(h - 4, round(h * f / 2) * 2)); corta(a, x, y, w, c); corta(b, x, y + c, w, h - c)
    corta(pesos, 0, 0, lado, lado)
    return sorted(out, key=lambda z: z[2] * z[3])

# id, nombre es, en, color base, dureza, aire por pulsador, se abre con % de la anterior
CARAS = [
 ('amarillo', 'Amarillo', 'Yellow', 'FFC629', 1, 1, 0),
 ('naranja', 'Naranja', 'Orange', 'FF7A2F', 4, 4, .6),
 ('rosa', 'Rosa', 'Pink', 'FF4F9A', 13, 16, .6),
 ('morado', 'Morado', 'Purple', '8E5BFF', 38, 64, .6),
 ('azul', 'Azul', 'Blue', '2FA4FF', 110, 256, .6),
 ('verde', 'Verde', 'Green', '35D07F', 310, 1024, .6),
 ('nucleo', 'Núcleo', 'Core', 'FFF6E0', 450, 4096, 1.0),
]
ZONAS = {'amarillo': espiral(16, LADO, 10), 'nucleo': [(0, 0, 100, 100), (100, 0, 100, 100), (100, 100, 100, 100), (0, 100, 100, 100)]}
for i, c in enumerate(['naranja', 'rosa', 'morado', 'azul', 'verde']): ZONAS[c] = mosaico(12, LADO, 11 + i * 7, 1.28)

# Premios por tono: (tipo, valor). Aire = segundos de ingresos... se expresa como multiplo del aire del propio tono.
P = {}
def premios(c, lista):
    for i, p in enumerate(lista, 1): P[f'{c}.{i:02d}'] = p
A = lambda v: ('Aire', v)
premios('amarillo', [A(.5), A(.5), A(.5), ('Habilidad', 'cruz'), A(.5), ('AirePermanente', .1), A(.4), ('Habilidad', 'rayos'), A(.3), ('Sello', 'flotador'), A(.3), ('AirePermanente', .1), ('Habilidad', 'giro'), A(.3), ('Enfriamiento', .03), A(.3)])
premios('naranja', [A(.4), ('AirePermanente', .1), A(.4), ('Habilidad', 'domino'), A(.3), ('Enfriamiento', .03), A(.3), ('Sello', 'hucha'), ('AirePermanente', .15), A(.3), ('Fuerza', .1), A(.3)])
premios('rosa', [A(.4), ('Habilidad', 'pelota'), A(.4), ('AirePermanente', .15), A(.3), ('Fuerza', .1), A(.3), ('Enfriamiento', .03), A(.3), ('Sello', 'muelle'), ('AirePermanente', .15), A(.3)])
premios('morado', [A(.4), ('Habilidad', 'rodillo'), A(.4), ('Fuerza', .1), A(.3), ('AirePermanente', .2), A(.3), ('Enfriamiento', .03), A(.3), ('Sello', 'yunque'), ('Fuerza', .1), A(.3)])
premios('azul', [A(.4), ('Habilidad', 'fiebre'), A(.4), ('Fuerza', .1), A(.3), ('AirePermanente', .2), A(.3), ('Enfriamiento', .03), A(.3), ('Sello', 'corona'), ('Fuerza', .1), A(.3)])
premios('verde', [A(.4), ('Habilidad', 'lluvia'), A(.4), ('Fuerza', .15), A(.3), ('AirePermanente', .2), A(.3), ('Enfriamiento', .03), A(.3), ('Fuerza', .15), A(.3), A(.3)])
premios('nucleo', [A(.3), A(.3), A(.3), ('Final', 1)])

# id, es, en, forma, lado inicial, crece/nivel, niveles, enfriamiento, precio, coste nivel 1, encarece
SELLOS = [
 ('dedo', 'Dedo', 'Finger', 'cuadrado', 1, 0, 0, .45, 0, 0, 1),
 ('cuadrado', 'Cuadrado', 'Square', 'cuadrado', 2, 1, 2, .55, 40, 600, 3),
 ('circulo', 'Círculo', 'Circle', 'circulo', 5, 1, 3, .65, 9000, 9000, 2.2),
 ('rombo', 'Rombo', 'Diamond', 'rombo', 11, 1, 3, .75, 85000, 80000, 1.6),
 ('flor', 'Flor', 'Flower', 'flor', 15, 1, 3, .85, 900000, 600000, 1.6),
 ('corazon', 'Corazón', 'Heart', 'corazon', 17, 1, 4, .95, 6e6, 2.2e6, 1.5),
 ('estrella', 'Estrella', 'Star', 'estrella', 25, 1, 5, 1.05, 3.2e7, 9e6, 1.5),
 ('mano', 'Mano gigante', 'Giant hand', 'mano', 30, 2, 4, 1.2, 1.1e8, 3e7, 1.5),
]
# Especiales: parten de la superficie del mejor sello comprado. id, es, en, forma, superficie x, fuerza x, aire x, enfriamiento x, carga x
ESPECIALES = [
 ('flotador', 'Flotador', 'Pool ring', 'donut', 1.15, 1, 1, 1, 1),
 ('hucha', 'Hucha', 'Piggy bank', 'circulo', .8, 1, 1.7, 1, 1),
 ('muelle', 'Muelle', 'Spring', 'cuadrado', .85, 1, 1, .7, 1),
 ('yunque', 'Yunque', 'Anvil', 'cuadrado', .85, 1.7, 1, 1.15, 1),
 ('corona', 'Corona', 'Crown', 'corona', 1, 1, 1, 1, 2),
]
# id, es, en, que hace es, unidad, activa, carga (pulsaciones), fuerza inicial, multiplica por nivel, niveles, coste 1, encarece
HABILIDADES = [
 ('cruz', 'Cruz', 'Cross', 'Cruz que sale del sello hacia los cuatro lados. El ancho es la mitad del sello.', 'pulsadores de largo por brazo', 5, 2, 1.23, 12, 2000, 3.2),
 ('rayos', 'Rayos', 'Lightning', 'Rayos que hunden pulsadores al azar dentro del tono.', 'rayos', 6, 6, 1.6, 12, 2000, 3.2),
 ('giro', 'Giro 360', 'Spin 360', 'El sello da una vuelta completa y hunde todo lo que barre.', 'radio en sellos', 12, .8, 1.04, 12, 2000, 3.2),
 ('domino', 'Dominó', 'Domino', 'Cae en cadena por los pulsadores vecinos que siguen fuera.', 'pulsadores en cadena', 6, 6, 1.6, 12, 2000, 3.2),
 ('pelota', 'Pelota', 'Bouncy ball', 'Una pelota rebota por la cara y hunde donde bota.', 'botes', 10, 2, 1.09, 12, 2000, 3.2),
 ('rodillo', 'Rodillo', 'Roller', 'Un rodillo cruza el tono de lado a lado.', 'pulsadores de ancho', 14, 1, 1.33, 12, 2000, 3.2),
 ('fiebre', 'Fiebre', 'Fever', 'Durante unos segundos el enfriamiento se divide.', 'segundos', 40, 2, 1.07, 12, 2000, 3.2),
 ('lluvia', 'Lluvia de sellos', 'Stamp rain', 'Caen copias pequeñas del sello en sitios al azar del tono.', 'copias', 12, 2, 1.23, 12, 2000, 3.2),
]
# id, es, en, que hace, unidad, base, por nivel, modo (suma/multiplica), niveles, coste 1, encarece, cara que la abre
MEJORAS = [
 ('copias', 'Sellos a la vez', 'Stamps at once', 'Cuántos sellos caen con cada pulsación (1, 2, 3 y 4).', 1, 1, 'suma', 3, 30, 130, 'amarillo'),
 ('fuerza', 'Fuerza', 'Strength', 'Cuánto se hunde un pulsador con cada golpe.', 1, 1.28, 'multiplica', 20, 120000, 1.9, 'naranja'),
 ('enfriamiento', 'Mano rápida', 'Quick hand', 'Multiplica el tiempo de espera entre pulsaciones.', 1, .97, 'multiplica', 12, 40, 3.6, 'amarillo'),
 ('aire', 'Pulmones', 'Lungs', 'Aumenta el aire que da cada pulsador.', 1, .1, 'suma', 15, 60, 2.9, 'amarillo'),
 ('limpio', 'Golpe limpio', 'Clean hit', 'Aire extra si casi todo el sello cae en pulsadores que siguen fuera.', .5, .15, 'suma', 6, 1500, 7, 'amarillo'),
 ('reventon', 'Reventón', 'Burst', 'Parte del tono que hay que hundir para que el resto salte solo.', .95, -.01, 'suma', 7, 3000, 5, 'amarillo'),
 ('martillos', 'Martillitos', 'Little hammers', 'Golpes automáticos por segundo, en pulsadores al azar.', 0, 1.5, 'suma', 15, 600, 2.6, 'amarillo'),
]
# grupo, id, que hace, valor, min, max
AJUSTES = [
 ('Pulsación', 'Pulsacion.EsperaMinima', 'Segundos mínimos entre pulsaciones, con todas las mejoras', .12, .02, 5),
 ('Pulsación', 'Pulsacion.SeparacionCopias', 'Hueco entre los sellos que caen a la vez, en pulsadores', 0, 0, 20),
 ('Pulsación', 'Pulsacion.GolpeLimpioDesde', 'Golpe limpio: parte del sello que debe caer en pulsadores que siguen fuera', .9, 0, 1),
 ('Pulsación', 'Pulsacion.GolpeLimpioMinimo', 'Golpe limpio: tamaño mínimo del sello, en pulsadores', 4, 1, 1000),
 ('Reventón', 'Reventon.Minimo', 'Límite por debajo del cual el reventón no baja', .85, .1, 1),
 ('Reventón', 'Reventon.Segundos', 'Segundos que dura la ola que hunde lo que falta', .8, 0, 10),
 ('Habilidades', 'Habilidades.FiebreDivide', 'Fiebre: entre cuánto se divide el enfriamiento', 3, 1, 20),
 ('Habilidades', 'Habilidades.PelotaTamano', 'Pelota: diámetro respecto al sello', .8, .1, 5),
 ('Habilidades', 'Habilidades.LluviaTamano', 'Lluvia: tamaño de cada copia respecto al sello', .5, .1, 5),
 ('Habilidades', 'Habilidades.CruzAncho', 'Cruz: ancho de los brazos respecto al sello', .5, .05, 3),
 ('Controles', 'Controles.MantenerSegundos', 'Segundos que hay que mantener el dedo antes de girar o desplazarse; menos que esto cuenta como toque', .2, .05, 1),
 ('Controles', 'Controles.MargenToque', 'Cuánto puede moverse el dedo y seguir siendo un toque (parte del ancho de la pantalla)', .02, 0, .2),
 ('Controles', 'Controles.RepetirDesde', 'Segundos con el dedo quieto para que el sello empiece a repetirse solo', .45, .1, 5),
 ('Controles', 'Controles.GiroPorPantalla', 'Grados que gira el cubo al arrastrar de un lado a otro de la pantalla', 140, 10, 720),
 ('Controles', 'Controles.Inercia', 'Segundos que tarda en pararse el giro o el desplazamiento al soltar', .35, 0, 3),
 ('Controles', 'Controles.PausaRueda', 'Segundos sin mover la rueda para que cuente como un gesto nuevo; hace falta uno nuevo para salir al cubo entero', .35, .05, 3),
 ('Cámara', 'Camara.SellosEnPantalla', 'Cuántos sellos caben a lo ancho de un móvil en vertical con el zoom normal', 8, 2, 50),
 ('Cámara', 'Camara.PulsadoresMinimo', 'Pulsadores a lo ancho de un móvil en vertical al empezar', 14, 4, 100),
 ('Cámara', 'Camara.ZoomAcercar', 'Pellizco o rueda: cuánto se puede acercar respecto al zoom normal', 2, 1, 10),
 ('Cámara', 'Camara.ZoomAlejar', 'Pellizco o rueda: cuánto se puede alejar respecto al zoom normal, como mucho hasta ver la cara entera', 10, 1, 50),
 ('Cámara', 'Camara.SaltoSegundos', 'Segundos que dura el viaje entre la vista cercana y la del cubo entero', .45, 0, 3),
 ('Demo', 'Demo.Colores', 'Cuántos colores se pueden jugar en la demo gratuita', 1, 1, 7),
 ('Partida', 'Partida.AireInicial', 'Aire con el que se empieza', 0, 0, 1e6),
 ('Ayudas', 'Ayudas.Espera', 'Segundos que pasan como mínimo entre una frase de ayuda y la siguiente', 120, 0, 3600),
 ('Ayudas', 'Ayudas.Duracion', 'Segundos que se ve cada frase de ayuda', 3, 0.5, 60),
 ('Martillos', 'Martillos.Alcance', 'Hasta dónde caen los martillos, la pelota y la lluvia alrededor de la última pulsación, en lados del sello (nunca menos de 5 pulsadores)', 3, .5, 50),
 ('Tutorial', 'Tutorial.Oscuridad', 'Cuánto se oscurece lo que no se explica (1 = negro del todo)', .86, 0, 1),
 ('Tutorial', 'Tutorial.Fundido', 'Segundos que tarda el fundido a negro', .35, 0, 3),
]

def tono(hexa, i, n):
    r, g, bl = (int(hexa[k:k + 2], 16) / 255 for k in (0, 2, 4)); h, l, s = colorsys.rgb_to_hls(r, g, bl)
    k = ((i * 5) % n) / max(1, n - 1) if n > 4 else i / (n - 1)          # alterna claros y oscuros para que los vecinos se distingan
    calido = .1 < h < .16                                                  # el amarillo se oscurece hacia el naranja, no hacia el verde oliva
    bajo = l * (.86 if calido else .74); l2 = bajo + k * (min(.86, l * 1.42) - bajo); h2 = (h + ((k - .8) * .05 if calido else (k - .5) * .045)) % 1
    return ''.join(f'{round(v * 255):02X}' for v in colorsys.hls_to_rgb(h2, l2, s))

