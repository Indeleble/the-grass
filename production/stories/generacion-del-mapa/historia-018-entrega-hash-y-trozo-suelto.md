# Historia 018: Mapa entregado, hash del valle y trozo suelto

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/generacion-del-mapa-018-entrega-hash-y-trozo-suelto
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), reglas 1 y 10
**Pruebas**: `pruebas.md` de generación, CA-01, CA-02, CA-17a y CA-17b
**Requisitos**: TR-mapa-007, TR-mapa-003, TR-mapa-010
**ADR**: ADR-0009 D8, D11 (aprobado)
**Resumen del ADR**: `GeneratedMap` inmutable con versión del generador y xxHash64 del valle; un trozo se regenera con sus fases y sus filas del registro.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: contenido por ordinal de su ID en el hash.
- Prohibido: el agua asentada en el hash del valle.
- Límite: trozo suelto ≈ 0,33 ms.

## Criterios de aceptación
- [ ] CA-01 y CA-02: hash estable, y 100 semillas dan 100 hashes.
- [ ] CA-17a y CA-17b: un parámetro cambiado por mod se aplica; las fases nuevas no cambian las anteriores.
- [ ] Todos los trozos de una semilla regenerados son iguales a la generación completa.
- [ ] Un hash dorado de dos semillas fijas falla si cambia la salida sin subir la versión.

## Notas de implementación
- El registro no se retiene en partida a 4 km.

## Fuera de alcance
- Guardado (ADR-0012).

## Archivos
- src/Simulation/MapGeneration/GeneratedMap.cs
- src/Simulation/MapGeneration/ValleyHash.cs
- src/Simulation/MapGeneration/ChunkRegeneration.cs
- src/Simulation/MapGeneration/IMapGenerator.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- tests/Simulation.Tests/MapGeneration/ValleyHashTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 015 y 017
- Desbloquea: historias 019 y 020

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
