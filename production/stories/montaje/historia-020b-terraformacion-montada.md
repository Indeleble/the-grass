# Historia 020b: La terraformación montada en la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-17)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r243-montaje-020b
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobado), reglas 4, 7 y 16
**Requisitos**: TR-terra-002, TR-terra-009, TR-terra-010
**ADR**: ADR-0029 (aprobado), D1, D3, D4 y D7; ADR-0002, ADR-0003, ADR-0012 (aprobados)
**Resumen del ADR**: la raíz registra comandos, códecs, procesos y estados de cada sistema; falla al montar si falta un códec o un estado del hash no se puede guardar.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Session/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-17, `main` en 75959549)**: los comandos, códecs y handlers de terraformación existen, igual que el guardado (022a, 022b) y los adaptadores (020a); `InitialTerrain.Outcrops` ya trae los afloramientos de la generación. Los comandos, códecs y handlers de terraformación existen; `ValidationModeExecutor` y `UnderwaterProcess` son los dos procesos. Nada de ello se construye en `src/Simulation/Session/`. Comandos, códecs y emisores se montan en `SessionCommands.cs`; handlers y estados, en `SessionStates.cs`. `TerraformingParameters` ya sale de `BaseGameContent.Load`.

## Criterios de aceptación
- [x] CA-MON020b-1: `GameSession.Build` registra con su handler y su códec los comandos de encargos, tramos, cancelación, reservas y tierra comprometida, demolición de muros y acopios; quitar un códec hace fallar `Build` nombrando el comando. **La extracción de celda no entra** (necesita `IExtractionDelivery` y un camino no la usa): se registra con minería.
- [x] CA-MON020b-2: la etapa de la fase 1 (`terraforming.validation_executor`) y el proceso de Bajo agua de la fase 2 (después del agua) están en la lista dorada con su fase y sus aristas. Un tramo terminado en el paso k cambia la altura en la fase 1 del paso k + 1, y el cambio entra en las versiones por trozo de ese mismo paso (antes de `terrain.changes`).
- [x] CA-MON020b-3: un `terraforming.confirm` con un desmonte, en un mundo montado por la raíz y sin acopios previos, termina `Finished`, con la superficie en su cota y lo excavado en un acopio automático (adaptadores de 020a, sin dobles).
- [x] CA-MON020b-4: encargos, tramos, muros (022a), acopios y volumen vivo de los afloramientos (022b) entran en el hash y en el guardado; con un encargo a medias, guardar, cargar y continuar da el mismo hash.
- [x] CA-MON020b-5: la raíz pasa a terraformación los afloramientos de la generación (013a); en un mundo creado y en uno cargado son los mismos, sin guardar la referencia de roca.
- [x] CA-MON020b-6: `SessionTerraforming` recibe el `IRoadFootprintReader` de `GameSession` por una referencia diferida, que aquí vale `AbsentRoadFootprints`; un test la sustituye por un lector de prueba sin tocar `SessionTerraforming`, que es lo que hará 019a-2.
- [x] CA-MON020b-7: `SessionTerraforming` expone a `GameSession` el `IRoadWorkOrders` de la partida, para que 019a-2 monte los handlers de caminos sin tocar `SessionTerraforming.cs`.
- [x] CA-MON020b-8: la lámina se pide por paso solo cuando hace falta. GIVEN un acopio con alguna celda en un trozo que el resumen publicado da con agua THEN, después de `water.publish`, se llama a `WaterPublication.RequestSheet()` en ese paso; GIVEN ningún acopio, o ninguno en un trozo con agua THEN no se pide fuera del cierre del día. Con una inundación sembrada a media jornada sobre un acopio, `terraforming.underwater` la ve en 2R + 1 pasos o menos; guardar y cargar entre la petición y la llegada da el mismo hash.

## Hash montado
**Lo cambia a propósito** (entran secciones y procesos nuevos): dos ejecuciones con el mismo hash nuevo y **renovar la línea base con OK del usuario** (017, D18).

## Notas de implementación
- **Aviso de terraformación 022b (2026-12-17):** hay que construir `LiveOutcrops` con la generación de la partida antes de importar; si se construye vacío o con otra, una partida con afloramientos no carga. La sección de afloramientos lista todos los de la generación y se rechaza si falta, sobra o cambia de orden alguno (decisión propia de la 022b por confirmar en su cierre).
- **Aviso de montaje 020a (2026-12-17):** `PublishedStockpileWater` lee la lámina publicada, que solo se pide al cerrar el día; montado tal cual, `terraforming.underwater` vería una inundación hasta un día tarde: la cadencia está decidida abajo y la comprueba CA-MON020b-8. Medir con SimCli `GridNearestFreeCell`, que recorre toda la rejilla por cada acopio automático nuevo. `AbsentSystems` gana `logistics`, `roads` y `soil`: la línea base pide renovarse (OK del usuario).
- **Aviso de terraformación 022a (2026-12-17):** hay que construir `new WorkOrders(WorkOrderSaveContent)`; con `new WorkOrders()` el primer guardado lanza `InvalidOperationException`. Que `WriteState` hashee enteros de carga lo resuelve terraformación 040, dependencia de esta historia: aquí no se toca.
- `[PREGUNTA: aplicada la recomendada — PublishedStockpileWater: la lámina se pide al cierre de cada paso en que haya algún acopio en un trozo con agua, desde un proceso pequeño junto al adaptador; se prefiere a «cada N pasos desde data/» porque cabe en los 5 archivos, no añade clave ni esquema y no cuesta nada en una partida sin acopios junto al agua]`.
- `[PREGUNTA: aplicada la recomendada — el mapa estático del agua sale de CA-MON020b-5: nada en terraformación lo recibe (comprobado el 2026-12-17: InitialStaticWater no tiene consumidor en src/Simulation/World/ fuera de InitialTerrain). **Hueco anotado:** recibirlo y usarlo en terraformación es una historia de terraformación aparte, sin ficha todavía]`.
- `[PREGUNTA: aplicada la recomendada — los enteros de carga en el hash de WorkOrders los resuelve terraformación 040 antes de montar la sección, para renovar la línea base una sola vez]`.
- La raíz solo conecta: si falta un códec, un `Register` o una declaración de proceso en terraformación, se para y se consulta, no se escribe aquí.
- `[PREGUNTA: aplicada la recomendada — el material con el que ValidationModeExecutor rellena es el primer sustrato de la tabla que no es roca, sin suelo, tomado del contenido; la alternativa es una clave nueva en data/world/terraforming/]`.
- Los procesos se añaden en `GameSession`, como los del agua: `SessionProcesses.cs` no se toca. Ya son 5 archivos; con uno más, se para y se consulta.

## Fuera de alcance
- Pasar a terraformación el mapa estático del agua (hueco, ver notas). Adaptadores (020a). Montar caminos (019a-1, 019a-2). Extracción de celda. Herramienta de terreno, vista previa y render. Plantas y montones en la huella (024, bloqueada).

## Archivos (5 de producción)
- src/Simulation/Session/SessionTerraforming.cs (nuevo)
- src/Simulation/Session/SessionTerraformingPorts.cs (el proceso que pide la lámina y su estado, el neutro de almacenes y el portador de lo apartado)
- src/Simulation/Session/SessionCommands.cs
- src/Simulation/Session/SessionStates.cs
- src/Simulation/Session/GameSession.cs
- tests/Simulation.Tests/Session/SessionTerraformingTests.cs (nuevo)
- Tests actualizados: GameSessionTests.cs y ProcessOrderGoldenTests.cs (listas doradas), AbsentPortsTests.cs (neutro nuevo), SessionFixture.cs y SessionSubstrateIdsTests.cs (sustratos que existen en `data/`)

## Decisiones propias
- El proceso `terraforming.sheet_requests` guarda el paso de su última petición en una sección propia, `world.terraforming.sheet_requests`: sin eso, pedir en cada paso deja al cierre del día sin su foto y `water.cell_states` lanza.
- Se monta `ClearingOfStores` (regla 5) con un neutro de almacenes (`AbsentStoragePort`, hasta logística) y un portador que traslada lo apartado con su grupo.
- El sustrato de relleno es el primero **de la lista del mapa** que no es roca. Un mapa solo de roca no monta.
- Los sustratos del mapa se resuelven contra el catálogo al montar: un ID que no esté en `data/` hace fallar `Build`.
- Emisor nuevo de comandos de sistema: `world.terraforming`.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionTerraformingTests|FullyQualifiedName~ProcessOrderGoldenTests|FullyQualifiedName~GameSessionTests.Build_ClosesTheRegistry|FullyQualifiedName~GameSessionTests.Build_RegistersTheStates"`, con firmas vacías y compilando.
- `ProcessOrderGoldenTests.Order_OfTheProcessesOfTheRoot_IsThisOne`: `Assert.Equal() Failure: Collections differ at index 1` · `Expected: "Commands: terraforming.validation_executor"` · `Actual: "Commands: terrain.changes"`.
- `SessionTerraformingTests.TheStatesOfTerraforming_AreInTheSave(world.terraforming.stockpiles)`: `Assert.Contains() Failure: Item not found in collection` · `Not found: "world.terraforming.stockpiles"`.
- Los que envían comandos: `System.ArgumentException : Command type 'ConfirmWorkOrderCommand' is not registered.`
**Verde final** (lo rellena /dev-story), sobre `1174ec8c`:
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 9.755 pasan, 0 fallan (8.274 de `Simulation.Tests` y 1.481 de `Presentation.Tests`). Build sin warnings; `dotnet format --verify-no-changes` en `Session/` y sus tests, limpio.
- `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Session"`: 14 de 14.
- `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~SimCli"`: 27 de 27 (25 min 40 s; pasadas antes de `1174ec8c`, que solo cambia cómo se traslada lo apartado al vaciar un acopio y no se ejercita sin encargos).

**Hash nuevo** (`dotnet run --project tools/SimCli -- --seed 1 --days 1 --per-system`, dos ejecuciones con el mismo resultado en todos los sistemas; sin rechazos ni violaciones de conservación):

| Punto | Antes | Ahora |
|---|---|---|
| Día 1 12:00 (paso 360) | `f0111ffd7b28c296` | `17ac4d61939fb521` |
| Día 1 24:00 (paso 1080) | — | `41bce71ebf8c6bf0` |

Secciones nuevas, iguales en los dos puntos: `outcrops` `82191be7a651077d`, `sheet_requests` `34c96acdcadb1bbb`, `stockpiles` `5c5a146fdb2e7e06`, `work_orders` `2bd8a2cc9420f1b3`. `world.terrain` (`1274227aa51cae1b`) y, a las 12:00, `water` (`2a74483e78458924`) no cambian respecto a la línea base. Ejecutadas antes de `1174ec8c` (ver arriba). Línea base sin renovar: la hace la principal. Soak sin pasar.

**Mediciones** (avisos de 020a y 040). SimCli no envía encargos ni crea acopios, así que no ejercita ninguna de las dos cosas: se midieron con una prueba temporal, sin commitear, en Debug, con la CPU compartida, 15 repeticiones por punto.
- `GridNearestFreeCell.TryFind`, rejilla real de 2000 × 2000 celdas y todo libre: 296 ms desde una esquina, 371 ms desde el centro, 243 ms desde la esquina opuesta. Es por cada acopio automático nuevo.
- Hash del mundo de la fixture (32 × 32) con N encargos de un tramo y una celda: 0,47 ms con 0, 0,95 ms con 100, 2,23 ms con 1.000, 20,75 ms con 10.000 (~2 µs por encargo).
- SimCli, 1 día con río: 55,5 min y 38,4 min de pared con otras sesiones compilando; no sirve como medida de coste.

## Dependencias
- Depende de: [terraformación 040](../terraformacion/historia-040-hash-de-encargos-con-ids-estables.md) (hash por ID de texto; va antes de montar la sección para no renovar la línea base dos veces). Implementadas: [020a](historia-020a-adaptadores-de-terraformacion.md), [terraformación 022a](../terraformacion/historia-022a-guardado-de-encargos-tramos-y-muros.md) y [terraformación 022b](../terraformacion/historia-022b-guardado-de-acopios-y-afloramientos.md). Hechas: 004, 010a y 018.
- Desbloquea: [019a-2](historia-019a-2-comandos-y-huellas-de-caminos-en-la-raiz.md), [terraformación 023](../terraformacion/historia-023-determinismo-y-soak.md).

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: los 5 de `src/Simulation/Session/` de la historia. Filtro previo: `comprobar-premisas.ps1` sin hallazgos y rápidas en verde. Misma sesión que implementó, una pasada.
1. `StoredReservationCarrier` daba por hecho que lo apartado no era de ningún grupo: vaciar un acopio con material reservado desde un compromiso lanzaba `InvalidOperationException` a mitad del paso — Consecuencia: se caía la partida — Propuesta: arreglado en `1174ec8c` (test antes, `39de6d95`).
2. La lámina solo se pide mientras el resumen da agua en el trozo de un acopio, y no a menos de R pasos de un cierre de día — Consecuencia: un acopio mojado sigue `IsWet` hasta el cierre del día si el trozo se seca del todo; un desmonte inundado sin acopios cerca se ve en el cierre; una inundación junto al cierre tarda más de 2R + 1 — Propuesta: deuda (disparador: historia de Bajo agua con trabajo de colonos).
3. Nadie llama a `LiveOutcrops.Cut`: ningún handler de terraformación recibe los afloramientos — Consecuencia: cortar la roca de un afloramiento no baja su volumen vivo — Propuesta: deuda (disparador: historia de terraformación que conecte el corte, o minería).
4. `GridNearestFreeCell` recorre los 4 millones de celdas — Consecuencia: 240–370 ms dentro del paso por cada acopio automático nuevo, un tirón visible en el primer desmonte jugable — Propuesta: deuda (disparador: índice espacial de ADR-0015 o la herramienta de terreno).
5. El hash de `WorkOrders` crece ~2 µs por encargo, también con los terminados — Consecuencia: ~20 ms por hash con 10.000 encargos — Propuesta: deuda (disparador: soak con encargos, terraformación 023).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash cambia a propósito: renovar la línea base con OK del usuario.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-17 (cierre en lote) · **Evidencias**: 2026-12-17-bateria-b.md (commit 847f69fc), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-17 (bateria-b PASS). Decisiones propias confirmadas por el usuario: CA-3 de 019p fija las tres tablas de caminos; claves nuevas en data/ sin subir schema_version.
