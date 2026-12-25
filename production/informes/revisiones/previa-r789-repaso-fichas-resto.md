# Revisión previa: r789 (repaso de fichas de arreglo)

> Sesión r791 · 2026-12-25 · `main...sesion/r789-repaso-fichas-resto` (`b55df942`, 9 fichas) · solo lectura, sin `dotnet`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

## Hallazgos
**H1 (menor) · `historia-045b-umbral-del-agua-y-carga-de-muros.md`, CA-H045b-1.**
«Refactor sin cambio de comportamiento … no hay test que pueda fallar antes» no es cierto para cualquier dato. `CellExtractionQuery.cs:26-27` redondea la suma y `Stockpiles.cs:60-61` redondea cada sumando.
Escenario: un mod pone `visible_min_depth_m` = 0,0504 y `underwater_hysteresis_m` = 0,0204 (los esquemas lo admiten). La extracción usa hoy 71 mm y con la función única usaría 70 mm: con 70 mm de agua pasa de aceptar a rechazar.
Arreglo: decir que unifica el redondeo (cambia 1 mm con valores de fracción de milímetro, no con los de `data/`) y pedir antes un test con esos valores, que sí falla.

**H2 (menor) · `historia-053-contratos-de-lamina-y-carga-del-solver.md`, CA-H053-2.**
La lista de llamadores reescrita pierde uno real: `SessionWaterSettlement.cs:20` llama a `water.Simulation.Load` (la versión de `main` sí lo citaba). `SessionWater.cs:117` (`Load`) es un envoltorio del solver, no un punto que decida cuándo se carga.
Escenario: quien implemente comprueba solo la lista y no verifica la frontera de paso del asentamiento inicial antes de hacer que `Load` lance.
Arreglo: listar las tres vías de `WaterSimulation.Load`: el constructor, `WaterSaving.cs:59` y `SessionWaterSettlement.cs:20`.

## Comprobado y correcto
- **053:** líneas `:199` y `:129-148`; ni la gemela ni la GPU reinician `_step` al cargar; `RequestSheet` pide `_nextStep - 1`. La aclaración «desde la última carga» es necesaria.
- **045b:** 4 archivos, caben; `EntersAtMm` y los constructores pueden quedar igual; `WorkOrders.Saving.cs:58-64` es el sitio; los tramos no se borran; la serie tras la 050b es correcta (comparten archivo).
- **052:** 469 líneas; `Owed`, `Dispose` y los reinicios son los usos de `_sheetReads` fuera de la lámina; 2 archivos. **054:** `:133-166`.
- **032:** líneas, 6 llamadas de test en 3 archivos, `min_node_spacing_m`, 3 archivos de producción sin reclamos.
- **041:** líneas de `ValleyView.cs`, 088c `Implementada`, sin reclamos.
- **056:** 5 archivos; `Roads/` y `Geometry/` sin cambios entre `82291af3` y `af97825f`; la serie tras la 079b coincide con su ficha en `r691-079b`.
- **079 y 083:** `RoadPlanController.cs:140`; reclamos de r774 y r778 y archivos de la 074 correctos; `Skip` en `CurveNodeCrossTests.Network.cs:188`.
- **r691:** el diff no da instrucciones propias para retomarla. Lo que dice de la 079b y la 079b-3 (orden y archivos compartidos) coincide con las fichas de esa rama.
- No se ha visto contradicción con documentos aprobados. Los `[PREGUNTA]` no cuentan.
