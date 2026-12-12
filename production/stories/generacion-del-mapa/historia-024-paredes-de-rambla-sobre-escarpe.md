# Historia 024: Paredes de rambla sobre escarpe (C2 y C5)

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r20-fix-generacion
> **Versión del manifiesto**: 2026-12-12
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), reglas 3 a 5
**Pruebas**: `pruebas.md` de generación, CA-05d y CA-12f
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D2 y D9 (aprobado)
**Diagnóstico**: `production/informes/revisiones/diagnostico-generacion-garantias-2026-12-12.md`
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinismo; la salida que cambia sube `GeneratorVersion`.
- Prohibido: relajar un criterio para que pase.

## Criterios de aceptación
- [ ] La pared de una rambla, combinada con la caída de un escarpe (`tec_target_scarp_slope_deg`), no supera `pendiente_natural_max_grados`.
- [ ] CA-05d se cumple en `valle-15` y `valle-21` (C5) y en las 100 semillas.
- [ ] `GeneratorVersion` 3 (una sola subida, junto con la 025) y hashes de referencia nuevos.

## Archivos
- src/Simulation/MapGeneration/DryStreams.cs
- src/Simulation/MapGeneration/GeneratedMap.cs
- tests/Simulation.Tests/MapGeneration/LandformTests.cs, ValleySeeds.cs, ValleyHashTests.cs

## Fuera de alcance
- Umbral de boca (025) y canal profundo (026).

## Evidencias
**Tipo**: Lógica · **Exigido**: test antes que la implementación.
**Fallo inicial** (`dotnet test tests/Simulation.Tests -c Release --filter "FullyQualifiedName~WadiWalls_OverAScarp|FullyQualifiedName~Guarantees_HoldOnTheHardSeeds"`; 3 fallan, 4 pasan):
- `WadiWalls_OverAScarp_AreNoSteeperThanTheGroundMayBe`: pendiente combinada 0,441 frente a un máximo de 0,364.
- `valle-15: CA-05d (1): soft scarp 0,21 at (2505, 2235)` y `valle-21: CA-05d (1): soft scarp 0,21 at (1803, 3237)`.

## Dependencias
- Depende de: historia 023
- Desbloquea: historias 010 y 019

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
