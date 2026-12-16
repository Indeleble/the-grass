# Historia 029c: Solver de GPU: lecturas asíncronas, resumen, valores inválidos y medida

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-029c-solver-de-gpu-lecturas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa: permiso del usuario** (`src/WaterGpu/`, el mismo de la 029).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17
**Pruebas**: criterios de validación de ADR-0001 (necesitan Godot con ventana); revisión previa `production/informes/revisiones/gpu-equivalencia-2026-12-13.md` (E1, E2, I2, I3, M3, M4)
**Requisitos**: TR-agua-022
**ADR**: ADR-0001 — Método del agua (aprobado), D5; ADR-0012 — Guardado y carga (aprobado), D2, D9, D13 y criterio 7 (parada real del guardado con el agua en la GPU); ADR-0017 — Render del terreno y de sus ediciones (aprobado), D12 (`MaxSurface`)
**Resumen del ADR**: el paso k usa el resumen k − R; si no ha llegado se espera. El estado para guardar es el que hay en la GPU, sin cambios.
**Versión del ADR**: ADR-0001 2026-11-29 (con sus notas; R = 8); ADR-0012 2026-12-02; ADR-0017 2026-12-07
**Decisiones**: D19, D20 del 2026-12-12; D41 (64 bits emulados) y D42 (valor inválido → solver inválido hasta `Load`)
**Ensamblado**: WaterGpu
**APIs de Godot**: `RenderingDevice`, `BufferGetDataAsync` (sin verificar en 4.7.2: TR-agua-022; verificar con Context7 antes)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: esperar antes que usar otro resumen.
- Prohibido: llamar al solver de GPU desde el hilo de simulación.
- Límite: 4 ms de GPU por fotograma a 60 fps.

## Criterios de aceptación
- [ ] CA-HID029c-1 (I3, exacto): `TryTakeSummary` y `WaitSummary` entregan el resumen del paso pedido, y ese resumen es **idéntico, campo a campo**, al que da el resumidor público de la gemela (CA-HID042-4) aplicado a `ExportState()` de ese mismo paso: por trozo, volumen (dos palabras de 32 bits: 256 celdas de `int32` no caben en 32), celdas mojadas, lámina máxima (`techo(agua / 4)` en entero, sin `float` intermedio) y superficie máxima (`fondo / 4 + lámina`, con el fondo ya editado en ese paso; ADR-0017 D12).
- [ ] CA-HID029c-2 (E2): el resumen lleva también `ServedWithdrawals` y `ServedTransfers` (en el orden de la entrada), `RiverInflowUnits` y `OutflowUnits`, iguales a los que se leyeron en el arnés de la 029d y la 029b.
- [ ] CA-HID029c-3 (D19, M4): el resumen cuenta las películas de los trozos no calculados, igual que la gemela. `[PREGUNTA: aplicada la recomendada: se resumen todos los trozos en cada paso, sin la caché de la 040, si la medida del criterio 7 lo permite; si no, se copia la caché. Con el criterio 1 el resultado es el mismo por los dos caminos]`.
- [ ] CA-HID029c-4: `RequestSheet`, `TryTakeSheet` y `WaitSheet` (029f) entregan la lámina con su número de paso.
- [ ] CA-HID029c-5: retrasar la llegada de una lectura no cambia el hash. La regla está en la simulación desde la 029f (D70); aquí, un caso del arnés con la GPU (`late-readback`) que compara hashes con la gemela.
- [ ] CA-HID029c-6 (I2, D42): el núcleo de resumen cuenta las celdas con agua negativa y las caras con caudal no finito, y lee la marca de desbordamiento de `apply_sources` (CA-HID029d-6). Si alguna cuenta no es cero, el solver queda inválido hasta `Load`, como en la historia 041, con un diagnóstico que dice qué cuenta y en qué paso; ningún resumen ni estado posterior se entrega como válido. Casos del arnés: un NaN y un agua negativa inyectados por `Load` en el búfer (saltando la comprobación de la 042 solo en el arnés) y el desbordamiento de la 029d.
- [ ] CA-HID029c-7 (medida, M3): se anotan los ms por paso medidos, incluidos los dos casos caros: el mapa lleno de películas tras una tormenta (D19) y un embalse de 30 m, que obliga a unos 865 subpasos a todo el mapa activo. Y los ms de `ExportState` a 4 km (parada real del guardado, ADR-0012 criterio 7).
- [ ] CA-HID029c-8 (D20, E1): la lectura del estado para guardar entrega el resto por cara como el mismo entero de la gemela; guardado en GPU y cargado en CPU, el estado es idéntico.

## Notas de implementación
- La retrollamada de lectura y el hilo de render se verifican primero (agua-nucleo, pregunta 10).
- El resumen se compara con el resumidor de la gemela sobre el estado exportado, no con la dinámica de la gemela: así atrapa cualquier `float` intermedio sin depender de la tolerancia.
- El volumen y los acumulados de 64 bits se suman en dos palabras (D41) y se recomponen en la CPU.

## Fuera de alcance
- Render del agua y núcleo de humedad (039). Qué hace la partida ante el solver inválido (la historia que monte el solver en `Game`).

## Archivos
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/GpuWaterReadback.cs (nuevo)
- src/WaterGpu/water_summary.glsl (nuevo)
- Test: tests/WaterGpu.Harness/GpuHarness.cs (casos nuevos)

## Casos de prueba
Casos del arnés: `summary-equals-twin`, `summary-served`, `summary-films`, `sheet`, `late-readback`, `invalid-nan`, `invalid-negative`, `invalid-overflow`, `measure-films`, `measure-reservoir`, `measure-export`, `save-gpu-load-cpu`.

## Evidencias
**Tipo**: Integración · **Exigido**: el arnés con ventana, con su salida anotada.
**Fallo inicial** (f9a2672f, el solver solo con la firma de `LoadUnchecked`): `Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness -- --case <los 12 casos>,sources-overflow` (con ventana): 11 casos «FAIL - NotImplementedException: The summary and the sheet of the GPU are hydrology 029c.»; `measure-export` y `sources-overflow` en PASS (no dependen de las lecturas).
**Verde final** (38e75e4d y a014b966): los 12 casos en PASS, y los 30 anteriores del arnés también (`no-compute` con `--rendering-method gl_compatibility`). Las rápidas de la solución: 1303 + 7334, todas en verde. Las lentas de Water: 21/21 (9 min 53 s). Caso añadido en la revisión: `invalid-surface`, en PASS. Medidas (CA-7, mapa de 2000 × 2000 celdas, una GPU de escritorio, el resumen incluido):
- películas tras una tormenta: 2 subpasos, 3,4 ms por paso;
- embalse de 30 m: 865 subpasos con todo el mapa activo, 1159 ms por paso (≈ 1,34 ms por subpaso);
- `ExportState` (la parada real del guardado): 95,6 ms (81,7 ms en el arranque en rojo).

**Desviaciones**:
- Archivos: además de los 3 listados, `GpuWaterSummary.cs` (nuevo; el despacho y la decodificación del resumen) y unos accesores en `GpuWaterSources.cs` y `GpuWaterCore.cs`, para copiar lo servido y lo que salió sin lecturas bloqueantes: 6 archivos de `src`, dentro del límite.
- CA-5: `[PREGUNTA: aplicada la recomendada: la regla del hash está en la simulación (029f); el caso `late-readback` comprueba que las lecturas tomadas R pasos tarde dan los mismos resúmenes, la misma lámina y el mismo estado que las tomadas al momento, sin comparar con la gemela (la dinámica de la GPU no es la de la gemela bit a bit)]`.
- CA-6: `[PREGUNTA: aplicada la recomendada: el núcleo recorta el caudal con min/max y un NaN cargado no llega al final de un paso; el caso `invalid-nan` resume el estado cargado sin paso (`SummarizeLoaded`, solo para el arnés)]`. La gemela rechaza en `BeginStep` lo que desbordaría (041); la GPU no conoce el agua sin leerla, así que lo marca y queda inválida al llegar el resumen.
- CA-3: se resumen todos los trozos en cada paso, sin la caché de la 040; la medida lo permite.
- Deuda heredada 1 (búferes de las fuentes por paso): la medida no lo pide; queda. Deuda heredada 2 (fondo + agua más allá de 32 bits): se cuenta en el núcleo de resumen y deja el solver inválido.
- Contrato de la 041 en la GPU: un `Advance` que lanza deja el solver inválido hasta `Load`; `BeginStep` aún no (sus fuentes ya han escrito en la GPU si lanza después).
- Sin soak: la 029c no cambia `Simulation`.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS (tras arreglar el obligatorio) · Archivos: GpuWaterSolver.cs, GpuWaterSummary.cs, GpuWaterReadback.cs, water_summary.glsl, GpuWaterSources.cs, GpuWaterCore.cs
1. El recuento «fondo + agua más allá de int32» no tenía caso en el arnés. — Consecuencia: un cambio en el núcleo de resumen podía romperlo sin que nadie lo notara. — Propuesta: arreglado en el commit del caso `invalid-surface`.
2. `GpuWaterSolver.cs` tiene 429 líneas (umbral ~300): es la fachada de buffers, fuentes, núcleo, resumen y lámina. — Consecuencia: crece con cada historia que la toca. — Propuesta: deuda (disparador: la 029e, que monta el solver; sacar la lámina a su propia clase).
3. `BeginStep` de la GPU no deja el solver inválido si lanza después de despachar las fuentes (contrato de la 041). — Consecuencia: un fallo del dispositivo a mitad de `BeginStep` deja agua tomada sin paso. — Propuesta: deuda (disparador: la 029e o la historia que trate los fallos del dispositivo).
4. El paso de un embalse de 30 m a 4 km cuesta 1159 ms (865 subpasos): a 4 ms de GPU por fotograma son unos 290 fotogramas por paso. — Consecuencia: a 1x puede no llegar al ritmo del paso del mundo. — Propuesta: medir con la partida montada (029e) frente al presupuesto de ADR-0001.

## Dependencias
- Depende de: historia-029b-solver-de-gpu-nucleo.md; historia-029f-lamina-pedida-fuera-del-hash.md; historia-042-acceso-publico-del-agua.md; historia-008-retardo-y-estado-exportable.md; historia-041-fallo-a-mitad-de-paso.md
- Desbloquea: historia-029e-solver-de-gpu-en-game.md (D69)

## Deuda heredada de la 029b (disparador: esta historia)
- Sugerencia 1 de su revisión: las fuentes (029d) crean 8 búferes y un `uniform set` en cada paso; pasar a búferes que solo crecen, como los del núcleo, si la medida de CA-HID029c-7 lo pide.
- Sugerencia 2: fondo × 4 + agua puede pasar de 32 bits en la GPU tras una edición de cota o con las entradas (`Load` lo rechaza, `BeginStep` no); marcarlo en el núcleo de resumen como el desbordamiento de las fuentes (encaja en CA-HID029c-6).

## Bloqueos
- **Resuelto por D70 (2026-12-14)**: el usuario decidió sacar el arreglo a `historia-029f-lamina-pedida-fuera-del-hash.md` (implementada): el hash lleva el paso pedido hasta p + R, la lámina entra al publicarse, la simulación la espera con `IWaterSolver.WaitSheet` y el guardado la espera y la guarda. `GpuWaterSolver.WaitSheet` tiene solo la firma; implementarla es de esta historia. Lo que sigue es el análisis original.
- **Resuelto (2026-12-14)**: la 041 quedó implementada en la misma rama, y la principal encadenó las dos de forma explícita en el prompt de la sesión.
- **CA-HID029c-5 y el hallazgo 3 de `production/informes/revisiones/codigo-2026-12-13.md`** (2026-12-14, sesión r124-gpu). El hash depende de cuándo llega la lámina pedida porque `WaterPublication.WriteState` escribe `_arrivedSheet` entre p y p + R (`src/Simulation/Water/WaterPublication.cs:46-54`). Eso está en `Simulation`, y ningún archivo de `Simulation` está en la lista de esta historia: por el prompt, la sesión para.
  - **Por qué no se arregla solo desde `WaterGpu`**: el solver podría retener la lámina y entregarla justo en p + R (`TryTakeSheet` con espera en ese paso), y el hash de la GPU ya no dependería de la llegada. Pero (a) el solver no conoce R (`WaterSolverParameters` no lo lleva; R sale de la instantánea cargada y una partida cargada conserva el suyo); (b) un `Try` que bloquea rompe el contrato de `IWaterSolver`; (c) una lámina pedida y aún en la GPU no se guarda (`ReadState`: «the twin hands it over at once»), así que guardar entre p y p + R y cargar lanza en p + R. Son reglas de la simulación, no del solver.
  - **Propuesta (la del hallazgo)**: entre p y p + R el hash lleva solo el paso pedido; la lámina entra en el estado al publicarse en p + R, esperándola entonces si no ha llegado (`IWaterSolver.WaitSheet`, simétrico de `WaitSummary`). Archivos que añadir a esta historia: `src/Simulation/Water/WaterPublication.cs`, `src/Simulation/Water/IWaterSolver.cs` y `src/Simulation/Water/CpuWaterSolver.cs` (y sus tests en `tests/Simulation.Tests/Water`). Con los 4 de `src/WaterGpu` ya listados, serían 7: por encima del límite de 6. `[PREGUNTA: recomendada: sacar el arreglo de `Simulation` a una historia pequeña propia, antes de la 029c, que cambia el hash de la gemela y por eso lleva soak; la 029c queda con CA-5 comprobado contra ella]`. Queda además sin decidir qué pasa al guardar con una lámina pedida y no llegada (hallazgo 5 y nota de la 016). `[PREGUNTA: recomendada: el guardado espera la lámina, como `Export` espera los resúmenes, y la guarda junto al paso pedido; no entra en el hash hasta publicarse]`

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
