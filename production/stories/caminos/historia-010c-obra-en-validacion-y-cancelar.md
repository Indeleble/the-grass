# Historia 010c: Obra en modo de validación y cancelar

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/caminos-010c-obra-en-validacion-y-cancelar
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Origen**: decisión D72; tercera parte de la 010.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 6 y «Estados y transiciones»
**Pruebas**: `pruebas.md` (en borrador), CA-21, CA-22, CA-54
**Requisitos**: TR-cam-008
**ADR**: ADR-0003 (aprobado); ADR-0016 (aprobado); ADR-0029 (la raíz la monta montaje 019)
**Resumen del ADR**: la cancelación es un comando atómico.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: comando con códec; IDs en inglés.
- Prohibido: deshacer lo hecho al cancelar.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] CA-21: en modo de validación, en cada tramo su encargo de terraformación termina antes que la superficie.
- [x] CA-22: se retiran las plantas fuera de la huella de la terraformación y suman `horas_retirar_planta` (la planta deja su producto por un puerto: doble mientras no haya vegetación).
- [x] CA-54: cancelar un plano sin empezar no deja nada; empezado, lo hecho se queda (con un tramo de terraformación terminado como doble de «empezado»).

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada]` Sin `construccion/obras`, la obra es instantánea (modo de validación del ciclo 7).
- Un tramo espera a los anteriores de su camino cuyas celdas comparte: su encargo puede nacer Terminado (revisión de terraformación 014a-1, punto 3).
- `roads.cancel` se declara en `BuildRoadCommands.cs` y su códec en `BuildRoadCodecs.cs`; cancela el encargo por el puerto (014c).
- El puerto de plantas se declara en `RoadWorkProgress.cs`; `RoadFootprints.cs` implementa `IRoadFootprintReader` sobre la red.

## Desviaciones y decisiones aplicadas
- Verificado contra `main` (6d160b36): la 010b-3 está implementada (`BuildRoadHandler`, `RoadTerraformingRequest`) y el puerto `IRoadWorkOrders` de terraformación (014c) existe con `CanCancel` y `Cancel`; la condición de bloqueo ya no aplica.
- `[PREGUNTA: aplicada la recomendada]` El modo de validación no aplica los segmentos de terraformación: `RoadWorkProgress.Advance` lee el estado del encargo por `IRoadWorkOrderReader` y coloca la superficie cuando está Terminado (sin encargo, al instante). Quien termina el encargo es terraformación/obras.
- `[PREGUNTA: aplicada la recomendada]` `roads.cancel` cancela por camino (`RoadId`): los tramos sin construir y su encargo (si puede cancelarse); lo construido y lo que el encargo ya hizo se quedan. Se rechaza si no hay tramo que cancelar o si el encargo de alguno está bloqueado (su cancelación es de terraformación 025). Su códec es `CancelRoadCodecs` (el de `roads.build` exige registrar `roads.build`).
- `IRoadPlants` (puerto de plantas, doble en los tests) queda en `RoadWorkProgress.cs`; su implementación es de vegetación. Las horas suman `PlantRemovalWork` de `RoadWorkRates`.
- **Fuera de esta historia, sin hacer**: `RoadFootprints.cs` (`IRoadFootprintReader` sobre la red). La red no guarda hoy huella, franja ni rasante planificada, así que exige ampliar `RoadNetwork` y las columnas exportadas; no es necesario para CA-21, CA-22 ni CA-54. Propuesta: historia propia, la pide terraformación (regla de bordes duros) cuando la use. La espera entre tramos que comparten celdas tampoco se hizo (el encargo «nace Terminado» es de terraformación).
- `RoadNetwork.cs` no cambió.

## Fuera de alcance
- Editar (011). Obras con colonos. Montaje en la partida (montaje 019).

## Archivos
- src/Simulation/Roads/CancelRoadHandler.cs
- src/Simulation/Roads/BuildRoadCommands.cs
- src/Simulation/Roads/BuildRoadCodecs.cs
- src/Simulation/Roads/RoadWorkProgress.cs (nuevo)
- src/Simulation/Roads/RoadFootprints.cs (nuevo)
- src/Simulation/Roads/RoadNetwork.cs
- tests/Simulation.Tests/Roads/RoadWorkTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story): commit 433e804e, no compilaba (sin `IRoadPlants`, `RoadWorkProgress`, `CancelRoadCommand`, `CancelRoadHandler`, `CancelRoadRejections`).
**Verde final** (lo rellena /dev-story): commit 80528cfb; rápidas 7789 (Simulation) en verde; `dotnet format` sin cambios. Caminos no tiene pruebas lentas. Sin soak (aún sin línea base).

## Dependencias
- Depende de: ninguna sin hacer. Implementadas: production/stories/caminos/historia-010b-3-construir-el-plano.md (con 010b-1 y 010b-2) y terraformación 014c (`production/stories/terraformacion/historia-014c-cancelar-y-leer-el-encargo-de-un-camino.md`)
- Desbloquea: production/stories/caminos/historia-010d-pasarela-al-construir.md; historia 011 de esta épica

## Revisión de código
Fecha: 2026-12-15 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `RoadWorkProgress`, `CancelRoadHandler`, `BuildRoadCommands`, `BuildRoadCodecs` (revisión de la propia sesión)
1. Un encargo cancelado o bloqueado deja el tramo esperando para siempre en `Advance` — Consecuencia: ninguna mientras `roads.cancel` cancele el tramo con su encargo; un bloqueo lo resuelve terraformación 025 — Propuesta: sin cambio.
2. `RoadFootprints` (`IRoadFootprintReader`) queda sin hacer — Consecuencia: terraformación no ve aún los bordes duros de los caminos — Propuesta: historia propia (disparador: la que use el lector).
3. Los nombres `CancelRoads`, `CancelRoadCodecs` comparten archivo con los de `roads.build` — Consecuencia: ninguna — Propuesta: sin cambio.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
