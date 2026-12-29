# Historia 007b: La lámina de agua sigue la forma

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Implementada
> **Rama**: `sesion/r1101-zanjas-en-el-valle` · **Última actualización**: 2026-12-29
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: M
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado; nota del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 7.

Segunda mitad de la 007, partida al pasar de 6 archivos.

## Criterios de aceptación
- [x] La lámina de agua se recorta contra la forma dibujada: el agua no sale por fuera ni deja huecos en el borde. Captura 08; 10 es la comparación sin el recorte (zigzag).
- [x] Sin zanjas con forma, el agua se dibuja como hoy: la rama nueva solo corre donde llega el campo (`dug_reaches`); el río de las capturas 08-10 no cambia.
- [ ] Capturas revisadas por el usuario.

## Archivos (6)
`dug_field.gdshaderinc` (nuevo) y `terrain_surface.gdshader` (refactor: el campo pasa a un fichero común), `water_surface.gdshader`, `WaterSurfaceView`, `Terrain3DView`, `ValleyView`.

## Dependencias
007.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.

## Evidencias
Sombreador y presentación pura: se verifica con captura (`production/informes/evidencias/suavizado-del-terreno-007/`).

**Verde final** (2026-12-29): la misma tanda que la 007: build sin warnings, format limpio y pruebas rápidas en verde; el juego arranca y los sombreadores compilan (capturas 08-10).

## Decisiones propias
- La lámina calcula su propio nivel con las celdas mojadas y usa los uniformes del campo que le copia `Terrain3DView.ShareDug`. [PREGUNTA: aplicada la recomendada]
- Dentro del borde dibujado la profundidad es la del suelo dibujado; fuera, o con las celdas bajo el fondo (río), la mayor de las dos, con transición de 0,5 m en el borde y 0,25 m en el fondo. Valores técnicos en el sombreador. [PREGUNTA: aplicada la recomendada]

## Pendientes
- Las capturas 11-13 son de una escena de prueba desechable (terreno, lámina y sombreadores del juego, roca y agua puestas a mano), no de una partida.
- Revisión de las capturas por el usuario.
- La zanja seca pegada a agua sin abrir no se ha visto en el juego: el arreglo está solo revisado por lectura.
- La GPU de la lámina no se ha medido aparte; la medida de la 007 con agua (≤ 1,74 ms la escena entera) es anterior a los arreglos, que cambian las lecturas: 5 por píxel junto a una zanja, y más en el talud sin agua alrededor y en los vértices secos cercanos a una tesela.

## Revisión de código
`godot-shaders-specialist`, solo lectura, sobre `30c960f3c`; arreglos en `fc9fdb329`.
- Serio, agua en zanjas secas junto a otra mojada: arreglado (no se extiende el nivel sobre una celda seca por debajo de él).
- Medio, el alcance de 9 celdas rompía la garantía de `shore_reach_cells`: arreglado (4 celdas, las de la profundidad).
- Medio, línea de color en el borde dibujado y en la boca del río: arreglado (mezcla en lugar de conmutar).
- Menor, `ShareDug` copiaba un valor nulo sin avisar: arreglado (lanza). Se copia una sola vez, válido porque el terreno se construye una vez.
Revisión independiente `previa-r1101-zanjas-en-el-valle.md` (2026-12-29), falta su repaso:
- Medio, en roca el agua no llegaba al borde dibujado: arreglado. En el talud, sin agua en las 4 celdas de alrededor, el píxel toma el nivel de la zanja a su pie, y los vértices cercanos a una tesela buscan agua hasta esa distancia. No se usa el anillo más que proponía la revisión: con 5 m de hondo, el máximo de la herramienta, no llega. Capturas 11 y 12 (antes arriba, después abajo) y 13 (la zanja seca de al lado sigue seca).
