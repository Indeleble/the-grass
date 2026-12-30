# Revisión previa: r1203-lamina (obras 012b, la lámina de la acequia en la GPU)

Sesión r1204-revisar-012b, independiente y de solo lectura, 2026-12-30. Diff `main...sesion/r1203-lamina`, commit `5624b9973`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 3

Serios 0 · medios 0 · menores 3. **El código calcula y pinta bien.** Lo que falta es una cuenta repetida, comentarios que ya no son ciertos y una repetición en los tests.

## Hallazgos

### 1. Menor: la cuenta de `ditched_surface` está escrita dos veces
`src/WaterGpu/water_surface.glsl:54-55` repite `src/WaterGpu/water_step.glsl:203-207`. Si un día cambia una sola, el agua dibujada deja de ser la que calcula el núcleo.

- La ficha lo justifica con un tope de 5 archivos de producción. El de `CLAUDE.md` es 6: con `water_step.glsl` son 6 justos, y la sesión ya lo tiene reclamado.
- **Arreglo:** el del commit `5e5ac9f4a`, que la propia rama deshizo en `63da5fe23`: `ditched_surface` en `water_ditch.glsl`, con `units_per_elevation` y `cell_side_cm` como parámetros, y las dos llamadas de `water_step.glsl` adaptadas. Commit `refactor` aparte.
- **Caso parecido, en el mismo archivo:** `water_step.glsl:513-514` calcula `ditched_surface − bed + drop`, que es justo `depth_in_ditch`. Conviene llamarla directamente al tocar esas líneas.
- **Después:** repetir en el arnés los casos `surface-*` y `channel-*`, porque cambia el texto del núcleo. Corregir en la ficha «Archivos» (6) y la tercera decisión.
- `water_summary.glsl:154-155` no es otra copia: usa la altura sobre el fondo, no el nivel.

### 2. Menor: comentarios que la rama deja atrasados
- `src/WaterGpu/GpuWaterSurface.cs:8-9`: el contrato público de la textura dice «green the depth, in metres». Falta que en una celda con zanja es negativa mientras el agua cabe en ella. Es lo que leerá la 017h.
- `src/Game/Water/water_surface.gdshader:7`: la misma frase, el mismo arreglo.
- `src/WaterGpu/GpuWaterChannels.cs:14-15` (quién enlaza los búferes) y `:257-258` («the sets of the core»): falta la lámina; en el segundo también faltaba ya el resumen.
- `src/WaterGpu/water_ditch.glsl:3`: 121 columnas, en una línea que reescribe la rama.

`GpuWaterChannels.cs` sería el **séptimo** archivo de producción, solo por comentarios, y no está reclamado: **la principal tiene que dar el visto bueno** y ampliar el reclamo.

### 3. Menor: lectura de la textura repetida en el arnés
`tests/WaterGpu.Harness/SurfaceDitchCases.cs:16` y `:164-172` copian `ChannelsPerTexel` y `Texels` de `SurfaceCases.cs:22` y `:403`. Basta con hacerlos `internal` allí y usarlos. Los tests no cuentan para el tope.

## Lo que se pidió mirar

**Mismas operaciones enteras que la gemela: sí** (`DitchLevel.cs:26-34`).
- Capacidad redondeada hacia arriba, cociente hacia abajo y tope en la cota de la celda: iguales. El nivel y la profundidad se restan en entero y solo el resultado pasa a coma flotante.
- El hondo sale del registro, que `GpuChannelRecords.Pack` calcula con el mismo `DitchCell` que usa la gemela.
- Trozo y posición local en la tabla: igual que `record_of` del núcleo. Los casos cubren trozos distintos del primero.

**Profundidad negativa en la vista: bien resuelta** (`water_surface.gdshader:32-37`, leído uso por uso).
- `level_and_depth` es la única lectura de la textura en `src/Game`. Con profundidad negativa devuelve la cota de la celda y 0, lo mismo que una celda seca; con 0 o más no cambia nada.
- **Orilla y río junto a acequia:** `depth_at` mezcla con 0, no con un negativo, así que la orilla queda donde estaría junto a tierra seca.
- **Zanja de 2 m al lado o debajo:** `dug_water_at` compara la cota de la celda con el fondo tallado, como antes. `own.r - own.g` sigue siendo la cota.
- **Boca:** la celda del hueco conserva nivel y profundidad normales (9,50 y 0,50 m en `surface-mouth`); la de la acequia cuenta como seca.
- **Acequia que rebosa:** la profundidad pasa a positiva y la lámina la dibuja sin caso especial.

**`water_step.glsl`: idéntico a `main`** (`git diff main sesion/r1203-lamina` vacío). El hallazgo 1 lo cambiará a propósito.

## Comprobado
- **Filtro sin modelo:** `comprobar-antes-de-revisar.ps1 -SinCompilar` y `comprobar-premisas.ps1`, 0 avisos. No se ha pasado su búsqueda de `using` sin uso, porque cambia el `.editorconfig` del worktree ajeno; leídos a mano, no sobra ninguno.
- **Compilación:** 0 avisos.
- **Arnés** (RTX 4070 Laptop): pasan los 11 `surface-*` de la ficha (`surface-no-compute` con `gl_compatibility`) y `channel-water-tank`, `-mouth-out`, `-film-below`, `-grow`, `-moved` y `channel-summary-depth`. Sin errores de Godot.
- **Conjuntos de enlaces:** al crecer los búferes sube `Generation` y la lámina rehace los suyos antes de pintar. `Load` vacía las cabeceras y marca la lámina para repintar.
- **Orden:** el commit de tests va antes que la implementación, y el fallo inicial es de aserción. La parte de `surface-after-load` posterior al `Load` es guarda de regresión, y la ficha lo dice.
- **Sin lentas, hash ni soak:** correcto. No cambian `src/Simulation`, `src/ModApi`, `src/Content`, `data/` ni SimCli.
- **No repetido:** las pruebas rápidas de la solución (la ficha las da en verde) ni la carga de `water_surface.gdshader` en Godot.

## Queda apuntado (no se puede solucionar aquí)
- **Captura de la orilla junto a una acequia:** la revisa el usuario con la 017h, que ya pide capturas y comprobar la boca.
- **Agua de la acequia sin dibujar hasta la 017h y la 017i:** con esta rama la lámina deja de pintar el agua que cabe en la zanja. Es lo previsto.
- **Partida cargada en pausa:** la tabla de canales llega con el primer paso. Hasta entonces la lámina pinta el agua de las acequias como charcos sobre la hierba (0,3 m de hondo y 0,5 m de ancho llena son unos 7 cm, y se dibuja desde 1 cm). Ya pasa en `main` y no sale de esta rama; la GPU no tiene los canales al cargar. **Para la principal:** añadirlo a los criterios de la 017i, que hoy solo pide que la cinta aparezca al cargar.
