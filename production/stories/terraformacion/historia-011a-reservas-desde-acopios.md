# Historia 011a: Reservas de relleno desde acopios

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r110-tierra
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 4 y 5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-07, CA-10c, CA-43, CA-44, CA-59, CA-60, CA-93j, CA-93k, CA-93l
**Requisitos**: TR-terra-003
**ADR**: ADR-0004 (estado: aprobado); ADR-0003 (estado: aprobado)
**Resumen del ADR**: reservas exactas de todo o nada.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: orden por identificador de tramo; fuentes en el orden de la regla 4.
- Prohibido: reservar parte de un tramo.
- Límite: ninguna reserva de un acopio con agua.

## Criterios de aceptación
- [x] CA-07, CA-10c: sin tierra, «esperando tierra»; la piedra no rellena. (`Reserve_WithEmptyStockpiles_…`, `Reserve_WithOnlyStone_…`)
- [x] CA-43, CA-60: tierra con suelo arriba, siempre en las mismas celdas. (`Apply_PutsEarthWithSoilOnTop…`, `Apply_WithoutEarthWithoutSoil_…`, `Reserve_ScarceEarthWithSoil_…`)
- [x] CA-44, CA-59: todo o nada, del más cercano al más lejano. (`Reserve_ServesTheSegmentsById…`, `Reserve_JoinsStockpiles…`, `Reserve_TakesTheWholeVolumeOrNothing`)
- [x] CA-93j, CA-93k, CA-93l: un acopio con agua no se reserva ni entrega; una reserva hecha se mantiene sin salir; sin otra tierra, el relleno pasa a Esperando tierra y reserva en el paso siguiente a que el acopio se seque. (`Reserve_SkipsAWetStockpile`, `Reserve_WithTheOnlyEarthUnderWater_…`, `Reserve_AReservationMadeBeforeTheWater…`)

## Notas de implementación
- **D57**: la obra reserva todo el tramo de una vez con un comando de terraformación (`terraforming.reserve_earth`), no con `resources.reserve` montón a montón. Su manejador calcula el reparto con lo libre de cada acopio sin agua y, solo si cubre el volumen entero, reserva cada parte por `IStorageSites`, que se amplía con esa operación. Si no lo cubre, no reserva nada.
- El comando lleva los tramos a los que les toca y el manejador los sirve por identificador ascendente (CA-44).
- La composición por celda (sustrato, con o sin suelo, espesor) y las fuentes se guardan en el tramo y entran en el hash. Las celdas se sirven por identificador ascendente.
- Al aplicar un relleno con reserva, el manejador usa la composición reservada. `[PREGUNTA: aplicada la recomendada]` Sin reserva (modo de validación y dobles de 008 y 009) sigue valiendo el sustrato del comando; así no cambia `ApplySegmentCommand`.
- La entrega al tramo, que saca la tierra reservada de recursos, usa un doble de transporte en los tests con los comandos que recursos ya tiene.
- Los avisos que nombra CA-93k son de la épica de avisos; aquí solo el estado.

## Fuera de alcance
- Tierra y piedra comprometidas (011b); muros (012); avisos.
- Emitir `resources.set_storage_availability` según el agua del acopio (ver 012).

## Archivos
- src/Simulation/World/Terraforming/ReserveEarth.cs
- src/Simulation/World/Terraforming/EarthReservations.cs
- src/Simulation/World/Terraforming/Segments.cs
- src/Simulation/World/Terraforming/StockpilePlacement.cs
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/Resources/StorageSites.cs
- tests/Simulation.Tests/World/Terraforming/EarthReservationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~EarthReservationTests"`, con firmas vacías; los casos fallan con `System.NotImplementedException : The method or operation is not implemented.` (p. ej. `Reserve_SkipsAWetStockpile`, `Apply_PutsEarthWithSoilOnTopAndTheRestBelow`).
**Verde final** (lo rellena /dev-story): `dotnet build` sin warnings; `dotnet format --verify-no-changes` sin cambios; rápidas (`--filter "Category!=Slow"`) 7190 + 1245 en verde; terraformación, recursos y arquitectura con sus lentas, 1064 en verde. Soak: no se pasa (sin SimCli de estas obras; anotado como desviación).

**Decisiones propias**:
- `[PREGUNTA: aplicada la recomendada]` Las fuentes se toman del acopio más cercano al más lejano; el sustrato (por su número, en orden de id) decide dentro de cada acopio y el orden en que se extiende lo tomado.
- `[PREGUNTA: aplicada la recomendada]` `reserve_earth` se rechaza entero si algún tramo no es un relleno sin reserva de un encargo vivo; su resultado es el número de tramos servidos.
- Un acopio en la huella de un encargo sin terminar sigue siendo fuente (su contenido se traslada con las reservas, regla 5).
- `WorkOrders.cs` no ha hecho falta; en su lugar cambia `StockpilePlacement.cs` (`SourcesNear`).

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ReserveEarth, EarthReservations, ApplySegmentHandler, Segments, StockpilePlacement, StorageSites
1. `EarthReservations.CandidateOf` redondea cada lote hacia abajo a múltiplos de 400 cm³ (una unidad de altura en una celda) — Consecuencia: si el transporte parte lotes en cantidades arbitrarias, un relleno puede esperar teniendo en total menos de 400 cm³ más por lote — Propuesta: deuda (disparador: cargas del transporte sobre tierra).
2. La reserva fija el espesor por celda al reservar y el relleno lo aplica sin volver a mirar el suelo — Consecuencia: si algo cambia esas celdas entre medias (muros 012, cancelación 015), el relleno puede pasarse de su objetivo — Propuesta: deuda (disparador: 012 o 015).

## Dependencias
- Depende de: production/stories/terraformacion/historia-009-balance-de-tierra.md (implementada), production/stories/terraformacion/historia-010b-2a-sobrante-y-acopio-automatico.md (implementada) y production/stories/recursos-y-materiales/historia-008-reservas.md (hecha)
- Desbloquea: historia 011b de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
