# Historia 014: Evaluador del plano de acequias (misma resolución y solera que el manejador)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), filas OH2 y OH9; extensión de trazado, reglas 27, 29 y 32
> **Estado**: Implementada
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1189-evaluador
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (r1189: implementada)

## Contexto
**Origen**: la herramienta tiene que decir, antes de confirmar, si el trazo se puede construir y por qué no, con **la misma función** que el manejador (ADR-0020, pautas). Evalúa sobre la captura del mundo, como el plano de caminos y el de terreno (087), fuera del hilo de la simulación.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 27 (un comando por plano, cuatro estados de validez), 29 (datos de hoy, sin predicciones: nada de «el agua no entrará») y 32 (radio mínimo «ajustado», solera, sentido); `agua/obras-hidraulicas` (aprobada), reglas 3 y 10.
**Pruebas**: CA-05, CA-07 y CA-42 en el plano (la misma causa que daría el manejador); CA-28 solo el dato del perfil (la vista es de la 016).
**Requisitos**: TR-trazado-009, TR-trazado-012.
**ADR**: ADR-0020 (aprobado), D2 y pautas; ADR-0016 (aprobado), D3 y D5; ADR-0017 (aprobado), dibujo del plano; ADR-0010 y ADR-0011 (aprobados), captura y evaluación fuera del hilo.
**Ensamblados**: Simulation (Preview) · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cda6f72d`)
- `CaptureTerrainReader.TryGetChannel` y `Channels` lanzan `NotSupportedException` («la captura no lo tiene», `src/Simulation/Preview/CaptureTerrainReader.cs:13`, `:35`, `:37`); `WorldCapture` ya captura el bloqueo de columna (`WorldCapture.cs:71`).
- `RoadPlanEvaluator` (`src/Simulation/Roads/RoadPlanEvaluator.cs`) es el modelo de evaluador por partes con clases y motivos.

## Criterios de aceptación
- [x] La captura guarda qué caras tienen fila de canal (y su ancho, para dibujar), y `CaptureTerrainReader.TryGetChannel` la da; guarda además el alzado de los obstáculos y `CaptureTerrainReader.Effective` lo da, porque `DitchFaceUse` lo lee para ver los muros (test antes: hoy lanza). Lo demás sigue lanzando. Test antes (aserción que falla: `TryGetChannel` sobre una cara con canal en la captura lanza `NotSupportedException`). — `DitchPlanEvaluatorTests.Capture_AFaceWithACanal_…`, `…Capture_AFinishedWall_…`; `CaptureReadersTests.Readers_OfferNoWater_…`
- [x] `DitchPlanEvaluator`: para cada trazo del plano, resuelve con `GridResolve.ResolveChannel` y `DitchFaceUse` (005) sobre la captura, calcula la solera con `DitchBed` (003) y devuelve la clase (Construible / No construible) con todos los motivos y la parte del trazo a la que se refieren (la cara o el tramo); un arco bajo el radio mínimo se devuelve **ajustado** al radio, no rechazado (regla 32), y el ajuste usa el mismo `CurveLimits` que caminos con `min_ditch_curve_radius_m`. El evaluador da el **mismo motivo** que el manejador también para edificio, encargo sin terminar (`ditch_face_under_works`) y muro (`ditch_face_in_wall`); los encargos los da `CaptureWorkOrderSites`. — `…Evaluate_WhatCannotBeDug_…`, `…ABuildingOnACell…`, `…AnArcUnderTheRadius_…`, `…WidthAndDepthOutOfRange…`, `…TooDeep_NamesTheFirstFace…`
- [x] El comando que arma el plano confirmado lleva el trazo ya ajustado y la lista de caras resuelta; el manejador de la 005 lo acepta (test de ida: evaluar → comando → manejar, sobre el mismo mundo, sin rechazo). — `…Evaluate_ABuildableTrace_GivesTheCommandTheHandlerAccepts`
- [x] Mismo motivo en el plano y en el manejador para: cara con canal (también la del propio trazo), celda con camino, fuera del mapa, demasiado honda (test por motivo). — `…Evaluate_WhatCannotBeDug_…`, `…ARoadPlannedAndNotStarted…`, `…ASecondTraceOverAFace…`, `…PassesAFaceTwice…`
- [x] Cada trazo del plano lleva ancho, hondo, toma, pendiente y bocas; el evaluador los pasa a la solera y al comando (versión 2 de la 040), y da los mismos motivos que el manejador para ancho, hondo y toma fuera de rango y para una boca sin hueco. Aquí las bocas llegan dadas: encontrarlas, recortar y partir es de la [041](historia-041-recortar-en-la-boca-y-partir-al-cruzar.md). — `…Evaluate_WhatCannotBeDug_…`, `…AMouthWithAHollow_…`
- [x] Datos de hoy: el perfil de solera (cota del terreno y solera por cara, en orden de trazo) se da como dato; ningún motivo ni aviso depende del agua (regla 29). — `…Evaluate_GivesTheGroundAndTheBedOfEachFaceInTraceOrder`

## Archivos
Producción: 6 (la ficha preveía 4).
- src/Simulation/Preview/WorldCapture.cs
- src/Simulation/Preview/CaptureTerrainReader.cs
- src/Simulation/Preview/DitchPlanEvaluator.cs (nuevo) `[PREGUNTA: aplicada la recomendada: en `Preview`, junto a la captura, como los demás evaluadores que leen la captura; alternativa: `HydraulicWorks/`]`
- src/Presentation/Tools/CaptureBuilder.cs (es quien construye `WorldCapture`, `CaptureBuilder.cs:109`; confirmado con Grep)
- src/Simulation/HydraulicWorks/BuildDitchHandler.cs (las comprobaciones pasan a `DitchSurvey`, común al manejador y al plano)
- src/Simulation/HydraulicWorks/DitchFaceUse.cs (admite los caminos leídos de una captura)
Tests: `tests/Simulation.Tests/Preview/` (nuevos y los de `CaptureReadersTests.cs:265`, que hoy esperan la excepción y cambian).

## Fuera de alcance
- Imán y guías (regla 30), trazo libre suavizado, invertir sentido, fijar soleras que no sean la toma, empalme como rama: después de lo jugable mínimo `[PREGUNTA: aplicada la recomendada: lo jugable mínimo traza con puntos en recto y en curva, como el primer caminos]`.
- Tierra excavada en el resumen (ver la 005).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cuatro.

## Qué cambia en el hash, la huella y el soak
Nada (la captura y el evaluador están fuera del hash).

## Dependencias
- Depende de: 040 (y, ya hechas, 003 y 005).
- Desbloquea: 041.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (solo firmas):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Preview.DitchPlanEvaluatorTests|…CaptureReadersTests"`
- `Capture_AFaceWithACanal_IsReadAsTheStateReadsIt`: `System.NotSupportedException : The capture does not hold it…`
- `Evaluate_*`: `System.NotImplementedException`
- `CaptureBuilderTests.Build_WithDitchesPublished_…` (Presentation.Tests): 1 con error, 25 superados.
- `Evaluate_UnderAFootbridge_IsBuildable` se escribió después de la implementación (cobertura, sin rojo previo).
**Verde final**:
- `dotnet build` sin avisos; `dotnet format --verify-no-changes` limpio.
- Rápidas (`TheGrass.sln`, `Category!=Slow`): Presentation 3810 superadas; Simulation 12079, con 2 fallos que corrigió
  `ac103d951`; repetidas `Preview`, `HydraulicWorks` y `StraightStrokeLimits`: 241 superadas. No hay lentas en `Preview`
  ni `HydraulicWorks`.
- SimCli `--seed 1 --days 1` (Release, 8 hilos): día 1 12:00 `53c88b320adbd892`, sin cambios.
- `comprobar-deuda.ps1`: sin deuda abierta en los archivos.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada: un `ditches.build` por trazo (historia 005); la regla 27 de trazado pide un solo
  comando por plano.] Los trazos se evalúan en orden y las caras de uno construible cuentan como ocupadas para los
  siguientes.
- [PREGUNTA: aplicada la recomendada: el arco ajustado conserva el giro y crece, como en caminos; lo que le sigue se
  desplaza con su final.]
- [PREGUNTA: aplicada la recomendada: la captura dice que una cara con canal no es toma ni tiene compuerta, porque
  `PublishedDitches` no lo publica; ninguna regla del plano lo lee.]
- [PREGUNTA: aplicada la recomendada: en la captura, el camino de tierra es la huella de sus encargos más la franja de
  cada tramo vivo que no sea pasarela.]
- El manejador rechaza por el mismo motivo que antes (el primero); el plano da todos los que puede calcular.
- Un canal que no cabe en el registro de la GPU da `ditch_refused_by_the_ground` también en el plano.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 016.)
- [ ] /revisar-codigo aprobado.
