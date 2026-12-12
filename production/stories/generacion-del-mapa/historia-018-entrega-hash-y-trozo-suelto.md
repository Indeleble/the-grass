# Historia 018: Mapa entregado, hash del valle y trozo suelto

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: sesion/r3-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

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
- [x] CA-01 y CA-02: hash estable, y 100 semillas dan 100 hashes. (`SameSeedAndData_…`; `HundredSeeds_GiveHundredHashes` explícito)
- [x] CA-17a y CA-17b: un parámetro cambiado por mod se aplica; las fases nuevas no cambian las anteriores. (`AParameterChangedByAMod_…`, `ALaterPhaseChanged_…`; el mod se imita cambiando el dato)
- [x] Todos los trozos de una semilla regenerados son iguales a la generación completa. (`EveryChunkMadeAgain_…`: alturas, formas y referencia de F3)
- [x] Un hash dorado de dos semillas fijas falla si cambia la salida sin subir la versión. (`GoldenHashes_…`)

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
**Fallo inicial** (lo rellena /dev-story): `ValleyHashTests` en Release 5 de 5 con error (`NotImplementedException` de `ValleyHash.Of`). Los dos hashes dorados se escribieron vacíos y se rellenaron con la primera salida.
**Verde final** (lo rellena /dev-story): `ValleyHashTests` 5 de 5 y las 100 semillas con 100 hashes distintos; `MapGeneration` en Release 568 de 568; `dotnet format --verify-no-changes` limpio. Soak aplazado.

## Decisiones propias
1. El registro de correcciones se retiene en `GeneratedMap` (ADR-0009 D8 permite soltarlo a 4 km): quien monte la partida decide soltarlo.
2. El trozo regenerado da alturas, formas y referencia de F3, que es para lo que ADR-0009 D8 lo quiere; la base de sustratos no se pierde nunca.
3. El hash incluye además la forma del valle de cada celda y las celdas de entrada y salida; `GeneratorVersion` = 1.
4. `[PREGUNTA: aplicada la recomendada]` Los datos de `GeneratedMap` son internos de `Simulation`: aún no hay consumidor fuera (la vista y el guardado los expondrán).

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: GeneratedMap, ValleyHash, ChunkRegeneration, IMapGenerator, MapGenerator
1. El hash acumula en memoria ≈ 70 MB antes de calcularse — Consecuencia: pico de memoria al generar — Propuesta: deuda (disparador: presupuesto de memoria de la 022 o mapas de 8 km).
2. El tiempo del trozo regenerado (límite ≈ 0,33 ms) no se mide — Consecuencia: ninguna a 4 km, donde no se usa — Propuesta: medir en la 022.
3. El hash dorado depende de los datos base: cambiar un dato lo rompe aunque la versión no deba subir — Consecuencia: hay que actualizarlo a mano — Propuesta: descartar.

## Dependencias
- Depende de: historias 015 y 017
- Desbloquea: historias 019 y 020

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-12 · **Criterios**: 4 de 4 · **Desviaciones**: sin soak (no hay línea base; decisión del usuario del 2026-12-04); la 019 subió después `GeneratorVersion` a 2 con hashes dorados nuevos · **Evidencias**: `ValleyHashTests`; build y format limpios; tests sobre `6371e8c7`, 7632 de 7634 (1 omitido; el único fallo, el presupuesto de tiempo del azar, pasa solo)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (arriba); TD-418 · **Captura**: N/A
## Decisiones fuera del diseño
- Las de «Decisiones propias» · se quedan como `[PREGUNTA: aplicada la recomendada]`, 2026-12-12.
