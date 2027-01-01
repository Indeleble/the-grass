# PROTOTIPO - NO PARA PRODUCCION. Aplica a la copia de terrain_surface.gdshader los cambios de la historia 042.
import re, sys
path = sys.argv[1]
s = open(path, encoding='utf-8').read()
def sub(a, b, n=1):
    global s
    assert s.count(a) >= 1, a
    if n: assert s.count(a) == n, (s.count(a), a)
    s = s.replace(a, b)
sub('#include "res://Terrain/ditch_field.gdshaderinc"', '#define DITCH_MODE 2\n#include "res://Terrain/ditch_field.gdshaderinc"\n\n// Prototype 042: what is a ditch in white and the rest in black, to measure the edge on a capture.\nuniform bool ditch_mask = false;')
sub(' vec4 ditch;\n', ' DitchAt ditch;\n')
sub('Carving carving_at(vec2 world) {\n return Carving(dug_field(world), ditch_field(world));', 'Carving carving_at(vec2 world, float land) {\n return Carving(dug_field(world), ditch_at(world, land));')
sub('ditch_height(carving.ditch)', 'carving.ditch.height', 2)
sub('float bank = ditch_reaches(carving.ditch) ? max(dug_bank_slope, ditch_bank_slope) : dug_bank_slope;', 'float bank = max(dug_bank_slope, carving.ditch.bank);')
sub('is_ditch ? carving.ditch.x : carving.dug.x', 'is_ditch ? carving.ditch.edge : carving.dug.x')
sub('is_ditch ? ditch_toe_m : dug_toe_m', 'is_ditch ? carving.ditch.toe : dug_toe_m')
sub('ditch_advance_max_m(carving.ditch)', 'carving.ditch.advance')
s = s.replace('ditch_reaches(carving.ditch)', 'carving.ditch.near')
for p in ('x', 'z'):
    for sign in '+-':
        t = 'turn.x' if p == 'x' else 'turn.y'
        sub(f'carving_floor(carving_at(world {sign} {p}), land {sign} {t})', f'carving_floor(carving_at(world {sign} {p}, land {sign} {t}), land {sign} {t})')
sub(''' vec4 field = is_ditch ? carving.ditch : carving.dug;
 float bank = is_ditch ? ditch_bank_slope : dug_bank_slope;
 if (''', '''#if DITCH_MODE != 0
 if (is_ditch) {
  return normalize(vec3(-carving.ditch.rise.x, 1.0, -carving.ditch.rise.y));
 }
#endif
 vec4 field = is_ditch ? vec4(0.0, 0.0, carving.ditch.rise) : carving.dug;
 float bank = is_ditch ? carving.ditch.bank : dug_bank_slope;
 if (''')
sub('''  carving = carving_at(at.xz);
  gap = at.y - carving_floor(carving, lid + dot(land_slope, at.xz - start));''', '''  float land = lid + dot(land_slope, at.xz - start);
  carving = carving_at(at.xz, land);
  gap = at.y - carving_floor(carving, land);''')
sub('''   Carving there = carving_at(middle.xz);
   float there_gap = middle.y - carving_floor(there, lid + dot(land_slope, middle.xz - start));''', '''   float land = lid + dot(land_slope, middle.xz - start);
   Carving there = carving_at(middle.xz, land);
   float there_gap = middle.y - carving_floor(there, land);''')
sub('''  gap = at.y - carving_floor(carving_at(at.xz), seen.y + dot(land_slope, at.xz - seen.xz));''', '''  float land = seen.y + dot(land_slope, at.xz - seen.xz);
  gap = at.y - carving_floor(carving_at(at.xz, land), land);''')
sub('carving_at(seen.xz)', 'carving_at(seen.xz, seen.y)')
sub('across_m >= ditch_depth_m()', 'across_m >= carving.ditch.speck')
sub('0.5 - carving.ditch.x / across_m', '0.5 - carving.ditch.edge / across_m')
sub('carving_at(ground_world)', 'carving_at(ground_world, v_vertex.y)')
i = s.rindex('}')
s = s[:i] + ''' if (ditch_mask) {
 ALBEDO = vec3(0.0);
 SPECULAR = 0.0;
 EMISSION = vec3(is_dug && is_ditch ? 1.0 : 0.0);
 }
}
'''
assert 'ditch_field(' not in s and 'ditch_toe_m' not in s and 'ditch_sample_m : dug' in s
open(path, 'w', encoding='utf-8', newline='\n').write(s)
