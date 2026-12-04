# SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7f, K10 (regresión): la misma tanda sin remedio y con la combinación / Fecha: 2026-12-04
# python -I comparar.py <resultados/2026-12-04-cpu-t4-...txt>
# Splits the file into runs ("# canales <cmd> ... rem=[...]"), pairs each run without remedy with the same command with the remedy,
# matches lines by their key (text before ':') and prints: status changes (PASS / FAIL[...]), and the largest relative change of
# every "steady=", "stored", "Q", "t50" number; Courant maxima side by side.
import re
import sys

runs = []
for block in open(sys.argv[1], encoding="utf-8").read().split("# canales ")[1:]:
    head, *lines = block.splitlines()
    runs.append((head.split()[0], re.search(r"rem=\[([^\]]*)\]", head).group(1), lines))
base = [r for r in runs if "theta=1 " in r[1] and "pa=1 " in r[1]]
other = [r for r in runs if r not in base]
num = re.compile(r"(steady|stored_m3|stored|Q_control|peak_Q_m3s|t50_min|courant_max ch|surf|ch|slot)=([-\d.]+)")
for (cmd, _, l0), (cmd1, rem, l1) in zip(base, other):
    assert cmd == cmd1
    k0 = {l.split(":")[0]: l for l in l0 if ":" in l}
    worst = {}; changes = []; courant = []
    for l in l1:
        if ":" not in l: continue
        key = l.split(":")[0]
        if key not in k0: continue
        a = k0[key]
        sa = re.search(r"(PASS|FAIL\[[^\]]*\])", a); sb = re.search(r"(PASS|FAIL\[[^\]]*\])", l)
        if sa and sb and sa.group(1) != sb.group(1): changes.append(f"{key}: {sa.group(1)} -> {sb.group(1)}")
        for (n, va), (_, vb) in zip(num.findall(a), num.findall(l)):
            va, vb = float(va), float(vb)
            if n in ("ch", "surf", "slot", "courant_max ch"): continue
            rel = abs(vb - va) / abs(va) if abs(va) > 1e-3 else 0.0
            if rel > worst.get(n, (-1.0, ""))[0]: worst[n] = (rel, key)
        ca = re.search(r"after_2R ch=([\d.]+) surf=([\d.]+)", a); cb = re.search(r"after_2R ch=([\d.]+) surf=([\d.]+)", l)
        if ca and cb and (float(cb.group(1)) > 1 or float(cb.group(2)) > 1 or float(ca.group(1)) > 1 or float(ca.group(2)) > 1):
            courant.append(f"{key}: ch {ca.group(1)}->{cb.group(1)} surf {ca.group(2)}->{cb.group(2)}")
    print(f"== {cmd} rem=[{rem}] lines={len(l1)}")
    for n, (v, key) in worst.items(): print(f"  max rel change {n}: {v * 100:.1f}% ({key})")
    for c in changes: print("  status " + c)
    for c in courant[:40]: print("  courant>1 " + c)
