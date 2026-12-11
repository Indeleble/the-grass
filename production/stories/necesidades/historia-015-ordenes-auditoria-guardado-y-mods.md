# Historia 015: Órdenes del jugador, auditoría de comandos, guardado y mods

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/necesidades-015-ordenes-auditoria-guardado-y-mods
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), reglas 1, 14, 23, 25 y 27, caso 15
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-47, CA-60, CA-61 y CA-78
**Requisitos**: TR-nec-005, TR-nec-006
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado); ADR-0021 — ModApi y mods (estado: aprobado)
**Resumen del ADR**: el estado se guarda por `ISavableState` con los IDs de texto y se carga antes de aplicar datos nuevos; un mod añade datos y envía comandos, nunca escribe estado.
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: se guardan niveles, horas de agotamiento, plazas, servicio en curso, el horario, los umbrales y la jornada de la partida; los guardados mandan sobre los datos nuevos.
- Prohibido: órdenes del jugador de comer, beber, dormir, calentarse o fabricar recursos a mano.
- Límite: guardado O(colonos).

## Criterios de aceptación
- [ ] CA-47: GIVEN un mod con una necesidad con nivel cuya fuente es un recurso suyo, un `alimento` adicional y un `combustible` de 12.000 puntos/unidad WHEN se cargan THEN el colono sirve la necesidad del mod con las mismas reglas y el combustible cubre el calor con sus puntos.
- [ ] CA-60: GIVEN un día completo con servicios de agua, comida y calor WHEN se audita THEN cada salida de recurso es un comando «consumido por una necesidad» con emisor `colonos/necesidades`, la ceniza entra como producida por un proceso que consume leña, y la suma de los cambios de existencias es igual a la de los comandos.
- [ ] CA-61: GIVEN órdenes de jugador de mandar a un colono a comer, beber, dormir o calentarse, cambiar el horario por defecto, el de un colono o las plazas, o crear recursos a mano WHEN se envían THEN ninguna existe como orden de este sistema o todas se rechazan y el estado no cambia.
- [ ] CA-78: GIVEN una partida guardada con un horario, unos umbrales y una jornada WHEN se carga con un mod que cambió el horario o el número de colonos THEN mandan los valores guardados y los datos nuevos solo valen en partidas nuevas.
- [ ] Round trip: guardar y cargar da el mismo hash del estado de necesidades.
- [ ] Determinismo: el guardado es canónico.
- [ ] Rendimiento: guardado O(colonos).

## Notas de implementación
- La necesidad de un mod se serializa con su ID de texto (TR-nec-006).
Todo valor nuevo va a `data/` (sin valores nuevos).

## Fuera de alcance
- Historia 016: soak de veinte años.

## Archivos
- src/Simulation/Settlers/Needs/NeedsSavableState.cs
- src/Simulation/Settlers/Needs/NeedsCommandAudit.cs
- tests/Simulation.Tests/Settlers/Needs/NeedsSavableStateTests.cs

Con estado en el hash y sin guardar todavía (TD-318; añadidos el 2026-12-10):
- src/Simulation/Settlers/Needs/DeprivationDeath.cs
- src/Simulation/Settlers/Needs/ServiceDecision.cs
- src/Simulation/Settlers/Needs/ExhaustedRest.cs
- src/Simulation/Settlers/Needs/ShelterAssignment.cs
- src/Simulation/Settlers/Needs/SourceSelection.cs
- src/Simulation/Settlers/Needs/NeedLevels.cs
- src/Simulation/Settlers/Needs/WaterExtraction.cs
- src/Simulation/Settlers/Needs/NeedAlerts.cs

Son 10 archivos sin contar tests, por encima del límite de 6: antes de `/dev-story` hay que dividir la historia o pedir permiso al usuario.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más `/soak-test` si cambia la simulación (sin SimCli: desviación anotada).
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter NeedsSavableStateTests` → 15 tests, 13 con `System.NotImplementedException` y 2 en verde de caracterización (`TheOnlyOrderOfNeedsIsTheWorkdayOfABuilding`, CA-61, y `AFuelOfAMod_CoversWarmthWithItsPoints`, CA-47): el comportamiento ya existía.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 001, 005, 006, 007; guardado-y-carga (épica)
- Desbloquea: 016

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
