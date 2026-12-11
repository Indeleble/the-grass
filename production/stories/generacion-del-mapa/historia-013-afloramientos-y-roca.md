# Historia 013: Afloramientos y roca por pendiente

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/generacion-del-mapa-013-afloramientos-y-roca
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), reglas 4 y 5
**Pruebas**: `pruebas.md` de generación, CA-08a a CA-08d, CA-12f y CA-13c
**Requisitos**: TR-mapa-008, TR-mapa-007, TR-mapa-009
**ADR**: ADR-0009 D5 (aprobado)
**Resumen del ADR**: afloramientos sobre el terreno drenado, segundo drenaje, registro y roca marcada con la tangente precalculada, sin cambiar alturas.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tangentes precalculadas.
- Prohibido: trascendentes en comparaciones.
- Límite: parte de los 5 s.

## Criterios de aceptación
- [ ] CA-08a y CA-08b: número, sitio y volumen de los afloramientos, y el de inicio al alcance.
- [ ] CA-08c y CA-08d: volumen sobre la base, con la base expuesta por celda.
- [ ] CA-13c y CA-12f: la tierra demasiado inclinada pasa a roca y ninguna tierra supera la máxima.

## Notas de implementación
- El prototipo dejó CA-12f en 96–97 de 100: se exige el 100 %.

## Fuera de alcance
- Columna de estratos (014).

## Archivos
- src/Simulation/MapGeneration/Outcrops.cs
- src/Simulation/MapGeneration/RockMarking.cs
- src/Simulation/MapGeneration/MapFinishing.cs
- src/Simulation/MapGeneration/CorrectionLog.cs
- tests/Simulation.Tests/MapGeneration/OutcropTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests -c Release --filter "FullyQualifiedName~OutcropTests|FullyQualifiedName~FinishingTests"` — 10 de 33 fallan: `NotImplementedException` en `RockMarking` (marcado y CA-12f) y ningún afloramiento (CA-08a y CA-08b).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 012
- Desbloquea: historia 014

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
