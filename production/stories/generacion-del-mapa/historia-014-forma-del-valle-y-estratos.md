# Historia 014: Forma del valle y columna de estratos

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/generacion-del-mapa-014-forma-del-valle-y-estratos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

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
- [ ] CA-06a y CA-06b: capa y fondo de cada forma según la tabla, con la franja de arena.
- [ ] CA-06c: prioridad entre formas.
- [ ] CA-06d y CA-06e: espesor de la capa de tierra con suelo y columna única en roca.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 001, 003 y 013
- Desbloquea: historias 015, 016 y 018

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
