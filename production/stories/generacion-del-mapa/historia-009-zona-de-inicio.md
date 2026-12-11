# Historia 009: Zona de inicio: punto, rellano, charca y afloramiento

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r2-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 3, F3 y casos límite
**Pruebas**: `pruebas.md` de generación, CA-05e, CA-07a, CA-07b, CA-09b, CA-09c, CA-10a, CA-10b y CA-14
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D2, D4, D9 (aprobado)
**Resumen del ADR**: el inicio está en la orilla exterior de la curva del inicio y se elige a una celda o más de los límites del intervalo válido.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: empates deterministas.
- Prohibido: reintentar la generación.
- Límite: parte de los 5 s.

## Criterios de aceptación
- [ ] CA-05e, CA-09b y CA-14: curva del inicio, distancia al centro y desempate.
- [ ] CA-10a y CA-10b: el rellano queda a la altura mínima sobre el cauce, con la frontera aceptada.
- [ ] CA-07a y CA-07b: charca alcanzable, más honda que el cauce y unida a él.
- [ ] CA-09c con radios de 30 y 150 m.

## Notas de implementación
- El rellano, la charca, su conexión y el afloramiento de inicio son piezas: nada posterior las toca.
- CA-09a (con T4) se comprueba en la historia 019.

## Fuera de alcance
- Volumen y base de los afloramientos (013).

## Archivos
- src/Simulation/MapGeneration/StartPoint.cs
- src/Simulation/MapGeneration/StartBench.cs
- src/Simulation/MapGeneration/StartPond.cs
- src/Simulation/MapGeneration/MapSkeleton.cs
- src/Simulation/MapGeneration/ChunkRelief.cs
- tests/Simulation.Tests/MapGeneration/StartZoneTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~StartZoneTests"` — 14 de 14 fallan con `System.NotImplementedException: The method or operation is not implemented.` (`MapSkeleton.Start`/`Bench`, `StartPoint.Nearest`, `StartBench.Covers`/`IsDry`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 008
- Desbloquea: historias 010 a 013

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
