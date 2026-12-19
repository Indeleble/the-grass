# Revisión independiente: hidrología desde la historia 005

Sesión de solo lectura `r354-revision-hidrologia`, 2026-12-19. Decisión del usuario del 2026-12-19 (revisar lo anterior a la norma, por módulos y por riesgo); regla 1 de «Revisión independiente y agentes especialistas» (`.claude/rules/sesiones.md`).

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Ruta src/Simulation/Water`: sin hallazgos.
- Última batería: `production/informes/baterias/2026-12-19-bateria.md` (c0f6c8e2, PASS, 1732 + 9398). No he compilado ni pasado tests (batería completa en marcha).
- No repito lo de `hallazgos-abiertos.md` ni lo de las revisiones de 001-004 y la adversaria del 2026-12-12 (`codigo-agua-adversaria-2026-12-12.md`): H1 (películas) quedó cerrado por 040/044 y H3 (fallo a mitad de paso) por 041; lo he comprobado en el código. La 026 y la 046a no se revisan aquí.

## Qué he leído
- Todo `src/Simulation/Water` salvo `BankElevation` y `FloodStates` (026): solver gemelo (`CpuWaterSolver`, `FaceMoves`, `SurfaceFlux`/`FaceCarry`, `ActiveChunks`, `WaterChunkSummarizer`, `PooledPartitionRunner`), entradas (`WaterSources`, `WaterStepInput`, `WaterRequests`, `WaterLedger`), río (`RiverInflow`, `RiverBoundary`, `FloodPeak`, `StormRain`), estado, hash y guardado (`WaterState`, `WaterStateHashing`, `WaterSaving`, `WaterPublication`, `WaterSimulation`), estados diarios (`CellWaterStates`), asentamiento (`DepressionFill`, `ChannelSteadyDepth`, `WaterSettlingStart/Run`) y suelo y acuífero (`SoilLayers`, `Infiltration`, `SoilBucket`, `LateralMoisture`, `OpenWaterEvaporation`, `SoilSubstepPlanner`, `Aquifer`, `AquiferReaches`, `ReachDischarge`).
- `src/WaterGpu/water_step.glsl` contra la gemela, y la parte de `GpuWaterSolver`/`GpuWaterCore` que toca el lecho y las salidas.
- Montaje y carga: `SessionWater`, `GameSession` (orden de montaje), `SessionLoad`, `TerrainGridSaving`, `TerrainChangeRecorder`.
- `data/water/*` y `data/world/substrates` (esquema: sin ceros que dividan). Tests de `tests/Simulation.Tests/Water` por nombres y aserciones; a fondo `WaterSavingTests`, `SoilBucketTests`, `LateralMoistureTests` y los de continuidad de `Session`.

## Lo que resiste
- **Conservación del núcleo:** cada cara la calcula una sola vez su dueña y la aplican las dos celdas con el mismo entero (CPU y GLSL); el tope de 1/4 del donante y el acarreo entero (043) impiden agua negativa; las salidas se drenan solo en trozos que siempre están activos (CPU `OutletChunks`; GPU marca `InputsBit | OutletsBit`).
- **Reparto de retiradas y traslados:** fracción por defecto y unidades sobrantes en orden canónico; nunca sobra ni falta una unidad. Libro de retiradas en cola alineada con los resúmenes R pasos atrás, con hash y guardado por id de texto.
- **Determinismo:** particiones por trozo o por fila que escriben solo lo suyo; el número de hilos no cambia nada; `PriorityQueue` solo en cálculos cuyo resultado no depende del orden de empates (distancias, niveles de vertido); sin `Dictionary` iterado con efecto.
- **Suelo y acuífero (como piezas):** infiltración, evaporación libre, cubo, humedad lateral (las dos celdas de una cara calculan la misma cantidad), descarga por tramos y acuífero lineal conservan al último `f`; el calendario de subpasos redondea el total acumulado.
- **Estado en el hash:** lámina, caudal y resto por cara, resúmenes pendientes, saldos, restos del río y de las entradas, peticiones abiertas, publicación y estados del día. Lo que no está (trozos activos, resúmenes de trozos quietos) es derivado y la carga lo rehace activando todo, que da el mismo resultado bit a bit.

## Hallazgos

### S1 — Serio: al cargar, el solver sigue con el lecho del valle generado, sin las ediciones del guardado
- **Dónde:** `CpuWaterSolver.cs:84` (`_bed` solo se rellena en el constructor) y `:111-126` (`Load` copia el agua, no el lecho); igual en `src/WaterGpu/GpuWaterSolver.cs:63` y `:106`. `SessionWater.cs:44` construye el solver con `BedOf(terrain)` al montar; `SessionLoad.cs:44` monta con `GameSession.Build` el valle de la semilla y después importa las secciones; `TerrainGridSaving.cs:37-55` carga las ediciones sobre ese valle sin anotar cambios («a load changes nothing»); `WaterSaving.cs:124` (`RebuildDerived`) no hace nada.
- **Escenario:** el jugador cava una zanja o levanta un obstáculo junto al río (cualquier celda con `Effective` distinto del generado), guarda y carga. El terreno cargado tiene la zanja; el agua no la ve: sus caras usan la cota vieja y `TerrainChanges` no vuelve a publicar esas celdas. El hash del primer paso coincide (el lecho no entra en la sección del agua), pero en cuanto el agua pasa por la celda editada la partida cargada diverge de la que no se guardó. Rompe TR-guardado-002 y el criterio 4 de ADR-0029 en toda partida con obras.
- **Por qué no lo ven los tests:** `WaterSavingTests.cs:35` y `SessionRoadWorkTests.cs:102` guardan antes de cualquier edición del terreno; `SessionContinuityTests` no edita.
- **Arreglo sugerido (historia hidrología 048, ≤ 4 archivos):** test primero en `SessionContinuityTests`: cavar en una celda que moja el río, guardar, cargar y comparar el hash y la lámina N pasos después. Después, que la carga del agua vuelva a sincronizar el lecho: `RebuildDerived` deja pendiente que el primer `water.inputs` tras la carga emita como `ElevationEdits` las celdas cuyo lecho efectivo difiere del generado (el terreno ya sabe qué trozos, subidas y canales tiene editados), sin tocar `IWaterSolver`. Archivos: `WaterSaving.cs`, `WaterProcesses.cs` y, si hace falta exponer las celdas editadas, `TerrainGrid*.cs`. Afecta por igual a la GPU sin tocarla, porque las ediciones ya le llegan por la entrada.

### M1 — Medio (latente): un traslado repetido con otro destino tumba el paso y deja descontadas las devoluciones
- **Dónde:** `WaterProcesses.cs:72-81` (`Close` vacía las peticiones y llama a `Granted`, que descuenta del libro en `:89`) y `:324-333` (`new WaterStepInput` después); `WaterStepInput.cs:57-60` rechaza dos traslados con la misma clave (origen, sistema, solicitante) aunque `WaterRequests.Transfers()` (`:239-242`) los deja separados si cambian de destino, como su propio comentario anuncia («are rejected when the step closes them»).
- **Escenario:** un sistema (acequias o riego, cuando existan) pide en el mismo paso dos traslados de una celda a dos destinos con el mismo solicitante. En la subfase 2a, `Close` ya ha concedido las devoluciones (saldos rebajados) y vaciado las listas; el constructor lanza `ArgumentException` y el paso entero falla: no hay rechazo por petición, se pierde el paso y el libro queda descontado sin depósito. Hoy no ocurre porque nada fuera del agua llama a `WaterRequests` (`grep`: ningún llamador).
- **Arreglo sugerido (criterio en la primera historia que monte traslados, o historia corta de hidrología, ≤ 2 archivos):** validar en `WaterRequests.Transfer` (o al cerrar, antes de conceder) y rechazar solo la petición culpable con un diagnóstico, o fusionar por (origen, sistema, solicitante) sumando si el diseño lo permite; test de que un rechazo no toca los saldos.

### Menores (una línea cada uno)
- **m1** `WaterSaving.cs:150` y `WaterState.LoadFrom`: el resto por cara no se valida (|r| < 2³⁰) al cargar; un guardado corrupto se acepta y revienta después con `OverflowException` en `FaceCarry` (solver `_failed`) en vez de dar «guardado dañado».
- **m2** Coste por paso: `WaterChunkSummarizer.cs:61` clona `ChunkWater[ChunkCount]` en cada paso (≈ 1 MB a 4 km con trozos de 16; ya lo señaló la adversaria) y `:73` crea un cierre por trozo activo; `WaterSources.cs:120-135` recalcula `ArrivalsByCell` (con `SortedDictionary`) que `Apply` vuelve a calcular y, si llueve, recorre todas las celdas con LINQ; `RiverBoundary.Split` reserva un arreglo por paso. Sin medida todavía.
- **m3** `SoilBucket.cs:104` y `BucketConditions.AquiferRoom`: cada celda se limita con el hueco de todo su tramo, así que N celdas pueden percolar N veces ese hueco; `Aquifer.CloseDay` (`:88-91`) lo conserva descargando el exceso al cauce al día siguiente. Es un contrato para quien monte el suelo (032b): repartir el hueco o aceptar el atajo, por escrito.
- **m4** `SoilWater.Remainders` (fracción de lámina) y `PendingRain` son agua superficial fuera de `WaterState`: el solver mueve la lámina y deja el resto en su celda; el saldo del valle (036) y el resumen tienen que contarlos.
- **m5** `WaterChunkSummarizer.cs:53-56`: el resumen de un trozo quieto se congela; cuando infiltración y evaporación corran sobre todo el mapa (032a/b), los trozos quietos cambiarán de agua sin activarse y el planificador leerá un `MaxDepth` y un volumen viejos, y `StillCell` dejará de tener las dos copias iguales. Criterio preventivo para 032a.
- **m6** De la adversaria quedaban `TryTakeSummary` sin tope y `RequestSheet` de un paso pasado sin aviso: descartables, porque `WaterSimulation` siempre recoge cada resumen y `WaterPublication` solo pide el paso en curso.

## Recomendación sobre los menores
- **Agrupar en una historia de limpieza de hidrología (≤ 3 archivos):** m1 (validar el resto al cargar, con test de sección corrupta) y la parte barata de m2 (reutilizar el arreglo del resumen y quitar el cierre por trozo; calcular las llegadas una vez por paso).
- **Pasar como criterios a historias ya previstas:** m3 a 032b; m4 a 036; m5 a 032a.
- **Descartar:** m6 (motivo arriba). El resto de m2 (LINQ con lluvia, arreglo del río) solo si `/perf-profile` a 4 km lo señala.

## Veredicto por submódulo
| Submódulo | Historias `Hecha` afectadas | Veredicto |
|---|---|---|
| Núcleo superficial gemelo (activación, hilos, acarreo, películas, fallo) | 005, 030, 031, 040, 041, 043, 044 | CON SUGERENCIAS (m2) |
| Entradas, retiradas, devoluciones y saldo | 006, 024, 024a | CON DEFECTOS (M1, latente) |
| Cotas editadas, estado exportable, procesos, hash y guardado | 007, 008, 015, 016, 029f | CON DEFECTOS (S1; m1) |
| Asentamiento | 009, 010 | SÓLIDO |
| Datos, río, pico, bordes y tormenta | 011, 012, 013, 014 | SÓLIDO |
| Suelo y acuífero (piezas sin montar) | 017, 018, 019, 020, 021, 022, 023 | CON SUGERENCIAS (m3, m4, m5 para el montaje) |
| Estados diarios por celda | 025 | SÓLIDO |
| Solver de GPU y acceso público | 029, 029b, 029c, 029d, 029e, 042, 045 | CON DEFECTOS (S1 le afecta igual: lecho fijado al construir) |

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2 (S1 serio, M1 medio) y 6 menores con recomendación.

## Para la principal
- Registrar S1 y M1 en `hallazgos-abiertos.md` con sus historias; S1 bloquea construir sobre guardado y obras con agua (047, 033b, 034b).
- Pasar m3, m4 y m5 como criterios a 032b, 036 y 032a.
