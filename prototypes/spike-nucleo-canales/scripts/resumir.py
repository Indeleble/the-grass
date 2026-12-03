# SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7c, resumen de resultados/ (tabla compacta por caso) / Fecha: 2026-12-03
import re, sys
for line in open(sys.argv[1], encoding='utf-8'):
    if not line.startswith('LIBRE ') or ': ' not in line or line.startswith('LIBRE rectas:') or line.startswith('LIBRE arcos:'):
        continue
    name, rest = line[6:].split(': ', 1)
    verdict = rest.split(' |')[0]
    g = lambda pat: (re.search(pat, rest) or [None, '?'])[1]
    last = rest.split(' | ')[3] if len(rest.split(' | ')) > 3 else ''
    err = re.search(r'err=([^ ]*)', last); dt = re.search(r'dt50=([^ ]*)', last); t50 = re.search(r't50=([^ ]*)', last)
    print(f"{name:34s} {verdict:16s} err225={err[1] if err else '?':6s} t50={t50[1] if t50 else '?':5s} dt={dt[1] if dt else '?':5s} "
          f"st={g(r'stored=[^(]*[(]([^)]*)[)]'):7s} field={g(r'field=([^ ]*) m3'):6s} C={g(r'courant_regime ch=([^ ]*)')} "
          f"sub={g(r'substeps=([0-9]*)'):6s} sumok={g(r'sum_ok=([A-Za-z]*)'):5s} Lmin={g(r'Lmin_mm=([0-9]*)'):5s} Lmax={g(r'Lmax_mm=([0-9]*)'):5s} "
          f"short={g(r'EM_faces_below_1414=([0-9]*)'):3s} rep={g(r'repeated_cell=([A-Za-z]*)')}/{g(r'repeated_face=([A-Za-z]*)')}")
