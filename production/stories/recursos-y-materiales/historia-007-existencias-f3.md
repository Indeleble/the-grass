# Historia 007: Existencias libres, reservadas, comprometidas y reservables (F3)

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: En curso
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
- [ ] CA-13: A con 10 (3 reservados) y B no disponible con 5: E 15, libre 12, reservable 7.
- [ ] CA-13b: 2 comprometidos con L: libre 10, reservable 5 y 7 para L.
- [ ] CA-13c: variantes: sin fijar 5, limo con suelo 3, arcilla 0.
- [ ] CA-14: con todo en tránsito, obra y montón, E = 0.
- [ ] CA-22: reserva nueva sobre un almacenamiento no disponible se rechaza; la existente sigue.
- [ ] Determinismo: totales independientes del orden de los sitios.
- [ ] Rendimiento: totales sin recorrer todos los sitios en cada consulta; índices a escala, ADR-0015.

## Notas de implementación
- La disponibilidad la marca el dueño del almacenamiento (por comando).

## Fuera de alcance
- Reservar y cancelar: historia 008.

## Archivos
- src/Simulation/Resources/Stock.cs
- src/Simulation/Resources/StockQueries.cs
- src/Simulation/Resources/ResourceState.cs
- tests/Simulation.Tests/Resources/StockTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Resources/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Tests.Resources.StockTests"` con solo las firmas: todos fallan con `System.NotImplementedException : The method or operation is not implemented.` (p. ej. `Queries_WithAReservationAndAnUnavailableStorage_SplitWhatThereIs`, `TryReserve_OutsideAStorage_IsRefused(kind: Pile)`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-005-sitios-lotes-y-mezcla.md
- Desbloquea: historia 008

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
