# Historia 015: Mapa estático del agua y orillas

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/generacion-del-mapa-015-mapa-estatico-del-agua
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 7 y regla 2 (orillas)
**Pruebas**: `pruebas.md` de generación, CA-12a a CA-12d
**Requisitos**: TR-mapa-007, TR-mapa-008
**ADR**: ADR-0009 D11 (aprobado)
**Resumen del ADR**: el mapa estático se deriva de la forma del valle, más las celdas de entrada y salida; no lleva agua.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: datos inmutables.
- Prohibido: cualquier dato de agua en la generación.
- Límite: sin impacto.

## Criterios de aceptación
- [ ] CA-12a y CA-12b: celdas de cauce, ramblas, meandros y charca, con entrada y salida en el borde.
- [ ] CA-12c: anchos del cauce y de las ramblas.
- [ ] CA-12d: orillas llanas a los dos lados del cauce y un tramo de cruce en cada rambla.

## Notas de implementación
- La comprobación de orillas usa solo el terreno.

## Fuera de alcance
- Agua y pasarelas.

## Archivos
- src/Simulation/MapGeneration/StaticWaterMap.cs
- src/Simulation/MapGeneration/DryStreams.cs
- src/Simulation/MapGeneration/ChunkRelief.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- tests/Simulation.Tests/MapGeneration/StaticWaterMapTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `StaticWaterMapTests` en Release 4 de 7 con error (`NotImplementedException` de `StaticWaterMap.Of`; `ChannelBanks_AreFlatEnoughToCrossAnywhere` con orillas de más de 5° en las bocas de las ramblas de `valle-1` a `valle-3`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 010 y 014
- Desbloquea: historia 018; hidrología

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
