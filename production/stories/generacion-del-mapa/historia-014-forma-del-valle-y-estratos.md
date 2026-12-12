# Historia 014: Forma del valle y columna de estratos

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r3-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 6
**Pruebas**: `pruebas.md` de generación, CA-06a a CA-06e
**Requisitos**: TR-mapa-006, TR-mapa-008
**ADR**: ADR-0009 D1, D4 (aprobado); ADR-0008 D3 (aprobado)
**Resumen del ADR**: la forma de cada celda sigue la prioridad de la regla 6 y la base de la columna son tres arreglos.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tierra o roca por la propiedad `type` del sustrato.
- Prohibido: buscar sustratos por texto en los bucles.
- Límite: parte de los 5 s.

## Criterios de aceptación
- [x] CA-06a y CA-06b: capa y fondo de cada forma según la tabla, con la franja de arena. (`EveryColumn_…`, `Layer_AndBottom_…`, `Floodplain_IsSand…`)
- [x] CA-06c: prioridad entre formas. (`Wadi_AndMeander_GoOverTheBandsOfLowerPriority`; la prioridad ya la aplicaba el relieve)
- [x] CA-06d y CA-06e: espesor de la capa de tierra con suelo y columna única en roca. (`EarthCell_…`, `RockCell_…`, `Outcrop_IsRockUnderItsBase`; la marca de suelo sobre la capa de tierra la pone la rejilla en la 020)

## Notas de implementación
- La forma del valle ocupa un `byte` por celda.
- `espesor_capa_m` es de terraformación (añadido en la historia 003).

## Fuera de alcance
- `mundo/suelo` (fertilidad).

## Archivos
- src/Simulation/MapGeneration/ValleyForm.cs
- src/Simulation/MapGeneration/StrataAssignment.cs
- src/Simulation/MapGeneration/ColumnBase.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- tests/Simulation.Tests/MapGeneration/StrataAssignmentTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `StrataAssignmentTests` en Release 8 de 8 con error (`NotImplementedException` de `StrataAssignment.Assign`; la validación del catálogo no lanzaba `ArgumentException`).
**Verde final** (lo rellena /dev-story): `StrataAssignmentTests` en Release 8 de 8; `dotnet format --verify-no-changes` limpio. Soak aplazado.

## Decisiones propias
1. `[PREGUNTA: aplicada la recomendada]` `espesor_capa_m` no está en `data/` (la nota de la historia lo daba por añadido en la 003 y no lo está; su dueño es terraformación, fuera de lo reclamado): entra como dato de `StrataParameters` en `MapGenerator.Create`, igual que la franja plana de caminos. Falta su fichero en `data/` antes de que alguien construya el generador fuera de los tests.
2. `[PREGUNTA: aplicada la recomendada]` La tabla de la regla 6 (forma → sustratos, por ID) está en el código, como comportamiento; los IDs se resuelven una vez al construir. Si algún día se quiere editar por datos o mods, pasa a `data/world/map_generation`.
3. `StrataParameters.SubstrateIds` es el catálogo entero, en el orden que usará la rejilla.
4. Una celda de roca lleva el techo del fondo en la cota de referencia (capa 0), como el afloramiento de ADR-0008 D3. La referencia es la superficie, o la base bajo un afloramiento.
5. La franja de arena se mide desde el borde del lecho seco, sobre la distancia al eje.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: StrataAssignment, ColumnBase, MapGenerator, MapGenerationStep
1. `espesor_capa_m` sin fichero de datos (decisión 1) — Consecuencia: el juego no puede construir el generador sin inventar el valor — Propuesta: deuda (disparador: primera historia de terraformación o la que monte el arranque de partida).
2. La remesa recorre las 4 M de celdas en un hilo — Consecuencia: parte del presupuesto de 5 s — Propuesta: medir en la 022.

## Dependencias
- Depende de: historias 001, 003 y 013
- Desbloquea: historias 015, 016 y 018

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-12 · **Criterios**: 3 de 3 · **Desviaciones**: sin soak (no hay línea base; decisión del usuario del 2026-12-04); `espesor_capa_m` aún sin fichero en `data/` (no hay ningún valor en el código: llega por parámetro) · **Evidencias**: `StrataAssignmentTests`; build y format limpios; tests sobre `6371e8c7`, 7632 de 7634 (1 omitido; el único fallo, el presupuesto de tiempo del azar, pasa solo)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (arriba); TD-418 y TD-419 · **Captura**: N/A
## Decisiones fuera del diseño
- Las de «Decisiones propias» · se quedan como `[PREGUNTA: aplicada la recomendada]`, 2026-12-12.
