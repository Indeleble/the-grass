# Historia 010: Ramblas y meandros abandonados

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/generacion-del-mapa-010-ramblas-y-meandros
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 4
**Pruebas**: `pruebas.md` de generación, CA-04c, CA-07c, CA-07d, CA-07e y CA-12h
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D2, D4 (aprobado)
**Resumen del ADR**: las formas se tallan en orden fijo; los meandros son arcos de apertura fija.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: azar por clave con propósito propio.
- Prohibido: dependencia del orden de trozos.
- Límite: parte de los 5 s.

## Criterios de aceptación
- [ ] CA-04c y CA-07e: las ramblas bajan sin parar hasta el lecho, a su profundidad.
- [ ] CA-12h: hay `ramblas_laterales` ramblas y ninguna se acerca al rellano.
- [ ] CA-07c y CA-07d: número exacto de meandros, geometría y sin desagüe hacia el cauce.

## Notas de implementación
- Tolerancia de posiciones y anchos: media diagonal y una celda (ADR-0009 D9).

## Fuera de alcance
- Orillas de cruce (historia 015).

## Archivos
- src/Simulation/MapGeneration/DryStreams.cs
- src/Simulation/MapGeneration/AbandonedMeanders.cs
- src/Simulation/MapGeneration/MapSkeleton.cs
- src/Simulation/MapGeneration/ChunkRelief.cs
- tests/Simulation.Tests/MapGeneration/LandformTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~LandformTests"` — 11 de 11 fallan con `System.NotImplementedException: The method or operation is not implemented.` (`MapSkeleton.Wadis`/`Meanders`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 009
- Desbloquea: historias 011 y 015

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
