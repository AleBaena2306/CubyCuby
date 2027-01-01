"""Escribe el Excel de balanceo. Uso: python3 excel.py salida.xlsx [ritmo.json]"""
import sys, json
from openpyxl import Workbook
from openpyxl.formatting.rule import FormulaRule
from openpyxl.styles import Alignment, Font, PatternFill
from openpyxl.utils import get_column_letter as L
from openpyxl.worksheet.datavalidation import DataValidation
from datos import *
F = 'Arial'; INK, PAPER, GREY = '2B2130', 'FFF8E7', '8A8190'
fill = lambda c: PatternFill('solid', fgColor=c)
b = Workbook(); b.remove(b.active)

def hoja(nombre, cols, filas, edita, anchos, fija, formulas={}):
    ws = b.create_sheet(nombre); ws.append(cols)
    for i, f in enumerate(filas, 2):
        ws.append([v.replace('#', str(i)) if isinstance(v, str) and v.startswith('=') else v for v in f])
    for c, t in enumerate(cols, 1):
        h = ws.cell(1, c); h.font = Font(name=F, bold=True, color='FFFFFF'); h.fill = fill('3A2C44'); h.alignment = Alignment(wrap_text=True, vertical='center')
        ws.column_dimensions[L(c)].width = anchos.get(t, 20 if t.startswith('Coste de todos') else 14)
        for r in range(2, ws.max_row + 1):
            x = ws.cell(r, c); x.alignment = Alignment(vertical='top', wrap_text=t in ('Qué hace', 'en', 'es'))
            if t in edita and x.value is not None: x.fill = fill(PAPER); x.font = Font(name=F, color=INK)
            else: x.font = Font(name=F, color=GREY if t in ('Id', 'Fábrica', 'Mínimo', 'Máximo') or str(x.value).startswith('=') else INK)
            if isinstance(x.value, (int, float)) or str(x.value).startswith('='):
                x.number_format = formulas.get(t, '#,##0' if isinstance(x.value, int) or (isinstance(x.value, float) and x.value >= 1000) else '0.####' if isinstance(x.value, float) else '#,##0.##')
    ws.row_dimensions[1].height = 48; ws.freeze_panes = fija
    return ws

ws = b.create_sheet('Publicar')
for c, w in zip('ABC', (30, 18, 90)): ws.column_dimensions[c].width = w
def pon(a, v, **k): ws[a] = v; ws[a].font = Font(name=F, **k)
pon('A1', 'CubyCuby: hoja de balanceo', bold=True, size=16)
pon('A3', 'Versión publicada', bold=True, size=13); pon('B3', 1, bold=True, size=13); ws['B3'].fill = fill(PAPER)
pon('C3', 'En Unity, el juego lee este Excel al pulsar Play. Cuando el juego esté publicado, subirla en 1 enviará los cambios a los jugadores, como en Lacre.')
for i, t in enumerate(['1. Edite solo las celdas de color crema. No cambie la columna «Id» ni los títulos de las columnas.',
  '2. Las columnas en gris son fórmulas o datos fijos: se recalculan solas.',
  '3. Precios y tiempos: pestañas Sellos, Habilidades y Mejoras. Dureza y aire de cada color: pestaña Caras.',
  '4. Guarde el archivo y pulse Play en Unity: los cambios entran solos. Si algo está mal escrito, la consola dice la pestaña, la fila y la columna.',
  '5. La pestaña Ritmo guarda lo que tardó el simulador con las cifras de fábrica. No cambia al editar.']): pon(f'A{5+i}', t)
pon('A11', 'Comprobación', bold=True, size=13)
pon('A12', 'Pulsadores en total'); pon('B12', '=SUM(Tonos!I2:I%d)' % (1 + sum(map(len, ZONAS.values())))); ws['B12'].number_format = '#,##0'
pon('C12', '=IF(B12=1000000,"Correcto: un millón exacto","Revise la pestaña Tonos: debe sumar 1.000.000")')
pon('A13', 'Tonos en total'); pon('B13', '=COUNTA(Tonos!C2:C%d)' % (1 + sum(map(len, ZONAS.values()))))
pon('A14', 'Niveles de mejora en total'); pon('B14', '=SUM(Sellos!G2:G9)+SUM(Habilidades!J2:J9)+SUM(Mejoras!I2:I8)')

aj = hoja('Ajustes', ['Grupo', 'Qué hace', 'Valor', 'Fábrica', 'Mínimo', 'Máximo', 'Id'], [[g, q, v, v, lo, hi, i] for g, i, q, v, lo, hi in AJUSTES], {'Valor'}, {'Grupo': 16, 'Qué hace': 74, 'Id': 32}, 'C2')
aj.conditional_formatting.add(f'C2:C{aj.max_row}', FormulaRule(formula=['$C2<>$D2'], font=Font(bold=True, color='A3262B')))

nt = 1 + sum(map(len, ZONAS.values()))
hoja('Caras', ['Cara', 'Id', 'Color', 'Dureza (golpes con fuerza 1)', 'Aire por pulsador', 'Se abre con esta parte de la anterior', 'Pulsadores', 'Aire que reparte (sin mejoras)'],
     [[es, i, '#' + col, d, a, p, f'=SUMIF(Tonos!$C$2:$C${nt},B#&".*",Tonos!$I$2:$I${nt})', '=G#*E#'] for i, es, en, col, d, a, p in CARAS],
     {'Color', 'Dureza (golpes con fuerza 1)', 'Aire por pulsador', 'Se abre con esta parte de la anterior'}, {'Se abre con esta parte de la anterior': 18}, 'C2', {'Se abre con esta parte de la anterior': '0%'})
ws = b['Caras']
for r, c in enumerate(CARAS, 2): ws.cell(r, 3).fill = fill(c[3])

filas = []
NOM = {'Aire': 'Aire (parte del aire del tono)', 'AirePermanente': 'Más aire para siempre', 'Enfriamiento': 'Menos espera para siempre', 'Fuerza': 'Más fuerza para siempre', 'Sello': 'Sello especial', 'Habilidad': 'Habilidad', 'Final': 'Final del juego'}
for c in CARAS:
    zs = ZONAS[c[0]]
    for i, (x, y, w, h) in enumerate(zs, 1):
        t, v = P[f'{c[0]}.{i:02d}']; filas.append([c[1], i, f'{c[0]}.{i:02d}', '#' + tono(c[3], i - 1, len(zs)), x, y, w, h, '=G#*H#', t, v, NOM[t]])
ws = hoja('Tonos', ['Cara', 'Orden', 'Id', 'Color', 'X', 'Y', 'Ancho', 'Alto', 'Pulsadores', 'Premio', 'Valor del premio', 'Qué es el premio'], filas,
     {'Color', 'X', 'Y', 'Ancho', 'Alto', 'Premio', 'Valor del premio'}, {'Id': 16, 'Qué es el premio': 32, 'X': 8, 'Y': 8, 'Ancho': 9, 'Alto': 9, 'Orden': 8, 'Premio': 17}, 'D2')
for r in range(2, ws.max_row + 1): ws.cell(r, 4).fill = fill(ws.cell(r, 4).value[1:])
v = DataValidation(type='list', formula1='"%s"' % ','.join(NOM)); ws.add_data_validation(v); v.add(f'J2:J{ws.max_row}')

geo = lambda c, k, n: f'=IF({n}#=0,0,IF({k}#=1,{c}#*{n}#,{c}#*({k}#^{n}#-1)/({k}#-1)))'
hoja('Sellos', ['Sello', 'Id', 'Forma', 'Espera (s)', 'Lado inicial', 'Lado por nivel', 'Niveles', 'Precio', 'Coste del primer nivel', 'Encarece por nivel (multiplica)', 'Lado al máximo', 'Coste de todos los niveles'],
     [[es, i, f, cd, l0, dl, n, pr, c1, k, '=E#+F#*G#', geo('I', 'J', 'G')] for i, es, en, f, l0, dl, n, cd, pr, c1, k in SELLOS],
     {'Espera (s)', 'Lado inicial', 'Lado por nivel', 'Niveles', 'Precio', 'Coste del primer nivel', 'Encarece por nivel (multiplica)'}, {'Sello': 18}, 'C2')
hoja('Especiales', ['Sello', 'Id', 'Forma', 'Superficie (respecto al mejor sello)', 'Fuerza (multiplica)', 'Aire (multiplica)', 'Espera (multiplica)', 'Carga de habilidad (multiplica)'],
     [[es, i, f] + r for i, es, en, f, *r in ESPECIALES], {'Superficie (respecto al mejor sello)', 'Fuerza (multiplica)', 'Aire (multiplica)', 'Espera (multiplica)', 'Carga de habilidad (multiplica)'}, {'Sello': 18}, 'C2')
hoja('Habilidades', ['Habilidad', 'Id', 'Qué hace', 'Unidad', 'Activa (1 = sí)', 'Carga (pulsaciones)', 'Potencia inicial', 'Potencia por nivel (multiplica)', 'Se abre al completar el tono', 'Niveles', 'Coste del primer nivel', 'Encarece por nivel (multiplica)', 'Potencia al máximo', 'Coste de todos los niveles'],
     [[es, i, q, u, 1, cg, f0, k, next(t for t, p in P.items() if p == ('Habilidad', i)), n, c1, e, '=G#*H#^J#', geo('K', 'L', 'J')] for i, es, en, q, u, cg, f0, k, n, c1, e in HABILIDADES],
     {'Activa (1 = sí)', 'Carga (pulsaciones)', 'Potencia inicial', 'Potencia por nivel (multiplica)', 'Niveles', 'Coste del primer nivel', 'Encarece por nivel (multiplica)'}, {'Habilidad': 18, 'Qué hace': 50, 'Unidad': 26, 'Se abre al completar el tono': 18}, 'C2')
hoja('Mejoras', ['Mejora', 'Id', 'Qué hace', 'Se abre en', 'Valor inicial', 'Valor por nivel', 'Cómo crece', 'Valor al máximo', 'Niveles', 'Coste del primer nivel', 'Encarece por nivel (multiplica)', 'Coste de todos los niveles'],
     [[es, i, q, ca, v0, dv, m, '=IF(G#="suma",E#+F#*I#,E#*F#^I#)', n, c1, e, geo('J', 'K', 'I')] for i, es, en, q, v0, dv, m, n, c1, e, ca in MEJORAS],
     {'Valor inicial', 'Valor por nivel', 'Niveles', 'Coste del primer nivel', 'Encarece por nivel (multiplica)'}, {'Mejora': 18, 'Qué hace': 62}, 'C2')

tx = [('ui.air', 'Air', 'Aire'), ('ui.left', '{0} left', 'Quedan {0}'), ('ui.stamps', 'Stamps', 'Sellos'), ('ui.powers', 'Powers', 'Habilidades'), ('ui.upgrades', 'Upgrades', 'Mejoras'), ('ui.equip', 'Equip', 'Equipar'), ('ui.equipped', 'Equipped', 'Equipada'), ('ui.shade_done', 'Shade complete!', '¡Tono completado!'), ('ui.face_done', 'Colour complete!', '¡Color completado!'), ('ui.end', 'One million. Not one left.', 'Un millón. No queda ninguno.')]
tx += [('ui.buy', 'Buy', 'Comprar'), ('ui.level', 'Lv {0}/{1}', 'Nv {0}/{1}'), ('ui.max', 'MAX', 'MÁX'), ('ui.new', 'New: {0}', 'Nuevo: {0}'), ('ui.locked', 'Opens at {0} of {1}', 'Se abre al {0} de {1}'), ('ui.locked_power', 'Complete more shades to unlock powers', 'Complete más tonos para abrir habilidades'), ('ui.special', 'Special', 'Especial'), ('ui.normal', 'Best stamp', 'Mejor sello'), ('ui.close', 'Close', 'Cerrar'), ('ui.shade', '{0} · shade {1}/{2}', '{0} · tono {1}/{2}'), ('ui.clean', 'Clean!', '¡Limpio!'), ('ui.full_only', 'Full game', 'Juego completo'),
  ('ui.cube', 'Whole cube', 'Cubo entero'), ('ui.back', 'Go back', 'Volver'), ('ui.next', 'Next shade', 'Siguiente tono'), ('effect.size', 'Size {0}', 'Tamaño {0}'), ('trait.area', '{0}× surface', '{0}× superficie'), ('trait.strength', '{0}× strength', '{0}× fuerza'), ('trait.air', '{0}× air', '{0}× aire'), ('trait.wait', '{0}× wait', '{0}× espera'), ('trait.charge', '{0}× power charge', '{0}× carga de habilidad'),
  ('hint.tap', 'Tap a button to push it in', 'Toque un pulsador para hundirlo'), ('hint.repeat', 'Hold still to keep stamping', 'Mantenga el dedo quieto para repetir'), ('hint.move', 'Hold, then drag to move', 'Mantenga y arrastre para moverse'), ('hint.pinch', 'Pinch out to see the whole cube', 'Pellizque para ver el cubo entero'),
  ('ui.options', 'Options', 'Opciones'), ('ui.language', 'Language', 'Idioma'), ('ui.language_name', 'English', 'Español'), ('ui.sound', 'Sound', 'Sonido'), ('ui.hammer_sound', 'Hammer sound', 'Sonido de martillos'), ('ui.vibration', 'Vibration', 'Vibración'), ('ui.on', 'On', 'Sí'), ('ui.off', 'Off', 'No'),
  ('tour.stamps', 'Push more buttons per press', 'Hunden más en cada toque'), ('tour.powers', 'Big hits that charge as you press', 'Grandes golpes que se cargan al pulsar'), ('tour.upgrades', 'Press faster and earn more air', 'Para pulsar más rápido y ganar más aire'), ('tour.next', 'Tap to continue', 'Toque para seguir'),
  ('tour.first_stamp', 'You can buy your first stamp!', '¡Ya puede comprar su primer sello!'), ('tour.buy_stamp', 'Buy it: push {0} at once', 'Cómprelo y hunda {0} de golpe'), ('tour.stamp_done', '{0} buttons per press!', '¡{0} pulsadores por toque!'),
  ('demo.title', 'Yellow is done!', '¡Amarillo terminado!'), ('demo.text', 'That was 160,000 buttons. 840,000 are waiting in the full game, and your progress comes with you.', 'Han sido 160.000 pulsadores. Quedan 840.000 en el juego completo, y su progreso se conserva.'), ('demo.keep', 'Keep looking around', 'Seguir mirando'),
  ('demo.text_external', 'That was 160,000 buttons. 840,000 more are waiting in the full game.', 'Han sido 160.000 pulsadores. Quedan 840.000 en el juego completo.'),
  ('full.title', 'The full game', 'El juego completo'), ('full.thanks', 'You have the full game!', '¡Tiene el juego completo!'),
  ('full.list_1', '840,000 more buttons in five new colours', '840.000 pulsadores más en cinco colores nuevos'), ('full.list_2', 'Five more powers and four special stamps', 'Cinco habilidades más y cuatro sellos especiales'), ('full.list_3', 'And whatever is hidden inside the cube', 'Y lo que se esconde dentro del cubo'),
  ('full.pay', 'One payment. No ads. You keep your progress.', 'Un solo pago. Sin anuncios. Conserva su progreso.'), ('full.pay_external', 'One payment. No ads.', 'Un solo pago. Sin anuncios.'),
  ('full.buy', 'Unlock the full game', 'Desbloquear el juego'), ('full.buy_price', 'Unlock: {0}', 'Desbloquear: {0}'), ('full.buy_itch', 'Get it on itch.io: {0}', 'Conseguirlo en itch.io: {0}'),
  ('full.soon', 'Coming soon', 'Muy pronto'), ('full.restore', 'Restore purchase', 'Recuperar compra'), ('full.have_key', 'I have a key', 'Tengo una clave'), ('full.see', 'See', 'Ver'), ('full.play', 'Keep playing', 'Seguir jugando'),
  ('pay.paste_key', 'Paste the key from your purchase email', 'Pegue la clave del correo de su compra'), ('pay.key_by_mail', 'Your key will arrive by email. Then press "I have a key".', 'La clave le llegará por correo. Después pulse «Tengo una clave».'),
  ('pay.key_wrong', 'That key is not valid. Check it and try again.', 'Esa clave no es válida. Revísela y vuelva a probar.'), ('pay.key_limit', 'That key is already in use on too many devices.', 'Esa clave ya se usa en demasiados dispositivos.'),
  ('pay.checking', 'One moment...', 'Un momento...'), ('pay.offline', 'The store is not responding. Try again in a while.', 'La tienda no responde. Pruebe dentro de un rato.'),
  ('pay.pending', 'Payment pending. It will unlock once it is approved.', 'Pago pendiente. Se desbloqueará cuando se apruebe.'), ('pay.failed', 'The purchase was not completed. You have not been charged.', 'La compra no se ha completado. No se le ha cobrado.'),
  ('pay.nothing', 'There is no previous purchase on this account.', 'No hay ninguna compra anterior en esta cuenta.'),
  ('gain.air', '+{0} air', '+{0} de aire'), ('gain.airforever', '+{0} air forever', '+{0} de aire para siempre'), ('gain.faster', '-{0} wait forever', '-{0} de espera para siempre'), ('gain.strength', '+{0} strength forever', '+{0} de fuerza para siempre'),
  ('effect.side', 'Size {0} > {1}', 'Tamaño {0} > {1}'), ('effect.value', '{0} > {1}', '{0} > {1}')]
QUE = {'cruz': 'A cross shoots out of the stamp.', 'rayos': 'Lightning hits random buttons in the shade.', 'giro': 'The stamp spins and pushes all it sweeps.', 'domino': 'Neighbouring buttons fall in a chain.', 'pelota': 'A ball bounces around the shade.', 'rodillo': 'A roller crosses the whole shade.', 'fiebre': 'Stamp much faster for a few seconds.', 'lluvia': 'Small copies of your stamp rain down.',
  'copias': 'How many stamps land with each press.', 'fuerza': 'How far each hit pushes a button.', 'enfriamiento': 'Less wait between presses.', 'aire': 'More air from every button.', 'limpio': 'Bonus air when the stamp lands on fresh buttons.', 'reventon': 'Finish less of a shade and the rest pops.', 'martillos': 'Little hammers push buttons on their own.'}
tx += [('about.' + h[0], QUE[h[0]], h[3]) for h in HABILIDADES] + [('about.' + m[0], QUE[m[0]], m[3]) for m in MEJORAS]
tx += [('face.' + c[0], c[2], c[1]) for c in CARAS] + [('stamp.' + s[0], s[2], s[1]) for s in SELLOS + ESPECIALES] + [('power.' + h[0], h[2], h[1]) for h in HABILIDADES] + [('upgrade.' + m[0], m[2], m[1]) for m in MEJORAS]
hoja('Textos', ['Id', 'en', 'es'], [list(t) for t in tx], {'en', 'es'}, {'Id': 26, 'en': 46, 'es': 46}, 'B2')

if len(sys.argv) > 2:
    r = json.load(open(sys.argv[2])); cols = ['Momento'] + r['perfiles']
    ws = hoja('Ritmo', cols, r['filas'], set(), {'Momento': 46}, 'B2')
    n = ws.max_row + 2
    for i, t in enumerate(r['notas']): ws.cell(n + i, 1, t).font = Font(name=F, color=GREY)
b.save(sys.argv[1])
