# Historia 007: Eje del valle y cauce

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/generacion-del-mapa-007-eje-del-valle-y-cauce
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 2 y F2
**Pruebas**: `pruebas.md` de generación, CA-03a a CA-03e y CA-04a
**Requisitos**: TR-mapa-008, TR-mapa-009
**ADR**: ADR-0009 D1, D2, D3 (aprobado); ADR-0004; ADR-0005
**Resumen del ADR**: eje del valle suave y cauce con meandros dentro del lecho seco; la pendiente se fija por el paso más oblicuo.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `DetMath` y azar por clave con propósito `mapgen.*`.
- Prohibido: trascendentes en una comparación.
- Límite: parte de los 5 s de generación a 4 km.

## Criterios de aceptación
- [ ] CA-03a y CA-03b: entrada y salida en bordes opuestos, y el eje pasa cerca del centro.
- [ ] CA-03c y CA-03e: distancia a las esquinas, tramos rectos de borde y el caso de distancia 0.
- [ ] CA-03d: longitud ≤ `sinuosidad_max` × recta, sin tramos que se toquen; sinuosidad mediana ≥ 1,2.
- [ ] CA-04a: cada paso del cauce cumple F2.
- [ ] Determinismo: misma semilla, mismas polilíneas.

## Notas de implementación
- Los `tec_cauce_*` salen de datos. El prototipo `prototypes/spike-generacion-b/` es referencia y no se copia.

## Fuera de alcance
- Alturas fuera del cauce (historia 008).

## Archivos
- src/Simulation/MapGeneration/ValleyAxis.cs
- src/Simulation/MapGeneration/RiverChannel.cs
- src/Simulation/MapGeneration/Polyline.cs
- src/Simulation/MapGeneration/MapSkeleton.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- tests/Simulation.Tests/MapGeneration/RiverSkeletonTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/MapGeneration/`, antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test --filter FullyQualifiedName~RiverSkeletonTests` → todos fallan con `System.NotImplementedException` en `MapGenRollPurposes..ctor`, por ejemplo `Channel_EveryStep_DescendsAtLeastTheMinimumGradient`, `Channel_EntersAndLeavesByOppositeEdges` y `Axis_PassesNearTheCentreOfTheMap`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 006
- Desbloquea: historia 008

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
