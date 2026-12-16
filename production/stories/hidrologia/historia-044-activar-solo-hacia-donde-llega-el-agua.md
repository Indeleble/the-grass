# Historia 044: Activar solo el trozo vecino al que el agua puede llegar

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14 (implementada, sesión r159-agua)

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
- [x] CA-HID044-1 (lados): con un trozo de 16 y periodo 4, una sola celda mojada en el centro activa solo su trozo; a 4 celdas o menos de un lado, también el vecino de ese lado; a 5, no. Los cuatro lados.
- [x] CA-HID044-2 (diagonales): la diagonal se activa solo si una misma celda cumple distancia en columnas + distancia en filas ≤ alcance. Dos celdas distintas, una junto a cada lado, activan los dos lados y no la diagonal.
- [x] CA-HID044-3 (borde del mapa): no se activa ningún trozo fuera del mapa.
- [x] CA-HID044-4 (entradas y salidas): los trozos de entradas y de celdas de salida siguen activando su bloque 3 × 3 (CA-HID040-6 y 040-7 siguen en verde).
- [x] CA-HID044-5 (alcance mínimo): el alcance es máx(periodo, 2). Con periodo 1, el resultado es el mismo que calculando todos los trozos.
- [x] CA-HID044-6 (mismo resultado): en las sondas P1 (periodos 1, 4, 8 y 16, este último igual al lado del trozo) y P5, lámina, caudal, resto, salida y resumen de cada trozo son iguales bit a bit, en cada paso, a los de calcular todos los trozos. Incluye un frente de agua que cruza una esquina en diagonal.
- [x] CA-HID044-7 (guardas): `CpuWaterSolverGoldenTests` sigue en verde sin cambiar sus hashes.
- [x] CA-HID044-8 (GPU): el solver de GPU elige los mismos trozos que la gemela (lista comparada en el arnés tras cada paso, con los casos de CA-1 y CA-2) y los casos `activation-*`, `hash-*`, `save-load-continue` y `outlet-film` siguen en verde. El sombreador no contiene el número del alcance: lo recibe de `WaterKernelCoefficients` (CA-HID029b-11).
- [x] CA-HID044-9 (medida): un día del valle en SimCli, antes y después en la misma sesión, con los mismos hashes; se anotan el tiempo y los trozos activos. Sin umbral.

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
- `[PREGUNTA: aplicada la recomendada: para que el arnés compare la lista de la gemela (CA-8), Simulation abre lo interno a WaterGpu.Harness con un InternalsVisibleTo en CpuWaterSolver.cs, como ya hace GpuWaterSolver.cs con WaterGpu. Sin archivo nuevo]`

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde; arnés de GPU con tarjeta capaz.
**Fallo inicial**:
- Gemela, `6efdbeb2`: 29 de 31 en rojo. Los de CA-1 a CA-3 y CA-5 activaban el bloque 3 × 3 entero (por ejemplo, «Expected: [4] · Actual: [0, 1, 2, 3, 4, ···]»). El de la esquina fallaba con «every chunk was always active: the case proves nothing». Los dos de CA-4 ya pasaban, porque son guardas. `e1ebdd5f` corrige tres distancias mal sumadas en los datos del test.
- GPU, `679b0012`, con el sombreador anterior: `activation-reach: FAIL - period 1, wet CellIndex { Value = 264 }: the GPU chose 0,1,2,4,5,6,8,9,10; the twin 0,1,4,5`.

**Verde final** (`e9bae670`, `f4825bb3` y `b7b72654`):
- Build sin warnings y `dotnet format` limpio.
- Rápidas: 7715 (`Simulation.Tests`) y 1303 (`Presentation.Tests`). `CpuWaterSolverGoldenTests` no cambia sus hashes (CA-7).
- Lentas de `Water`: 21 de 21. Incluyen las 5 nuevas: P1 en 64 × 64 con trozos de 16 y periodos 1, 4, 8 y 16, y P5.
- Arnés con ventana, 10 de 10: `activation-reach`, `activation-p1` (periodos 1, 4 y 8, el lado del trozo del arnés), `activation-p5`, `films-off`, `outlet-film`, `activation-period`, `hash-repeat`, `hash-split-step`, `save-load-continue` y `mid-step`.
- `CpuWaterSolverDeterminismTests.WetChunk_…` fijaba el 3 × 3. Ahora cuenta los vecinos alcanzables: 6, 3 y 5.

### Medida (CA-HID044-9)
Comando: `dotnet run -c Release --no-build --project tools/SimCli -- --seed 1 --days 1`, con río y 24 hilos. Las dos tandas se hicieron en la misma sesión, una tras otra, con otras sesiones abiertas en el equipo.

| Versión | Creación + 06:00→12:00 | 12:00→24:00 | Día entero | ms por paso | Hash 12:00 | Hash 24:00 |
|---|---|---|---|---|---|---|
| antes (`171b5484`) | 45 s | 288 s | 333 s | 308 | `f0111ffd7b28c296` | `0d59f30b7b59b9c9` |
| después (`b7b72654`) | 39 s | 194 s | **232 s** | **215** | `f0111ffd7b28c296` | `0d59f30b7b59b9c9` |

- El día pasa de 333 a 232 s (−30 %, ×1,43), con los mismos hashes y sin violaciones de conservación. La estimación de D90 era un 25-40 %.
- La tarde gana más que la mañana (−33 % frente a −13 %): es cuando hay más trozos activos alrededor del agua.
- Los trozos activos no se contaron. SimCli no los imprime y `tools/` no es de esta sesión. Se quedan para una sonda de `/perf-profile`.
- La búsqueda del agua ya no para en la primera celda mojada: recorre el trozo con una tabla de alcance por posición y para con el bloque completo. Ese coste va incluido en la medida.

## Dependencias
- Depende de: 029b, 040, 043 (implementadas).
- Conflictos: `CpuWaterSolver.cs` con 026, 027, 032 y 035 si se cruzan; `water_step.glsl` con 039.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El resultado no cambia: el hash de la línea base debe ser el mismo.) Desviación: no se hizo el soak de 30 días. Un día de SimCli con semilla 1 da los mismos hashes a las 12:00 y a las 24:00 que antes del cambio.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ActiveChunks, CpuWaterSolver, WaterKernelCoefficients, water_step.glsl, GpuWaterCore
1. Los `InternalsVisibleTo` de Simulation están repartidos (KeyedRandom.cs y CpuWaterSolver.cs) — Consecuencia: quien busque qué ensamblados ven lo interno puede no encontrar uno — Propuesta: deuda (disparador: el próximo InternalsVisibleTo de Simulation; reunirlos en un AssemblyInfo, ruta de la principal)

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
