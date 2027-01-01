# Terreno con y sin proyectar sombra (017a) — 2026-12-29

Izquierda **CON sombra** (hoy), derecha **SIN sombra** (`cast_shadows` de Terrain3D apagado). Misma cámara, partida de desarrollo en pausa, render a 1920 × 1080 (cada panel, a la mitad). Entre dos capturas iguales cambia el 0 % de los píxeles.

**La luz del juego es fija** (sol a 29°). El amanecer y el atardecer son míos: moví el sol a 5° (al este o al oeste) solo durante la captura. **Las sombras del juego llegan a 100 m** (valor por defecto de Godot; nadie lo cambia). El relieve va de 0,9 a 53,1 m.

## Cifras
Porcentaje de píxeles que cambian en más de 8 niveles de 255 (entre paréntesis, en más de 2).

| Imagen (`sombra-….png`) | Cambia | Qué se pierde |
|---|---|---|
| `amanecer-1-30m` (borde norte) | 19,4 % (28,3) | La sombra de la loma sobre el llano de al lado |
| `amanecer-2-80m` (borde norte) | 20,0 % (24,6) | Lo mismo |
| `interior-amanecer-1-80m` | 20,4 % (23,5) | Lo mismo, lejos del borde |
| `interior-amanecer-2-rasante-60m` | 3,2 % (3,7) | La franja de sombra al pie de la loma |
| `atardecer-1-30m` (borde norte) | 0,02 % (0,03) | Nada apreciable |
| `atardecer-2-80m` (borde norte) | 0,9 % (1,9) | Casi nada |
| `interior-atardecer-1-80m` | 0,02 % (0,5) | Nada apreciable |
| `interior-atardecer-2-rasante-60m` | 0,05 % (0,2) | Nada apreciable |
| `amanecer-3-300m`, `atardecer-3-300m` | 0 % | Nada: quedan fuera de los 100 m |
| `valle-entero-2000m` | 0 % | Nada |
| `luz-del-juego-80m` (la misma ladera, sol a 29°) | 0 % | Nada: ninguna ladera tapa un sol tan alto |
| `zanja-luz-del-juego` | 0,56 % (0,61) | Un poco de sombra dentro de la zanja, junto al cruce |
| `zanja-amanecer` | 5,1 % (5,2) | La zanja deja de darse sombra: una pared que debería estar oscura se ilumina |
| `amanecer-4-300m-hipotesis` | 24,3 % (25,8) | **No es el juego:** con sombras hasta 1500 m |
| `atardecer-4-300m-hipotesis` | 13,0 % (13,8) | **No es el juego:** con sombras hasta 1500 m |

## Lectura
- **Hoy** se pierde poco: con el sol del juego, nada en las laderas y menos del 1 % junto a una zanja.
- **Cuando el sol se mueva** (épica `luz-y-entorno`): se pierde la sombra de las lomas sobre el suelo al amanecer y al atardecer. Es un oscurecimiento suave (como mucho unos 27 niveles de 255), que ya hoy solo se vería cerca de la cámara (se desvanece en línea recta donde acaban los 100 m). Las laderas siguen más oscuras o claras según su orientación, porque eso no depende de la proyección.
- **Zanjas y acequias:** pierden su sombra propia, sobre todo con el sol bajo.
- **Lejos:** hoy no hay diferencia. La habría si la épica de luz amplía el alcance de las sombras.

## Límites
- Las laderas se eligieron buscando en una rejilla de 4 m dónde tapa más el terreno un sol a 5° al este y al oeste; no se probaron sol al norte o al sur ni otras semillas. El atardecer sale casi sin diferencia en las cámaras elegidas; no quiere decir que no la haya en ningún sitio.
- No se midió GPU (las cifras de 017a siguen valiendo). Sin revisar por el usuario.
- Script: `capturas-sombra.cs.txt` (nodo temporal cargado con `override.cfg`, ya retirado).
