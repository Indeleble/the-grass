# Revisión independiente retroactiva de caminos (desde la 003)

> **Estado**: borrador
> **Fecha**: 2026-12-19
> **Sesión**: r357-revision-caminos (solo lectura, Opus)
> **Alcance**: `src/Simulation/Roads/*`, `src/Simulation/Routing/*`, `tests/Simulation.Tests/Roads/*`, `data/logistics/roads/*`, contra `docs/10-sistemas/logistica/caminos/especificacion.md` y la regla 3 de `interfaz/herramientas-de-trazado`. Historias `Hecha` 003-028 (sin la 021b, ya revisada; sin 001-002, en `codigo-caminos-001-002-2026-12-12.md`).

**Veredicto: CON DEFECTOS.** 0 serios, 2 medios, 11 menores.

## Paso 1: filtro sin modelo
- `tools/comprobar-premisas.ps1 -Ruta src/Simulation/Roads` y `-Ruta src/Simulation/Routing`: sin hallazgos (ni Godot, ni `DateTime.Now`, ni `Random` sin semilla, ni `GetHashCode`).
- Batería: último registro `production/informes/baterias/2026-12-19-bateria-b.md` (cc04f63f, PASS, 9474 + 1878). No compilé ni pasé tests: hay dos sesiones compilando.

## Ya registrado (no se repite)
- r343-a: `RoadPlanEvaluator.cs:111-112` da la clase más alta (`Adjusted` tapa el aviso) → herramientas 037.
- Pilares de una pasarela de la red recalculados con `RoadsBefore` (`FootbridgePlan.cs:303-308`) → pasarelas 029c. `Before`/`After` de 0,1 mm en 0,1 mm → 029f. Sin `RoadFootbridgeRules` ni `IRoadObstacleReader` en producción → 029d. Sin fuente real de la rejilla → 029e / TD-498.
- TD-465 (nodos huérfanos), TD-469, TD-481, TD-493, TD-494, TD-499, TD-500, TD-501 y TD-502 siguen como están; ver m1 sobre a qué historia apuntan.

## Medios

### M1. Una T o una X sobre un tramo En reemplazo se pierde al terminar la obra nueva
- **Dónde**: `RoadPlanEvaluator.cs:240-246` (`CutsOfUnfinishedRoads` solo rechaza ConfirmedNotStarted, UnderConstruction y Blocked); `RoadNetwork.cs:230-252` (`Split` copia a las partes el estado y el sustituto); `RoadNetwork.cs:197-209` (`EndReplacementsBy` pasa a Replaced todo lo que espera a ese sustituto).
- **Escenario (verificado leyendo el código)**: camino A–B construido. Mover B a B' (`roads.move_node`) deja A–B En reemplazo, con W (A–B') como sustituto. El jugador traza un camino C que cruza A–B por la mitad. El evaluador lo da por construible: `SectionsNear` incluye A–B porque no es final, `Crossings` pone un nodo `OnSection` y no hay razón que lo prohíba. `BuildRoadHandler.SplitRoads` parte A–B en dos partes, En reemplazo y con sustituto W, unidas a C por un nodo N. Cuando W se construye, las dos partes pasan a Replaced: C acaba en N sin nada más, la unión que el jugador confirmó desaparece sin aviso y A queda sin paso a C.
- **Arreglo sugerido**: rechazarlo como D78 (la T solo sobre lo terminado y estable), con `unfinished_road` o un código propio. `[PREGUNTA: aplicada la recomendada]` rechazar, frente a pasar la unión a W, que obligaría a rehacer el plano de W.
- **Historia**: caminos 030, «Unión sobre un tramo en reemplazo». Archivos: `RoadPlanEvaluator.cs` (y `RoadPlanReasons.cs` si el código es propio), con un test en `BuildRoadTests.cs`. Afecta a las `Hecha` 004, 010b-3 y 011.

### M2. Dividir un tramo que sigue el terreno pone el nodo nuevo a una cota lineal, fuera del perfil
- **Dónde**: `EditRoadHandlers.cs:262` y `:280-293` (`SplitSectionHandler.HeightAt` interpola entre las cotas de los dos nodos sea cual sea `ProfileMode`). La construcción ya usa la cota del perfil (`RoadTerraformingRequest.cs:92-93`, vía `RoadPlanElevation.ImposedByTheNetwork`, `TerrainFollowingProfile.cs:427-447`); Dividir no. Es TD-480, que ya no está en la topología sino aquí.
- **Escenario**: un tramo de 40 m en «seguir el terreno» cruza un lomo de 3 m y sus extremos están a la misma cota. Dividirlo en la cresta crea un nodo 3 m por debajo del suelo. El perfil de las dos partes queda clavado a esa cota (`Pin`). Cualquier camino nuevo que se una a ese nodo toma su cota (`ExistingNode` → `HeightTenthMm`, `TerrainFollowingProfile.cs:424-431`) y sale `terrain_adjustment`, o un encargo que excava 3 m.
- **Test que consagra el defecto**: `EditRoadTests.cs:374-382` (`SplitSection_TheNodeTakesTheHeightOfTheSectionThere`) exige la cota lineal (Ground + 1000) sobre un tramo `FollowTerrain` (`Draft`, `EditRoadTests.cs:771`). Hay que reescribirlo: en «seguir el terreno», la cota del perfil; en rasante fija, la lineal.
- **Historia**: caminos 031, «Dividir con la cota del perfil». Archivos: `EditRoadHandlers.cs`, y `TerrainFollowingProfile.cs` si hay que exponer `ImposedByTheNetwork`. Afecta a la `Hecha` 011.

## Menores (una línea cada uno)
- **m1** Deuda colgada de historias cerradas o partidas: TD-465 y TD-496 apuntan a la 011 (`Hecha`, sin resolver: no hay `RemoveNode` y `RoadNetwork.Split` sigue sin pasar el encargo, aunque hoy solo se parte lo Construido o Cortado). TD-466, TD-477 y TD-480 apuntan a la 010 (`Partida`). TD-468 ya está resuelta por `PlanCrossings` (`RoadPlanTopology.cs:263-280`) y sigue Abierta.
- **m2** `RoadWorkProcess` recorre en cada paso todos los tramos, también los finales, que nunca se borran, y `SectionIds` copia el arreglo cada vez (`RoadWorkProcess.cs:18-23`, `RoadNetwork.cs:56`): el coste y la memoria reservada por paso crecen con el historial de ediciones.
- **m3** `RoadFootprints.At(cell)` recorre todos los tramos vivos y, por cada uno que toca la celda, construye su franja y sus niveles (`Describe`), aunque `ClosingSurroundings.IsRoad` solo mire `Count > 0` (`RoadFootprints.cs:23-28`, `ClosingSurroundings.cs:21`). Se llama celda a celda en el cierre.
- **m4** `SiteWaterState.ChangedThisStep` dice «ascending», pero junta las celdas reabiertas (en orden) y las bloqueadas (en el orden del puerto): `[50, 10]` es posible (`SiteWaterState.cs:242-244`, `SiteWaterProcess.cs:347-358`). Hoy no lo lee nadie.
- **m5** La carga de la red no comprueba que `replacement` exista ni que solo lo tenga un tramo En reemplazo, ni que `IsCut` vaya solo con En reemplazo o Desmantelando (`RoadNetwork.Saving.cs:111-128`). Un guardado corrupto falla más tarde, en `End` o `Cancel`, con `InvalidOperationException`.
- **m6** `RoadNetwork.RemoveSection` (`RoadNetwork.cs:254-265`) no tiene llamadas en producción. Compacta la tabla y deja los `_replacements` de otros tramos apuntando a un id borrado.
- **m7** Mover un nodo de una pasarela terminada la sustituye como si fuera un camino (`EditRoadHandlers.cs:106-108` y `180-186`): sin desmantelamiento, sin recuperar la madera, y la nueva no pide obra (`:193-199`), así que queda Construida en el paso siguiente. Choca con `CanEnd` (`:385-390`), que sí lo prohíbe. Latente: hoy no hay pasarelas en partida (029d).
- **m8** `SplitSectionHandler.CanCutAt` solo mide la separación con los dos nodos del propio tramo (`EditRoadHandlers.cs:296-305`). Un nodo de otro camino que pasa a 1,6 m del eje (franjas de 1,5 m sin tocarse) queda a menos de `separacion_nodos_min_m` del nodo nuevo (regla 1).
- **m9** El extremo de una pasarela con límite (`TakeEnd`, `FixedGradeProfile.cs:131-138`) sobrescribe la cota de un nodo nuevo que comparte con otro tramo del plano ya resuelto. El `adjusted_height` que ese tramo ya anotó (`:168-176`) queda con la cota vieja. Latente.
- **m10** `MoveNodeHandler.PlanOf` conserva las flechas de los arcos al mover un extremo (`EditRoadHandlers.cs:117-127`): acercar el nodo cierra la curva y sale `min_radius` No construible (`RoadPlanLimits.cs:102-110`), mientras que la regla 2 dice que la herramienta la abre (Ajustada en la regla 3). Hay que confirmar si la herramienta reajusta el trazo antes de mandar el comando.
- **m11** `ConnectivitySectors.ForEachCell` recibe una lambda que captura el sector: reserva un cierre por llamada en `Relabel` y `Relink` (`ConnectivitySectors.cs:271-310`, `350-361`).

## Lo que cuadra (comprobado)
- **Determinismo**: los diccionarios y conjuntos solo se consultan. Los cortes se ordenan por id y luego a lo largo del eje (`BuildRoadHandler.cs:133-152`). El orden de las paradas interiores es total (`RoadPlanTopology.cs:141-146`). El cruce entre tramos del plano es canónico (`SameFromEitherSide`). Desgaste y barro se exportan ordenados y rechazan al cargar lo desordenado.
- **Hash y guardado de la red**: se escriben todos los campos del borrador, el estado, el encargo y el sustituto; la carga valida antes de escribir y `RebuildDerived` rehace ejes, índice y dueños.
- **Aritmética**: exacta en enteros con `Int128` donde hace falta: cruces, perfil, pilares, coste del paso y lentitud.
- **Casos degenerados**: `Stroke` rechaza puntos repetidos y trazos de un solo punto, y un anillo de dos nodos da `min_ring`.
- **Rejilla y zonas**: la actualización por 3×3 cubre los pasos diagonales; la unión por sectores y la tierra firme son deterministas.
- **Evaluador frente a la regla 3**: junta y rasante fija con el segundo nodo libre dan Ajustada. Pendiente en «seguir el terreno», separación, anillo, solape, `ajuste_terreno`, talud y pilares dan No construible. «Intransitable ahora» es nota (r343-b). Única desviación: m10.

## Recomendación para los menores
- **Agrupar en caminos 032, «Limpieza de la red»** (3 archivos: `RoadNetwork.Saving.cs`, `RoadNetwork.cs`, `EditRoadHandlers.cs`): m5, m6 (quitar el método o arreglarlo) y m8.
- **Criterio en historias ya previstas**: m4 en 029e (orden de la lista al tener consumidor); m7 y m9 en 010d (pasarela al construir y editar).
- **Medir antes de tocar**: m2 y m3 con el disparador de TD-463 y TD-469 (primer `/perf-profile` con red y cierres), como H5 de terraformación.
- **Para la principal**: m1 es contabilidad del registro de deuda (reapuntar TD-465, 466, 477, 480 y 496; cerrar TD-468). m10 es una decisión: confirmar con la herramienta si mover un nodo reajusta la curva.
- **Descartar**: m11. Es una reserva pequeña, solo en los pasos con cambios, y ningún criterio promete «sin reservas» ahí.

## Veredicto por submódulo
| Submódulo | Archivos | Veredicto | Historias `Hecha` afectadas |
|---|---|---|---|
| Red como estado, guardado y publicación | `RoadNetwork*.cs`, `RoadNetworkPublisher.cs` | CON SUGERENCIAS (m5, m6) | 003, 021a |
| Topología y evaluador del plano | `RoadPlanTopology.cs`, `RoadPlanEvaluator.cs`, `RoadPlanJunctions.cs`, `RoadPlanLimits.cs` | CON DEFECTOS (M1; m10) | 004, 005, 008, 010b-1 |
| Alzado | `TerrainFollowingProfile.cs`, `FixedGradeProfile.cs` | CON SUGERENCIAS (m9) | 006, 007, 027, 028 |
| Edición | `EditRoadHandlers.cs` | CON DEFECTOS (M2; m7, m8) | 011 |
| Construir, cancelar y obra | `BuildRoadHandler.cs`, `CancelRoadHandler.cs`, `RoadWork*.cs`, `RoadFootprints.cs`, `RoadTerraformingRequest.cs` | CON SUGERENCIAS (M1 entra por aquí; m2, m3) | 009, 010a, 010b-2, 010b-3, 010c |
| Desplazamiento y paso | `SurfaceSlowness.cs`, `StepPassability.cs`, `Routing/*` | SÓLIDO | 012, 013, 025, 026 |
| Uso, barro y agua del sitio | `WearLayer.cs`, `MudState.cs`, `RoadInfiltration.cs`, `SiteWater*.cs` | CON SUGERENCIAS (m4) | 014, 015, 023 |
| Rejilla y conectividad | `RouteGrid*.cs`, `Passability.cs`, `Connectivity*.cs` | SÓLIDO (m11, descartable) | 016, 019 |
| Pasarela | `Footbridge*.cs` | CON SUGERENCIAS (029c, 029d y 029f ya abiertas; m7, m9) | 017, 024a, 024b, 024c |

## No revisado
- No he ejecutado nada (ni build, ni tests, ni SimCli).
- Leído por encima: `RoadPlanJunctions.cs` (solo colecciones y bucles), `RoadPlanRamps.cs`, `RoadPlanSurface.cs`, `RoadWorkCost.cs`, códecs y `RoadParameters.cs`.
- De `data/` solo he comprobado el esquema del barro.
- Tests: solo he muestreado `EditRoadTests.cs`.
