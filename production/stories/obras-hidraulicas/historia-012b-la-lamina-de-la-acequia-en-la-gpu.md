# Historia 012b: La lámina de la acequia en la GPU: el nivel que ve la vista

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH3 (GPU)
> **Estado**: Implementada
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1203-lamina
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (implementada; antes, 2026-12-29: r1137: la boca, tras la 038; r1110: partida de la 012 por la revisión previa de la 011)

## Contexto
**Origen**: la 012 se pasaba de 5 archivos al contar los enlaces de los búferes de canal. Aquí va lo que la vista lee del agua en una celda con zanja. Sombreador de cálculo: lo revisa `godot-shaders-specialist` antes de `Implementada`.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2.
**Pruebas**: CA-10 (en la GPU).
**Requisitos**: TR-agua-015.
**ADR**: ADR-0020 (aprobado), D3 y D9; ADR-0001 (aprobado), D11 y D13.
**Ensamblados**: WaterGpu · **APIs de Godot**: `RenderingDevice`, GLSL de cálculo

### Qué hay hoy (leído en el código, `fc682678`)
- `water_surface.glsl` (`:35-37`) escribe el nivel y la profundidad de cada celda como `bed + water`. `GpuWaterSurface.Set()` enlaza agua, fondo e imagen, una vez, al crearse.
- La 012 deja en `GpuWaterChannels` los búferes a la vista y el aviso de que han cambiado; su ficha describe el formato de los registros.

## Criterios de aceptación
- [x] (`surface-ditch`) En una celda con zanja, nivel = η y profundidad = η − cota del terreno, no η − fondo (con η − fondo saldría agua sobre la hierba en ladera: motivo en la 017h), con las mismas operaciones enteras que `DitchLevel`. Test antes en el arnés, leyendo la imagen: en una celda con zanja a medio llenar, los dos valores son los de la gemela, iguales en entero (aserción que falla: hoy el nivel es `bed + water`) `[PREGUNTA: aplicada la recomendada: la vista recibe el nivel de la zanja; si el prototipo de aspecto pide otro dato (por cara), se cambia en la 017]`.
- [x] (`surface-mouth`) **Boca**: en la celda del hueco (río o zanja) la zanja tiene capacidad 0, y la imagen da el nivel y la profundidad de una celda sin acequia. Con 0,5 m de agua sobre 9,00 y una acequia que sale a 9,70, el nivel es 9,50. Caso en el arnés.
- [x] (`surface-grow`) El conjunto de la lámina se rehace cuando crecen los búferes de canal. Test antes en el arnés: pintar, un paso que los haga crecer y pintar otra vez, con los valores de la gemela y sin errores de Godot.
- [x] (`surface-after-load`) Pintar entre `Load` y el primer paso no usa zanjas de la partida anterior (la 011 vacía las cabeceras al cargar): caso en el arnés.
- [x] (`surface-values`, `-mid-step`, `-read-only`, `-idle`, `-released`, `-thread`, `-no-compute`) Sin acequias, `surface-values` y los demás casos `surface-*` no cambian, y en pausa sigue sin pintar (`surface-idle`).

## Archivos
Producción: 6 (≤ 6). Aparte, como arreglo suelto de la revisión previa con el visto bueno de la principal, dos comentarios de `src/WaterGpu/GpuWaterChannels.cs`.
- src/WaterGpu/water_surface.glsl
- src/WaterGpu/GpuWaterSurface.cs (enlace de cabeceras y registros)
- src/WaterGpu/GpuWaterSolver.cs (pasar los búferes a la lámina)
- src/WaterGpu/water_ditch.glsl (`ditched_surface`, común al núcleo y a la lámina)
- src/WaterGpu/water_step.glsl (usa la del include; mismas cuentas)
- src/Game/Water/water_surface.gdshader (profundidad negativa = seco a la cota de la celda)
Tests: `tests/WaterGpu.Harness/` (`SurfaceDitchCases.cs`, `SurfaceCases.cs`, `GpuHarness.cs`).

## Fuera de alcance
- El núcleo del paso (012) y el N (012a); el aspecto de la acequia y de su agua ([017](historia-017-ver-la-acequia-y-su-agua.md)).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los tres.

## Qué cambia en el hash, la huella y el soak
Nada: la lámina solo se lee para dibujar.

## Dependencias
- Depende de: 012 y 038.
- Desbloquea: 016 y 017.
- En serie con: 012a (las dos tocan `GpuWaterSolver.cs`).

## Evidencias
**Tipo**: Integración · **Exigido**: arnés en verde; el test antes que la implementación; revisión de `godot-shaders-specialist`.
**Fallo inicial** (2026-12-30, `SurfaceDitchCases.cs`, antes de implementar; `Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness --position -4000,-4000 --resolution 64x64 -- --case surface-ditch,surface-mouth,surface-grow,surface-after-load`, RTX 4070 Laptop):
- `surface-ditch: FAIL - a ditch half full: cell 324 painted level 400000 and depth 0 units, expected 388000 and -12000`
- `surface-mouth: FAIL - a mouth: cell 340 painted level 400000 and depth 0 units, expected 388000 and -12000`
- `surface-grow: FAIL - before the growth: cell 324 painted level 400750 and depth 750 units, expected 393000 and -7000`
- `surface-after-load: FAIL - with ditches: cell 324 painted level 400750 and depth 750 units, expected 393000 and -7000` (cae en la primera pintada; la de después del `Load` es guarda de regresión)
**Verde final** (2026-12-30, RTX 4070 Laptop, mismo ejecutable y opciones): pasan `surface-ditch`, `surface-mouth`, `surface-grow`, `surface-after-load`, `surface-values`, `surface-mid-step`, `surface-read-only`, `surface-idle`, `surface-released`, `surface-thread`, `surface-no-compute` (con `--rendering-method gl_compatibility`), `channel-water-tank`, `-straight45`, `-river`, `-mouth-out`, `-film-below`, `-grow`, `-moved` y `channel-summary-depth`, sin errores de Godot. `dotnet build` sin warnings; `dotnet test TheGrass.sln --filter "Category!=Slow"`: 3824 + 12190 en verde, 1 omitido, 0 fallos.
**Tras los arreglos de la revisión previa** (2026-12-30, `b33b8a17e` y `dcd9dfc46`, mismo equipo y opciones): pasan los 11 `surface-*` y los 41 `channel-*` que no miden coste ni memoria, sin errores de Godot; build sin avisos; rápidas de `Simulation.Tests`: 12190 en verde, 1 omitido, 0 fallos, y las de `Presentation.Tests`, en verde.
**Sin lentas ni soak**: no cambia `src/Simulation`, `src/ModApi`, `src/Content` ni `data/`.
**Captura**: NO VERIFICADA. El cambio de `water_surface.gdshader` no altera nada con profundidades ≥ 0 (todo lo que hay sin acequias); compila cargado en el proyecto del arnés (18 uniformes, sin errores). El efecto junto a una acequia se mira con la 017h.
**Deuda**: `comprobar-deuda.ps1`: TD-485 y TD-490 (CARPETA, destino hidrología 046b); la historia no toca el reparto ni el coste del paso, disparador no cumplido.

## Decisiones
- `[PREGUNTA: aplicada la recomendada]` «Cota del terreno» es el fondo efectivo de la celda que tiene la GPU (terreno más obstáculo).
- `[PREGUNTA: aplicada la recomendada]` La vista trata una profundidad negativa como celda seca a su cota (`level_and_depth`); la cinta de la 017h puede leer la textura sin ese recorte.
- `ditched_surface` vive en `water_ditch.glsl` y la usan el núcleo y la lámina, para que el agua dibujada sea siempre la que se calcula. `is_above_film_in_its_ditch` llama directamente a `depth_in_ditch`, que es la misma cuenta.

## Revisión de código
**`godot-shaders-specialist`** (2026-12-30, solo lectura): sin defectos en push constant, enlaces, sincronización ni vida de los conjuntos. Un medio (la profundidad negativa retiraba la orilla del agua junto a una acequia), arreglado en `water_surface.gdshader`; dos menores (una línea de más de 120 columnas y la lista de archivos), arreglados. 
**Revisión independiente** (r1204, `previa-r1203-lamina.md`, 2026-12-30): 3 menores (cuenta repetida, comentarios atrasados, lectura repetida en el arnés), arreglados en la rama. Falta el repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 017.)
- [ ] /revisar-codigo aprobado.
