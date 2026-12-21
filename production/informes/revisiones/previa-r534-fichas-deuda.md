# Revisión previa: sesion/r534-fichas-deuda

> Revisor: r537-previa-fichas-deuda (solo lectura, Opus) · Fecha: 2026-12-21
> Diff: `main...sesion/r534-fichas-deuda` (7467c6a6, 4 fichas `Lista`) e informe de la sesión (`informe-r534.md`)
> Paso 1 (sin modelo): sin código, así que no hay premisas ni batería. `validar-docs.ps1` en la rama: 0 errores, 0 avisos. `comprobar-epicas.ps1`: avisa de que faltan las filas de bucle-y-hash 029 y 030 y de textos 026 (las añade la principal) y de herramientas 070 (ajeno a la rama); **no avisa de guardado-y-carga 018** (ver F-1).

## Pruebas de cierre, comprobadas contra `main` (9743709b)
| Deuda | ¿Se cierra? | Comprobación |
|---|---|---|
| TD-171 | **NO** | S1 |
| TD-204 | sí | `ReadOnlyReadersTests.cs:28-31` y `:56-63` cubren los mutadores y el cast (caminos 004) |
| TD-303 | sí | solo hay dos llamadas a `PathFootprint.Cells`: `RoadPlanSurface.cs:49` (un rectángulo por cuerda, `:81-99`) y `TerrainFollowingProfile.cs:415` (contornos por pieza). La cita `:81-89` es de `Rectangles`, no de la llamada |
| TD-465 | reescribir, **con otro disparador** | M1 |
| TD-466 | sí | `BuildRoadCommands.cs:76-84` (modos y rangos), `BuildRoadHandler.cs:24-27` (tipo); `MoveNode` copia `old.TypeId` y los modos (`EditRoadHandlers.cs:83-85`); la carga valida aparte (`RoadNetwork.Saving.cs:111-114`) |
| TD-501 | sí | `FootbridgePlan.cs:386-393`: `TallestPierOf` mide solo en `PiersOf`; `GapsUnder` no se usa para la altura |
| TD-370 | sí, con nota | `WorldLoader.cs:50-54` devuelve `MissingContent`. La lista solo llega hasta la sección que lanza, porque las siguientes no se leen. La consecuencia del registro («dañado») ya no se da. Anotar la lista parcial al cerrarla |
| TD-311 | sí | `SimulationWorld.cs:35-38` añade el diferido; su único creador es `GameSession.cs:140-141`, con el mismo `time` |
| TD-458 | sí | `CancelWorkOrderHandler.cs:68-74` abandona los tramos sin terminar; `Closing→Cancelled` exige todos los tramos terminados o cancelados (`WorkOrders.cs:482-483`) |
| TD-460 | sí | los tres `Create` de terraformación pasan la huella (`ConfirmWorkOrderHandler.cs:23-24`, `DemolishWallHandler.cs:19`, `RoadWorkOrders.cs:147`). `footprint = default` sigue en `WorkOrders.cs:95`: hacerla obligatoria es S y la principal puede pagarla, pero el escenario no se da hoy |
| TD-201 | sí | `TextBootstrap.cs:67` y `:120-127` convierten `LocaleNotice` en `ModTextIssue` |

## Hallazgos
**S1 (serio) · TD-171 no se puede cerrar** (informe, fila TD-171). Que `StrokeFitting` no tenga llamadas (`StrokeFitting.cs:37`) solo significa que el trazo libre aún no está cableado; el escenario no ha desaparecido. El modo libre está en la especificación aprobada (`herramientas-de-trazado/especificacion.md:56`, `:78`, `:119`, `:579`, `:681`; ADR-0016 D3), y `StrokeFitting` es su implementación (geometria-compartida 006). En cuanto se cablee, el coste de rehacer el trazo entero en cada llamada (17 ms con temblor) vuelve tal cual, y sin ninguna deuda que lo avise. Arreglo: dejarla abierta en «Espera», con el disparador «primera llamada a `StrokeFitting` desde la herramienta (modo libre)» y sus mismos archivos.

**M1 (medio) · TD-465: el disparador propuesto no se cumplirá nunca y el escenario se da hoy** (informe, fila TD-465 y «Para la principal»). La historia caminos 032 (`Lista`, CA-H032-2) quita `RemoveSection` (`RoadNetwork.cs:254`), así que «primera llamada a `RemoveSection`» no llega a ocurrir. Además, las filas muertas ya se acumulan hoy: mover un nodo crea uno nuevo y retira los tramos (`EditRoadHandlers.cs:77-86`) y partir deja el tramo en `Split` (`RoadNetwork.cs:243`). El nodo viejo y las filas finales se quedan en el estado, en el hash y en el guardado (`RoadNetwork.cs:268-275`), aunque ninguna lectura los alcance (`IRoadNetworkReader.cs:13-24`). Arreglo: el registro dice «se da, sin efecto visible», el disparador es uno que llegue (por ejemplo, la medida de tamaño del guardado de la 015 o un soak largo con ediciones) y los archivos son exactos (`src/Simulation/Roads/RoadNetwork.cs`, `EditRoadHandlers.cs`), no la carpeta (regla 4 de «Deuda técnica»).

**m1 (menor) · 018, CA-H018-2:** «`Write` rechaza los mismos valores (CA-H018-1 cubre la simetría)» no tiene test, porque CA-H018-1 solo prueba `ChunkSideCells` (`SaveHeaderCodec.cs:43-58` no valida nada). Arreglo: un caso de `Write` por campo (`Step`, `MapSideCells`, `WorldStepSeconds`) en CA-1, o quitar la frase.

**m2 (menor) · 029, CA-H029-1/2:** el comprobador monta partidas reales con `SessionCreation`, con río y sin río. Las pruebas de sesión de ese tipo son lentas y llevan `Slow` (`SessionCreationTests.cs`, `SessionWaterCreationTests.cs`), y la regla de pruebas lentas pide la etiqueta desde que el test se escribe. Arreglo: anotar `[Trait("Category", "Slow")]` en la ficha.

**m3 (menor) · 030, Archivos:** «a recontar, estimados 3 de 5» contradice la práctica 1 («Lista = archivos contados»). Recontado contra `main`: `SimulationWorld.cs` (reloj, `:116-150`; `SavedCalendar`, `:106-112`), `SessionStates.cs` (`Build` ya tiene `game.Request`, `:55-83`; el registro `SessionWorldStates` está en `:39`; `Hashed` en `:85-86`), `SessionLoad.cs` (`ClockRefusal`, `:84-104`) y, si la semilla es un estado propio, 1 archivo nuevo: de 3 a 4. No hace falta tocar `GameSession.cs`. Arreglo: escribir esa lista contada.

**m4 (menor) · 026, CA-H026-3:** quitar `Discarded` rompe también `MalformedEnglishPatternTests.cs:49`, que la ficha no nombra (solo `EntryValidatorTests` y `TextCatalogueFallbackTests`). Arreglo: añadirlo a los tests que se adaptan.

## Fuera de la rama (para la principal; no cuentan como abiertos)
- **F-1:** `tools/comprobar-epicas.ps1:61-64` da por aplazada cualquier ficha cuyo número aparezca en `muros-editables.md` o `pasarelas.md`, sea cual sea su épica. `pasarelas.md:19` (`| 018 |`) tapa guardado-y-carga 018. La principal debe añadir esa fila a mano, y conviene filtrar por la épica de origen. Va a `hallazgos-abiertos.md`.

## Por ficha (lo que está bien)
- **Premisas reales, comprobadas en `main`:** 018 (`SaveHeaderCodec.cs:173-176`, `CanonicalReader.cs:13` privado, `StateSectionSet.cs:70`); 029 (`GameSession.cs:133-142`; ningún test compara los `IHashableState` con lo hasheado); 030 (`SimulationWorld.cs:122-128` sin `WorldStepSeconds`; semilla solo en `KeyedRandom`, `GameSession.cs:71`); 026 (`EntryValidator.cs:285-301` descarta por entrada; `discarded` sin llamadas en producción).
- **Archivos de producción:** ≤ 5 en las cuatro; ninguna toca `GameSession.cs` (r323). La 015 no toca los archivos de la 018 (`tools/SimCli/*`).
- **Orden y fallos iniciales:** 029 antes que 030; la 030 pide el OK del usuario para el hash nuevo y para la línea base. Los fallos iniciales se anotan con aserción.
- **Formato:** faltan `## Casos de prueba` y `## Evidencias`, igual que en otras 10 fichas `Lista` de deuda recientes (caminos 032, ciclo-de-vida 030-032…), y la `Definición de hecho` lleva matices. No lo cuento como hallazgo: `/dev-story` añade las Evidencias.

## Repaso (2026-12-21, commit `fa1449a5` de `sesion/r534-fichas-deuda`; solo lo cambiado)
- **m1 cerrado.** CA-H018-1 pide ahora que `Write` rechace los cuatro campos (`ChunkSideCells`, `Step`, `MapSideCells`, `WorldStepSeconds`), uno por caso, con `ArgumentException`, el nombre del campo en el mensaje y el flujo vacío. Se puede comprobar (`Assert.Throws` con el mensaje y la longitud del flujo) y cabe en `SaveHeaderCodec.cs`, que ya está contado: `Write` (`:43-58`) no valida hoy y es donde se valida. CA-H018-2 escribe a mano la cabecera mala, y eso se puede hacer: `SaveHeaderTests.cs:78` y `:217` ya rehacen el hash del marco con `XxHash64` (público). No hacen falta más archivos.
- **m2 cerrado.** La 029 lleva `[Trait("Category", "Slow")]` desde que se escribe, con su filtro, y deja el caso del tipo de ejemplo en una clase rápida.
- **m3 cerrado.** La 030 tiene la lista contada (3 de 5, o 4 con un estado propio para la semilla), con las mismas líneas que recontó esta previa, y sin `GameSession.cs`.
- **m4 cerrado.** La 026 nombra `MalformedEnglishPatternTests.cs` en CA-H026-3 y en Tests.
- **S1 y M1:** van al registro de deuda (`deuda-tecnica.md`), que está fuera de la rama. La principal los aplica al integrar (TD-171 sigue en «Espera» con el disparador del modo libre; TD-465 pasa a «se da, sin efecto visible», con otro disparador y los archivos exactos). Aquí cuentan como cerrados: la rama no tiene nada más que corregir.
- Sin hallazgos nuevos.

Veredicto: APROBADA
Hallazgos abiertos: 0
