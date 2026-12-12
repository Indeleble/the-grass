# Historia 027: Ancho de rambla medido al borde exacto (D13)

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Implementada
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

## Dependencias
- Depende de: historia 023
- Desbloquea: historias 015 y 019
