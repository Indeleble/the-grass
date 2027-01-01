# Historia 037: La generación entrega la línea central del cauce con su orilla

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Lista
> **Capa**: Base · **Tipo**: Lógica · **Estimación**: S
> **Rama**: historia/generacion-037-linea-central-del-cauce
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24
> **Origen**: primera parte de [hidrología 047](../hidrologia/historia-047-inundacion-montada-en-la-partida.md) (CA-H047-1). La necesita [hidrología 033a](../hidrologia/historia-033a-cierre-del-dia-y-montaje-del-suelo.md).
> **Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobada), regla 14 y dependencia de generación (línea central del cauce); `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobada), regla 2 · **ADR**: ADR-0009 (aprobado), D11
> **Cambia la simulación**: solo añade un dato derivado a la entrega. El valle y sus hashes no cambian.

## Defecto comprobado en el código
`MapGeneration/TerrainHandOff.cs` (`StaticWaterOf`) entrega las celdas del cauce, no su línea ordenada. La generación la tiene (`skeleton.Channel.Line`) y no la pasa; `AquiferReaches` pide al menos dos puntos.

## Criterios de aceptación
Primero se deja la firma (`InitialStaticWater.ChannelLine`, vacía por defecto) para que los tests compilen y fallen por aserción.

- [ ] CA-H037-1: `TerrainHandOff.Of(valle).StaticWater.ChannelLine` tiene un punto por cada vértice de `skeleton.Channel.Line`, en el mismo orden (aguas arriba primero), en milímetros enteros redondeados como las alturas. Hoy falla: está vacía.
- [ ] CA-H037-2: la orilla de cada punto es el fondo del cauce en ese vértice más la profundidad del cauce (`ChannelElevationAt(i)` + `ChannelDepthM`), en unidades de `Elevation`.
- [ ] CA-H037-3: no hay dos puntos seguidos en la misma posición, y con las posiciones y las celdas de cauce y charca de la entrega se construye `AquiferReaches` sin error.
- [ ] CA-H037-4: dos generaciones de la misma semilla dan la misma línea; los tests de hash del valle siguen en verde sin cambiar valores ni `GeneratorVersion`.

## Notas de implementación
- La línea se deriva de la semilla y no se guarda, como el resto de `InitialStaticWater`. La partida ya la lee por `Request.Terrain.StaticWater`; no hace falta tocar `Session`.
- `World/Terrain` no referencia `Water` (la dependencia va al revés): el punto de la entrega es un registro propio, `InitialChannelPoint(Mm2 Position, Elevation Bank)`. Quien lo consume lo convierte a `ChannelBankPoint`. `[PREGUNTA: aplicada la recomendada]`
- La profundidad sale de los datos de generación que ya recibe `StaticWaterStep`; no hay valores nuevos en `data/`.

## Fuera de alcance
- El acuífero en la partida (hidrología 033a) y la inundación (hidrología 047).
- La garantía de lectura del hilo de agua a distancia (pregunta 5 de la especificación de hidrología).

## Archivos (3)
- `src/Simulation/World/Terrain/InitialStaticWater.cs`
- `src/Simulation/MapGeneration/StaticWaterMap.cs`
- `src/Simulation/MapGeneration/TerrainHandOff.cs`
- Test: `tests/Simulation.Tests/MapGeneration/ChannelLineHandOffTests.cs` (nuevo)

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 007, 015, 018 (hechas).
- Desbloquea: hidrología 033a y 047.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
