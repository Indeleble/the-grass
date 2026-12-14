# Historia 044: Activar solo el trozo vecino al que el agua puede llegar

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobada)
**Requisitos**: TR-agua-004, TR-agua-007, TR-agua-009
**ADR**: ADR-0001 — Método del agua (aprobado), D11, D14
**Arquitectura**: `docs/20-arquitectura/agua-nucleo.md` §3, «Activar solo hacia donde el agua puede llegar» (D103)
**Decisión**: D103 del 2026-12-12 (`production/informes/decisiones-2026-12-12.md`)
**Origen**: propuesta 1 de la sección D90 de [montaje 018](../montaje/historia-018-agua-en-la-raiz.md). Ganancia estimada allí, sin medir: 25-40 % del tiempo de la gemela en el valle.
**Ensamblados**: Simulation, WaterGpu
**APIs de Godot**: `RenderingDevice` (solo las que ya usa `GpuWaterCore`)

**Comprobado en el código (2026-12-14, main `e89f6699`)**:
- `ActiveChunks.Refresh` recibe `Predicate<int> holdsWater` y `ActivateAround` marca siempre el bloque 3 × 3, igual para un trozo con agua que para uno de entradas.
- `CpuWaterSolver.HoldsWater` para en la primera celda por encima de `FilmUnits`; no dice hacia qué lados puede salir el agua.
- `water_step.glsl`: `holds` pone un solo bit (`HOLDS_WATER`) en `chunk_marks`; `activate` mira el 3 × 3. `GpuWaterCore.Coefficients` no sube el periodo de activación.
- El periodo en datos es 8 subpasos y el trozo mide 16 celdas.

## Criterios de aceptación
- [ ] CA-HID044-1 (lados): con un trozo de 16 y periodo 4, una sola celda mojada en el centro activa solo su trozo; a 4 celdas o menos de un lado, también el vecino de ese lado; a 5, no. Los cuatro lados.
- [ ] CA-HID044-2 (diagonales): la diagonal se activa solo si una misma celda cumple distancia en columnas + distancia en filas ≤ alcance. Dos celdas distintas, una junto a cada lado, activan los dos lados y no la diagonal.
- [ ] CA-HID044-3 (borde del mapa): no se activa ningún trozo fuera del mapa.
- [ ] CA-HID044-4 (entradas y salidas): los trozos de entradas y de celdas de salida siguen activando su bloque 3 × 3 (CA-HID040-6 y 040-7 siguen en verde).
- [ ] CA-HID044-5 (alcance mínimo): el alcance es máx(periodo, 2). Con periodo 1, el resultado es el mismo que calculando todos los trozos.
- [ ] CA-HID044-6 (mismo resultado): en las sondas P1 (periodos 1, 4, 8 y 16, este último igual al lado del trozo) y P5, lámina, caudal, resto, salida y resumen de cada trozo son iguales bit a bit, en cada paso, a los de calcular todos los trozos. Incluye un frente de agua que cruza una esquina en diagonal.
- [ ] CA-HID044-7 (guardas): `CpuWaterSolverGoldenTests` sigue en verde sin cambiar sus hashes.
- [ ] CA-HID044-8 (GPU): el solver de GPU elige los mismos trozos que la gemela (lista comparada en el arnés tras cada paso, con los casos de CA-1 y CA-2) y los casos `activation-*`, `hash-*`, `save-load-continue` y `outlet-film` siguen en verde. El sombreador no contiene el número del alcance: lo recibe de `WaterKernelCoefficients` (CA-HID029b-11).
- [ ] CA-HID044-9 (medida): un día del valle en SimCli, antes y después en la misma sesión, con los mismos hashes; se anotan el tiempo y los trozos activos. Sin umbral.

## Notas de implementación
- `ActiveChunks.Refresh` pasa a recibir, por trozo, **los lados a los que llega el agua** (máscara de 8 bits más el propio), en vez de sí/no. Las entradas mantienen `ActivateAround`.
- La pasada que busca agua ya no puede parar en la primera celda mojada: sigue hasta completar la máscara. Puede parar cuando las ocho direcciones están puestas. Es un bucle caliente: si se recorre primero el borde del trozo o se precalcula la máscara por posición, se anota la medida.
- En GPU, `holds` hace `atomicOr` de la máscara de cada celda; `activate` mira en cada vecino el bit que apunta al trozo que se decide.
- El mínimo de 2 se explica en un comentario (difusión θ): es técnico, no va a `data/`.
- Los tests que hoy fijan una lista de trozos activos se revisan contra la regla nueva; no se relajan las comparaciones bit a bit.

## Archivos
- src/Simulation/Water/ActiveChunks.cs
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/WaterKernelCoefficients.cs
- src/WaterGpu/water_step.glsl
- src/WaterGpu/GpuWaterCore.cs
- tests: `tests/Simulation.Tests/Water/DirectionalActivationTests.cs` (nuevo), `tests/WaterGpu.Harness/ActivationCases.cs`

5 archivos de 6, sin contar los de test. Gemela y GPU van juntas: si se separan, el arnés compara listas distintas.

## Fuera de alcance
- Subpasos por zona, `cfl_surface_factor` y `min_flow_depth_m` (propuestas 2 a 4 de D90).
- Canales y conductos (ADR-0020): multiplican el alcance por el salto máximo cuando se programen.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada: los trozos de entradas y de salidas conservan el bloque 3 × 3. Son pocos y así las fuentes no cambian; acotarlos por celda ahorraría poco]`

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde; arnés de GPU con tarjeta capaz.
**Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: 029b, 040, 043 (implementadas).
- Conflictos: `CpuWaterSolver.cs` con 026, 027, 032 y 035 si se cruzan; `water_step.glsl` con 039.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El resultado no cambia: el hash de la línea base debe ser el mismo.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
