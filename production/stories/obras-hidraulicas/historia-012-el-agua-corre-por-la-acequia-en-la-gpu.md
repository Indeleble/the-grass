# Historia 012: El agua corre por la acequia en la GPU: núcleo, resumen y lámina, con paridad y coste

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), filas OH3 y OH4 (GPU)
> **Estado**: Lista (tras 009 y 011)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r685: creada)

## Contexto
**Origen**: lo mismo que la 009, en el solver del juego. ADR-0020, pauta: «todo cambio de estos núcleos debe hacerse a la vez en la gemela y en la GPU»; aquí va justo detrás y se mide contra ella. Historia de núcleo (criterios revisados por `qa-tester` antes de `Lista`) y de sombreadores: la revisa `godot-shaders-specialist` antes de `Implementada` `[PREGUNTA: aplicada la recomendada: los núcleos de cálculo `.glsl` cuentan como sombreadores para esa regla]`.
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 2 y 9; «Pendiente de arquitectura» (la medida sin acequias se repite en la historia).
**Pruebas**: CA-10 (en la GPU), CA-46.
**Requisitos**: TR-agua-015, TR-agua-016.
**ADR**: ADR-0020 (aprobado), D3, D4, D9 (tolerancia en la lámina, igualdad en lo entero) y «Criterios de validación» 1 y 8; nota de S-7d (TFx); ADR-0001 (aprobado), D11 y D13.
**Ensamblados**: WaterGpu · **APIs de Godot**: `RenderingDevice` (despachos ya en uso), GLSL de cálculo con `precise`

### Qué hay hoy (leído en el código, `cda6f72d`)
- `water_step.glsl`: `move_face` (`src/WaterGpu/water_step.glsl:152`) calcula una sola lámina por cara con `bed + water`; `water_summary.glsl` hace el resumen; `water_surface.glsl` (`:35-37`) escribe nivel y profundidad de cada celda para la vista como `bed + water`.
- La 011 deja registros y marcas en búferes; la 009 y la 010 dan la referencia en la gemela.

## Criterios de aceptación
- [ ] `water_step.glsl`: un trozo sin marca recorre el camino de hoy; uno marcado lee el registro de la celda, usa η (fondo + V / superficie de zanja, mismas operaciones enteras que `DitchLevel`) y suma el caudal de canal en las caras con fila (TFx sin bit «extendida»: solo enlaces E y S y sus entrantes). Test antes en el arnés (aserción que falla: el caso de la cadena recta de la 009 en la GPU deja la última celda seca).
- [ ] Paridad con la gemela en el arnés (casos de la 009: recta 0°, 45°, arco de 5 m, con depósito y con el río del valle): IoU de celdas con agua ≥ 0,997 (`HydrographIoU`, `CoreCases.cs:20`), **balance igual a la unidad**, 0 celdas negativas, y bit a bit el agua entera por celda y el resto entero por cara `[PREGUNTA: aplicada la recomendada: los caudales `float32` con la tolerancia de D9, el resto de enteros igual]`. Dos ejecuciones del mismo caso en la GPU dan el mismo hash. Sin canales, el arnés de hoy sin cambios.
- [ ] (Partido en la 012a) `MaxChannelDepth` en el resumen de la GPU y el mismo N con los dos solvers. Aquí no se toca; la paridad del criterio 2 se mide con N fijado a mano hasta que la 012a esté.
- [ ] `water_surface.glsl`: en una celda con zanja, nivel = η y profundidad = η − fondo, para que la vista vea el agua de la acequia; test en el arnés: se lee la imagen de la lámina y, en una celda con zanja a medio llenar, nivel = η y profundidad = η − fondo de la gemela, igual en entero `[PREGUNTA: aplicada la recomendada: la vista recibe el nivel de la zanja; si el prototipo de aspecto pide otro dato (por cara), se cambia en la 017]`.
- [ ] Coste en la GPU frente al núcleo sin canales, a 4 km (criterio 1 de ADR-0020): sin acequias ≤ 5 % (se repite la medida de S-7d), con 200 ≤ 5 %, con 2.000 ≤ 10 % (CA-46). Se anota la máquina y si estaba libre; si no lo está, queda pendiente en reposo (punto 3 de «Revisión independiente antes de integrar»).
- [ ] Mismo hash con el paso repartido en fotogramas (criterio 8).

## Archivos
Producción: 3 (≤ 5; contados con `GpuWaterSolver.cs`, `GpuWaterSummary.cs` y `WaterProcesses.cs` en el código: el resumen y el paso del N al planificador pasan a la 012a). Los enlaces del conjunto del paso (`_stepSet`, `GpuWaterCore.cs:191`) los añade la 011 (su ficha lista `GpuWaterCore.cs`); el conjunto de la lámina (`GpuWaterSurface.cs`, `Set()`, solo enlaza hoy agua, fondo e imagen) no lo toca la 011, y aquí hay que añadirle el registro de zanja.
- src/WaterGpu/water_step.glsl
- src/WaterGpu/water_surface.glsl
- src/WaterGpu/GpuWaterSurface.cs (enlace del registro de zanja en el conjunto de la lámina)
Tests: `tests/WaterGpu.Harness/` (casos de canal en `CoreCases.cs` o en una clase nueva).

## Fuera de alcance
- Compuertas, conductos y el bit «extendida» (OH5, OH7); uniones con agua (OH11).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los tres.

## Qué cambia en el hash, la huella y el soak
El hash de la GPU con acequias (la gemela no cambia). Sin acequias, nada.

## Dependencias
- Depende de: 009, 011.
- Desbloquea: 012a; 016 (la herramienta en el juego, junto con la 012a) y 017.

## Evidencias
**Tipo**: Integración · **Exigido**: arnés en verde; el test antes que la implementación; medidas o su pendiente; revisión de `godot-shaders-specialist`.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (La gemela no cambia; el soak es de la gemela.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 017.)
- [ ] /revisar-codigo aprobado.
