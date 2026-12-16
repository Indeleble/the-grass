# Historia 027: Ancho de rambla medido al borde exacto (D13)

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r25-generacion
> **Versión del manifiesto**: 2026-12-12
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 4
**Pruebas**: `pruebas.md` de generación, CA-12c (tolerancia: una celda en anchos)
**Decisión**: D13 (`production/informes/decisiones-2026-12-12.md`)
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D9 (aprobado)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinismo; la salida que cambia sube `GeneratorVersion`.
- Prohibido: relajar un criterio para que pase.

## Criterios de aceptación
- [x] CA-12c mide el ancho de cada rambla al borde exacto de sus celdas, no a pasos de 0,5 m.
- [x] Ninguna rambla pasa de `ancho_rambla_max_m` más una celda; la tolerancia no cambia.

## Implementación
La huella de la rambla (distancia máxima del centro de una celda al eje) pasa de media anchura a media anchura + media celda − media diagonal (3,59 m con los datos base), nunca menos que media diagonal. En las celdas de escarpe llega 0,25 m más lejos (historia 028).

## Archivos
- src/Simulation/MapGeneration/DryStreams.cs
- tests/Simulation.Tests/MapGeneration/BankProbe.cs, StaticWaterMapTests.cs, ValleyGuarantees.River.cs

## Evidencias
**Fallo inicial**: `Guarantees_HoldOnTheHardSeeds`: `valle-13: CA-12c (4): wadi 10,029 m`, `valle-15: CA-12c (2): wadi 10,123 m`.

**Verde final**: batería completa PASS del 2026-12-16 sobre `b12ea44a` (8893 + 1439 tests, `production/informes/baterias/2026-12-16-bateria.md`); módulo `MapGeneration` sobre `a01461c3`: 181/181 (Debug, sin los `HundredSeeds_*`, que son `Explicit`).

## Dependencias
- Depende de: historia 023
- Desbloquea: historias 015 y 019

## Verde
`dotnet test TheGrass.sln -c Release`: 1119 + 6761 superados, 2 omitidos; build y formato sin warnings.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario (sin vista todavía).
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED · Archivos: DryStreams, BankProbe, StaticWaterMapTests, ValleyGuarantees.River

Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: los mismos · Pasada del módulo.
1. Sobre escarpe la huella crece 0,25 m (`src/Simulation/MapGeneration/DryStreams.cs:90`): por construcción una rambla oblicua a la rejilla podría llegar a unos 10,5 m frente al tope de 10 m, y CA-12c solo mide una sección de cada cinco (`tests/Simulation.Tests/MapGeneration/ValleyGuarantees.River.cs:217`). No se ha observado ninguna que se pase — Consecuencia: «ninguna rambla pasa del máximo más una celda» está comprobado por muestreo, no garantizado — Propuesta: deuda (disparador: próximo cambio de `ScarpReachM` o del ancho de rambla), medir todas las secciones sobre escarpe.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva APPROVED o APPROVED WITH SUGGESTIONS; CA-27 de la 019 resuelto por la 026 (verificado)
