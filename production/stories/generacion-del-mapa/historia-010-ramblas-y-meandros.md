# Historia 010: Ramblas y meandros abandonados

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r2-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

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
- [x] CA-04c y CA-07e: las ramblas bajan sin parar hasta el lecho, a su profundidad. (`LandformTests`: `Wadis_FallWithoutStoppingDownToTheBed`, `WadiCells_OnTheAxis_AreAtItsBed`, `Wadi_OnATerrace_IsItsDepthUnderTheSides`)
- [x] CA-12h: hay `ramblas_laterales` ramblas y ninguna se acerca al rellano. (`Wadis_AreAsManyAsTheData`, `Wadis_KeepAwayFromTheStartFlat`)
- [x] CA-07c y CA-07d: número exacto de meandros, geometría y sin desagüe hacia el cauce. (`Meanders_AreAsManyAsTheData_ClosedAndAwayFromTheChannel`, `Meander_IsAnArcOfItsRadiusAndWidth`)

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
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~MapGeneration"` — 407/407; `dotnet format --verify-no-changes` sin cambios. Batería completa: ver historia 011 (misma sesión). Soak aplazado (sin SimCli).

## Decisiones propias
1. Las ramblas son rectas, perpendiculares al valle, desde la cima de la ladera hasta el cauce, repartidas en el tramo libre del inicio, la charca y los meandros.
2. `[PREGUNTA: aplicada la recomendada]` El lecho de la rambla siempre baja: donde el terreno es más llano que la caída mínima (junto a la desembocadura) queda más o menos honda que `wadi_depth_m`, sin pasar por debajo del cauce.
3. `[PREGUNTA: aplicada la recomendada]` Si el borde del mapa corta una orilla antes de sus terrazas, la rambla pasa a la otra.
4. `[PREGUNTA: aplicada la recomendada]` Un meandro por tramo del valle, a 200 m o más del vértice de la curva del inicio (constante `ApexClearM`, fuera de `data/`); en la orilla exterior junto a esa curva no hay llanura y va a la otra.
5. La salida del valle se eleva lo justo para que charca y meandros no queden bajo cero (V18).

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: DryStreams, AbandonedMeanders, MapSkeleton, ChunkRelief, Polyline, StartPond
1. `AbandonedMeanders.ApexClearM` (200 m) es un parámetro de diseño en el código — Consecuencia: no se puede ajustar desde `data/` ni por mods — Propuesta: deuda (disparador: al calibrar las formas del valle o al tocar `landforms` en `data/`).
2. `ChunkRelief.Carve` recorre todas las ramblas y meandros en cada celda sin descartar por trozo — Consecuencia: ninguna medible (relieve en 0,2–1,6 s en Release, historia 011) — Propuesta: descartar.

## Dependencias
- Depende de: historia 009
- Desbloquea: historias 011 y 015

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 3 de 3 · **Desviaciones**: soak aplazado (no existe SimCli); `Polyline.cs` y `StartPond.cs` fuera de la lista (6 archivos, dentro del límite); `ApexClearM` (200 m) es un valor de diseño en el código, con un comentario que lo describe pero no lo justifica (TD-397) · **Evidencias**: `LandformTests`; test `286a07e8` antes que feat `bb28d8dc`, refactor `0cdc66cf` aparte; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó, APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-397 (la sugerencia 2 se descarta)

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]` donde la llevan: pendientes de que el usuario las confirme; no bloquean.
