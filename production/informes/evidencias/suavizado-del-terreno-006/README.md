# Evidencias de suavizado 006: el terreno talla la zanja

Capturas de la escena de prueba `src/Game/Terrain/Trial/DugTrial.tscn` (formas inventadas, sin simulación ni agua), 1600×900, RTX 4070 Laptop, 2026-12-29. **Pendientes de que las revise el usuario.**

Para repetirlas: `<godot> --path src/Game res://Terrain/Trial/DugTrial.tscn --resolution 1600x900 -- --dug-shots=<carpeta> [--dug-low-sun] [--dug-none] [--dug-gaps]`. Repetidas tras los arreglos de la previa r1098.

| Captura | Qué mirar |
|---|---|
| `normal`, `top`, `far` | Zanjas de 2 a 8 m, codo, arco y cruce: bordes rectos, sin escalones; a 600 m siguen continuas |
| `near` | Talud y fondo, muro dentro de la zanja ancha, y un cruce con fondos iguales: entre dos taludes en ángulo agudo queda un resto normal |
| `low` | Zanja mirada casi a ras de suelo |
| `filled` | Tramo rellenado: la zanja se corta con una pared |
| `deep` | Zanja de 7 m, más honda que el margen del campo |
| `plug`, `plug-shallow` | Una sola fila rellena en zanjas de 10 × 7 m y 8 × 3 m: pared entera, sin rayas |
| `bottoms`, `bottoms-reversed` | Cruce con fondos a 1 y 2 m; la honda cavada después y antes (ver «Defectos conocidos») |
| `sol-bajo/` | Las mismas con el sol bajo: sombras de los taludes |

## Defectos conocidos que se ven
- **Cruce con fondos distintos** (`bottoms`, `bottoms-reversed`): la zanja menos honda se cierra junto a la honda, en cualquiera de los dos órdenes. Viene del campo (003): una forma solo vale donde el suelo está justo en su fondo. Se arregla en otra historia, antes de la 007.
- **Esquinas de la zanja de más de 5,7 m** (`deep`) y **bordes del tramo rellenado** (`filled`): algo dentados; el campo se corta de golpe (margen de 6 m, muestra de 0,5 m).
