# Historia 007b: La lámina de agua sigue la forma

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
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

**GPU de la lámina** (2026-12-29, escena de prueba de 704 × 704 m con 38 zanjas de 680 m y 484 teselas, cerca del tope de 512; RTX 4070 Laptop, sin vsync, mediana con la lámina menos sin ella; `gpu-crudo.txt`):

| Vista | Sin campo | Todas secas, antes | Todas secas, ahora | Mitad con agua, ahora |
|---|---|---|---|---|
| Todo el mapa | 0,03 ms | 0,21 ms | 0,24 ms | 0,21 ms |
| 150 m | 0,02 ms | 0,13 ms | 0,16 ms | 0,17 ms |
| Cerca | 0,02 ms | 0,14 ms | 0,16 ms | 0,15 ms |

La búsqueda de los vértices secos cuesta como mucho 0,2 ms, con un tope de 1,2 ms para refresco y lámina (D123), y solo corre junto a las teselas residentes (512 como máximo): no se reduce.

## Decisiones propias
- La lámina calcula su propio nivel con las celdas mojadas y usa los uniformes del campo que le copia `Terrain3DView.ShareDug`. [PREGUNTA: aplicada la recomendada]
- Dentro del borde dibujado la profundidad es la del suelo dibujado; fuera, o con las celdas bajo el fondo (río), la mayor de las dos, con transición de 0,5 m en el borde y 0,25 m en el fondo. Valores técnicos en el sombreador. [PREGUNTA: aplicada la recomendada]

## Pendientes
- Las capturas 11-16 son de una escena de prueba desechable (terreno, lámina y sombreadores del juego, roca y agua puestas a mano), no de una partida.
- Revisión de las capturas por el usuario.
- La zanja seca pegada a agua sin abrir se ha visto en la escena de prueba, junto a otra zanja (captura 14) y a un río; en una partida, no.
- Dos zanjas en roca, a 1,5-6 m y con 2 m de diferencia de nivel: en la esquina del extremo aún puede faltar hasta 3 m² de agua (captura 16). La lámina tiene un vértice cada 4 m y no puede seguir los dos niveles; subir las esquinas al nivel alto lo cierra, pero levanta picos en el agua baja (probado y descartado). Quitarlo exige más vértices junto a las zanjas. Recogido en la fila S8 de `production/epics/suavizado-del-terreno.md`.
- GPU de la lámina en la GPU mínima: sin medir.

## Revisión de código
`godot-shaders-specialist`, solo lectura, sobre `30c960f3c`; arreglos en `fc9fdb329`.
- Serio, agua en zanjas secas junto a otra mojada: arreglado (no se extiende el nivel sobre una celda seca por debajo de él).
- Medio, el alcance de 9 celdas rompía la garantía de `shore_reach_cells`: arreglado (4 celdas, las de la profundidad).
- Medio, línea de color en el borde dibujado y en la boca del río: arreglado (mezcla en lugar de conmutar).
- Menor, `ShareDug` copiaba un valor nulo sin avisar: arreglado (lanza). Se copia una sola vez, válido porque el terreno se construye una vez.
Revisión independiente `previa-r1101-zanjas-en-el-valle.md` (2026-12-29), falta su repaso:
- Medio, en roca el agua no llegaba al borde dibujado: arreglado. En el talud, sin agua en las 4 celdas de alrededor, el píxel toma el nivel de la zanja a su pie, y los vértices cercanos a una tesela buscan agua hasta esa distancia. No se usa el anillo más que proponía la revisión: con 5 m de hondo, el máximo de la herramienta, no llega. Capturas 11 y 12 (antes arriba, después abajo) y 13 (la zanja seca de al lado sigue seca).
Segunda pasada de `godot-shaders-specialist` y hallazgo 5 de la previa (2026-12-29), falta su repaso. Agua que falta o sobra por caso, medida en la imagen desde arriba, en `superficie-de-agua-antes-y-despues.txt`:
- Medio, una zanja seca a 1-1,5 m de una llena se pintaba con su agua: arreglado. La búsqueda al pie no sale de la zanja en la que entra. Cortar el bucle no bastaba: el talud seco también tomaba el agua de las celdas de la otra, así que ahora manda la zanja al pie. De 15-45 m² de más por caso a menos de 1 m² (16 casos, 2 y 5 m de hondo, 4 ángulos). Captura 14.
- Medio, lecturas de los vértices secos: medido arriba, no pesa.
- Menor, con dos aguas a distinta altura una esquina tomaba la de la otra: la esquina toma la de la zanja a su pie y, si no la hay, la más alta de las más cercanas. En 6 casos, de 44 a 6,5 m² de hueco; el resto, en «Pendientes». Captura 16.
- Medio (hallazgo 5), talud seco en las esquinas del extremo, en roca honda: diferencias centrales y bajada al borde en dos pasos. De hasta 5,2 m² a 0,02 m² como mucho (24 casos, 3 y 5 m de hondo). Captura 15.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: capturas dadas por buenas sin verlas (los defectos saldran al jugar); decisiones menores sin recopilar
