# Historia 009: Zona de inicio: punto, rellano, charca y afloramiento

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r2-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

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
- [x] CA-05e, CA-09b y CA-14: curva del inicio, distancia al centro y desempate. (`StartZoneTests`: `StartPoint_IsOnTheOuterBankOfACurve`, `StartPerpendicular_GoesFromTheDryBedToTheScarp`, `StartPoint_IsWithinItsDistances`, `Nearest_BreaksTiesByRowThenColumn`)
- [x] CA-10a y CA-10b: el rellano queda a la altura mínima sobre el cauce, con la frontera aceptada. (`Bench_IsTheMarginOverTheChannel`, `IsDry_AcceptsTheBoundary`)
- [x] CA-07a y CA-07b: charca alcanzable, más honda que el cauce y unida a él. (`Pond_IsReachableAndSurroundedByTheValleyBottom`, `Pond_IsDeeperThanTheChannelAndJoinedToIt`)
- [x] CA-09c con radios de 30 y 150 m. (`ExtremeRadius_StillFitsInTheTerrace`)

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
- src/Simulation/MapGeneration/ValleyProfile.cs (límites del escarpe y de la ladera; 6 de 6)
- tests/Simulation.Tests/MapGeneration/StartZoneTests.cs

## Decisiones propias
1. `[PREGUNTA: aplicada la recomendada]` El tramo recto del cauce junto al vértice se alarga hasta cubrir la charca (~310 m en vez de los 200 m de `tec_channel_straight_apex_length_m`): con 200 m el cauce podía cortar la charca. Se deriva de los datos en `StartPond.ChannelData`, sin tocar `data/`.
2. `[PREGUNTA: aplicada la recomendada]` La charca está aguas abajo del vértice, con el ancho de un meandro (`meander_width_m`) y paredes con la pendiente `tec_target_scarp_slope_deg`; la conexión baja recta desde el extremo del arco más cercano al vértice.
3. `[PREGUNTA: aplicada la recomendada]` El margen «de una celda» de ADR-0009 D4 no se aplica como distancia fija: los límites del disco se comprueban sobre el centro de la celda elegida, así el ajuste a la rejilla no saca el disco de la terraza. Con una celda más, el inicio se pasaba de `w_inicio` (CA-05e).
4. `[PREGUNTA: aplicada la recomendada]` Del afloramiento de inicio solo se fija el sitio: el centro de la ladera más cercana, en la perpendicular del inicio y en su orilla. La forma y el volumen son de la 013.
5. El rellano no cambia alturas: es la propia superficie de la terraza 1 (caída `min_drainage_slope_deg`), marcada como pieza.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~StartZoneTests"` — 14 de 14 fallan con `System.NotImplementedException: The method or operation is not implemented.` (`MapSkeleton.Start`/`Bench`, `StartPoint.Nearest`, `StartBench.Covers`/`IsDry`).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Presentation 641/641; Simulation 5700/5701. El único fallo, `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` (30 s de reloj), es ajeno a la historia y pasa solo (29/29 de su clase). `dotnet format --verify-no-changes` sin cambios. Soak aplazado (sin SimCli).

Dos ajustes de los tests tras el rojo, los dos para ceñirlos a `pruebas.md`: la distancia al eje admite media diagonal de celda (ADR-0009 D9) y el radio de la curva se mide en el vértice (celdas contiguas, +2 %) y no sobre 100 m.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: StartPoint, StartBench, StartPond, MapSkeleton, ChunkRelief, ValleyProfile
1. `StartPoint.Cell` pasa de 30 líneas — Consecuencia: ninguna — Propuesta: descartar.
2. `Run_WholeBattery_FitsTheTimeBudget` falla con la suite completa en una máquina cargada — Consecuencia: rojos falsos en el hook de fin de sesión y al integrar — Propuesta: deuda (disparador: segunda vez que falle al integrar).
3. `MapSkeleton` rellena la zona de inicio después del constructor (`null!`) — Consecuencia: ninguna mientras solo lo construya `Build` — Propuesta: descartar.

## Dependencias
- Depende de: historia 008
- Desbloquea: historias 010 a 013

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 4 de 4 · **Desviaciones**: soak aplazado (no existe SimCli) · **Evidencias**: `StartZoneTests`; test `7aaff631` antes que feat `b9b77544`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó, APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-396 (las sugerencias 1 y 3 se descartan)

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]` donde la llevan: pendientes de que el usuario las confirme; no bloquean.
