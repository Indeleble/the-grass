# Historia 019: Un publicador defectuoso da error en vez de publicar mal

> **Épica**: publicacion-a-la-vista · **Estado**: Hecha (2026-12-26) · **Capa**: Base · **Tipo**: Lógica · **Estimación**: M
> **Origen**: tanda A19 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-334, TD-335, TD-338, TD-363, TD-364, TD-367.
> **Especificación**: `docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md` (aprobada) · **ADR**: ADR-0010 D1 a D5 (aprobado)
> **Hash**: no cambia. Nada visible.

## Defectos comprobados en el código
- `StepPublication.cs:201-212`: las filas se agrupan solo por tipo; dos publicadores se mezclan.
- `PublisherRegistry.cs:39-60`: no valida `PublisherId`.
- `StepPublication.cs:120-131`: `Share` usa el tipo declarado; `Shared<Concreto>()` lee vacío.
- `PublisherRegistry.cs:131-144`: nada comprueba que la publicación completa traiga los trozos.
- `StepPublication.cs:140-145`: dos colonos con el mismo ID no se rechazan.

## Criterios de aceptación
- [x] CA-H019-1: dos publicadores que escriben filas de estado del mismo tipo en una publicación dan `InvalidOperationException` con los dos IDs. Hoy falla: se juntan. Los eventos sí pueden juntarse. — `TwoPublishersWithRowsOfTheSameType_AreRejectedNamingBoth`, `TwoPublishersWithEventsOfTheSameType_AreRead`
- [x] CA-H019-2: registrar un ID nulo, vacío o en blanco lanza. Hoy falla: se registra. — `APublisherWithoutAnId_IsNotRegistered`
- [x] CA-H019-3: compartir por `SharedSnapshot` un objeto de un tipo derivado lanza. Hoy falla: no lanza. Las capas diarias se siguen compartiendo como `LayerSnapshot` (`LayerSnapshots.cs:72`). — `ASnapshotSharedAsItsBaseType_IsRejectedNamingItsOwn`
- [x] CA-H019-4: si un trozo (capa e índice) que un paso publicó no aparece en la publicación completa, se lanza diciendo capa y trozo. Hoy falla: sale incompleta. Los trozos de región de herramienta no cuentan. — `AChunkOfAStepMissingFromTheFullSnapshot_IsRejectedNamingItsLayerAndIndex` (de uno en uno y por lotes), `AChunkOfTheToolRegion_IsNotMissedInTheFullSnapshot`
- [x] CA-H019-5: dos marcos con el mismo `SettlerId` lanzan al sellar. Hoy falla: se publican. — `TwoFramesOfTheSameSettler_AreRejectedNamingIt`
- [x] CA-H019-6: la partida base publica como hoy (incluidos los tests de mismo hash con y sin publicación). — `PublicationHashTests` y las pruebas de `Session`
- [x] CA-H019-7 (TD-367): una capa diaria no se puede publicar con `PublicationWriter.Publish`: da error antes de construirla y pide registrar su `IDailyLayerSource`, que solo construye la que se mira. — `ADailyLayerPublishedByItsCadence_IsRejectedBeforeItIsBuilt`
- [x] CA-H019-8: si un publicador lanza entre pasos, los pasos siguientes conservan sus sucesos y sus trozos. Hoy se pierden: el modo del escritor no se restauraba. — `AfterARepublicationThatFailed_TheNextStepsKeepTheirEvents`, `AfterAFullSnapshotThatFailed_TheNextStepsArePublished`

## [PREGUNTA: aplicada la recomendada]
- TD-334 se cierra prohibiendo la mezcla, no con secciones por publicador (cambiaría la lectura en `Presentation`).
- TD-363 se comprueba contra lo publicado antes; un publicador que nunca publicó su capa no se detecta. No cambia `IStatePublisher`.

## Archivos (5)
`src/Simulation/Publication/PublicationWriter.cs`, `StepPublication.cs`, `PublisherRegistry.cs`, `PublicationColumn.cs` (dueño de las filas) y `SentChunks.cs` (nuevo: los trozos ya publicados). No asigna memoria por paso en régimen estable.

## Evidencias
**Fallo inicial** (2026-12-26, filtro `DefectivePublisherTests`): 11 fallan de 14.

```
TwoPublishersWithRowsOfTheSameType_AreRejectedNamingBoth
  Assert.Throws() Failure: No exception was thrown  Expected: typeof(System.InvalidOperationException)
AfterARepublicationThatFailed_TheNextStepsKeepTheirEvents
  Assert.Equal() Failure: Collections differ  Expected: [2]  Actual: []
```

**Verde final** (2026-12-26): `dotnet build` 0 avisos (Debug y Release); rápidas: Simulation 9972 y Presentation 2492, 0 fallan, 1 omitida. Lentas de `Publicacion`, `Publication`, `Session` y `Vegetation`: 47 pasan, 5 omitidas (presupuestos de tiempo). SimCli `--seed 1 --days 1`: 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`; el hash no cambia. `dotnet format` sin cambios. Coste del cierre que cambia todo el mapa (020): 8,1 a 8,3 ms de mediana en 4 pasadas aisladas; 11,7 en otra con 217 tests a la vez.

## Revisión de código
Autorrevisión (2026-12-26). Veredicto: APROBADA (falta la independiente).
- `PublishedGame`, un doble de los tests, tenía el defecto de CA-H019-4 y se ha corregido.
- Los trozos ya publicados se marcan con un `bool` por trozo y capa, no con un conjunto: un cierre que cambia todo el mapa añade miles de golpe.

## Dependencias
Ninguna. Le siguen la 021 y la 022 (tanda B7).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (mismo hash).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
