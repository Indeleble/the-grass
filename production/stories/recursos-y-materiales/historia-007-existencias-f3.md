# Historia 007: Existencias libres, reservadas, comprometidas y reservables (F3)

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1-recursos
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), regla 7 y F3
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-13, CA-13b, CA-13c, CA-14, CA-22
**Requisitos**: TR-recur-001
**ADR**: ADR-0003 — Comandos (D6, aprobado); ADR-0004 (D3)
**Resumen del ADR**: recursos es dueño único de las cantidades de todos los sitios.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: índices derivados con test «reconstruido = incremental».
- Prohibido: contar tránsito, obra o montones como existencias.
- Límite: —

## Criterios de aceptación
- [x] CA-13: A con 10 (3 reservados) y B no disponible con 5: E 15, libre 12, reservable 7. — `Queries_WithAReservationAndAnUnavailableStorage_SplitWhatThereIs`
- [x] CA-13b: 2 comprometidos con L: libre 10, reservable 5 y 7 para L. — `Queries_WithACommitment_OnlyItsGroupMayReserveIt`
- [x] CA-13c: variantes: sin fijar 5, limo con suelo 3, arcilla 0. — `Reservable_OfAVariant_CountsEveryVariantThatMatches`
- [x] CA-14: con todo en tránsito, obra y montón, E = 0. — `Total_OfWhatIsNotInStorage_IsZero` (la igualdad F4 de CA-14 es de la historia que lleve las entradas y salidas)
- [x] CA-22: reserva nueva sobre un almacenamiento no disponible se rechaza; la existente sigue. — `TryReserve_OnAnUnavailableStorage_IsRefusedAndTheOldReservationStays`
- [x] Determinismo: totales independientes del orden de los sitios. — `Queries_AreTheSameWhateverTheOrderOfTheStorages`
- [x] Rendimiento: totales sin recorrer todos los sitios en cada consulta; índices a escala, ADR-0015. — índice incremental por variante; `Queries_RebuiltFromASave_EqualTheIncrementalOnes_AndSoDoesTheState`

## Notas de implementación
- La disponibilidad la marca el dueño del almacenamiento (por comando).

## Fuera de alcance
- Reservar y cancelar: historia 008.

## Archivos
- src/Simulation/Resources/Stock.cs
- src/Simulation/Resources/StockQueries.cs
- src/Simulation/Resources/ResourceState.cs
- src/Simulation/Resources/ResourceSites.cs
- tests/Simulation.Tests/Resources/StockTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Resources/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Tests.Resources.StockTests"` con solo las firmas: todos fallan con `System.NotImplementedException : The method or operation is not implemented.` (p. ej. `Queries_WithAReservationAndAnUnavailableStorage_SplitWhatThereIs`, `TryReserve_OutsideAStorage_IsRefused(kind: Pile)`).
**Verde final** (lo rellena /dev-story): build sin warnings, `dotnet format --verify-no-changes` limpio, tests de `Resources` y de API prohibidas: 218 superados, 0 fallos. La suite entera se repite al final de la 008. Soak aplazado (no existe SimCli).

Commits: test `a324fe10` → feat `f91bf80f`.

**Decisiones propias**:
- [PREGUNTA: aplicada la recomendada] El comando con el que el dueño marca la disponibilidad se añade en la historia 008, junto con los de reservas; en la 007 es una escritura interna.
- [PREGUNTA: aplicada la recomendada] Un compromiso se puede hacer sobre un almacenamiento no disponible (no es una reserva): lo que se extrae a un acopio con agua sigue siendo del grupo.
- Solo un almacenamiento admite reservas, compromisos y marca de no disponible.
- El formato guardado cambia respecto a la 005 sin subir `StateVersion`: ninguna de las dos ha salido de la rama y no existe ningún guardado.

## Revisión de código
Fecha: 2026-12-11 · Autorrevisión (misma sesión) · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `Stock.cs`, `StockQueries.cs`, `ResourceSites.cs`, `ResourceState.cs`
1. `StockQueries` recorre las variantes de todos los recursos y `StockFilter.Matches` asigna con LINQ en cada una — Consecuencia: coste por consulta que crece con las variantes — Propuesta: deuda (disparador: primera consulta de existencias dentro de un bucle del paso, o la primera medida con SimCli).
2. `ResourceSites.Copy` copia los `Hold` y los lotes de todos los sitios en cada hash — Consecuencia: la misma de la sugerencia 2 de la 005 — Propuesta: deuda (misma entrada).

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-005-sitios-lotes-y-mezcla.md
- Desbloquea: historia 008

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 7 de 7 · **Desviaciones**: soak aplazado (no existe SimCli) · **Evidencias**: `StockTests`; test `a324fe10` antes que feat `f91bf80f`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-375, TD-377

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
