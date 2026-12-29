# Evidencias de suavizado 006: el terreno talla la zanja

Capturas de la escena de prueba `src/Game/Terrain/Trial/DugTrial.tscn` (formas inventadas, sin simulación ni agua), 1600×900, RTX 4070 Laptop, 2026-12-29. **Pendientes de que las revise el usuario.**

Para repetirlas: `<godot> --path src/Game res://Terrain/Trial/DugTrial.tscn --resolution 1600x900 -- --dug-shots=<carpeta> [--dug-low-sun] [--dug-none]`.

| Captura | Qué mirar |
|---|---|
| `normal`, `top`, `far` | Zanjas de 2 a 8 m, codo, arco y cruce: bordes rectos, sin escalones; a 600 m siguen continuas |
| `near` | Talud y fondo, muro dentro de la zanja ancha, y el cruce (ver «Defectos conocidos») |
| `low` | Zanja mirada casi a ras de suelo |
| `filled` | Tramo rellenado: la zanja se corta con una pared |
| `deep` | Zanja de 7 m, más honda que el margen del campo |
| `sol-bajo/` | Las mismas con el sol bajo: sombras de los taludes |

## Defectos conocidos que se ven
- **Cruce** (`near`): la zanja que se cavó antes pierde dos cuñas junto al cruce. Viene del campo (003): en las casillas que un encargo posterior vuelve a cavar, la forma anterior deja de valer.
- **Extremo de la zanja de más de 5,7 m** (`deep`) y **pared del tramo rellenado** (`filled`): borde dentado; el campo se corta de golpe (margen de 6 m, muestra de 0,5 m).
