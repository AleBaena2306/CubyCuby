"""Convierte el Excel en el archivo que lee el juego. Es lo mismo que hace el menu CUBYCUBY > Balanceo > Cargar el Excel.
Uso: python3 Tools/balance.py "Balanceo/CubyCuby balanceo.xlsx" Assets/CubyCuby/Resources/Balance/balance.txt"""
import sys
from openpyxl import load_workbook
wb = load_workbook(sys.argv[1], data_only=True); out = [f"CUBYCUBY-BALANCE {int(wb['Publicar']['B3'].value)}"]
for ws in wb:
    cab = [c.value for c in ws[1]]
    if ws.title in ('Publicar', 'Ritmo') or 'Id' not in cab: continue
    k = cab.index('Id')
    for r in ws.iter_rows(min_row=2, values_only=True):
        if r[k] is None: continue
        for c, v in zip(cab, r):
            if c and c != 'Id' and v is not None: out.append(f'{ws.title}|{r[k]}|{c}\t{v}')
open(sys.argv[2], 'w', encoding='utf-8', newline='\n').write('\n'.join(out) + '\n'); print(len(out) - 1, 'valores')
