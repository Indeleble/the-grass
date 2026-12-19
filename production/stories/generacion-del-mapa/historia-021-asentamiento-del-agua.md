# Historia 021: Asentamiento del agua

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Partida (2026-12-17) en 021a, 021b y 021c
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: — (partida)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Por qué se partió
La ficha del 2026-12-10 listaba dos archivos de producción (`MapGeneration/IWaterSettling.cs` y `MapGenerator.cs`) para un puerto que ya no hace falta: la generación no llama a hidrología. Contrastada con el código el 2026-12-17:

| Pieza | Estado en el código |
|---|---|
| Método no explícito (ADR-0009 D13, ADR-0001 D12) | **Existe**: `WaterSettlingStart.Build(SettlingValley, SettlingRiver)` en `src/Simulation/Water/` (hidrología 009, hecha). Solo la llaman sus tests |
| Bucle de días y convergencia | **Existe**: `WaterSettlingRun.Run` (hidrología 010, hecha). Solo la llaman sus tests |
| Un día real del solver (`IWaterSettlingDay`) | **No existe**: ninguna clase de `src/` lo implementa (hallazgo 1 de la revisión de hidrología 010) |
| Cauce, charca, entradas y salidas del valle | **Existe**: `InitialTerrain.StaticWater`, lo rellena `TerrainHandOff` (generación 020). No hay que tocar `MapGeneration/` |
| Agua en la raíz de composición | **Montada y vacía**: `SessionWater.Mount` arranca con `new WaterState(shape)` (montaje 018) |
| Paso `Settlement` de la creación | **Neutro**: `AbsentSettlementStep`, que no hace nada; `SessionPorts` lo lista como sistema ausente `settlement` |
| Estados por celda al empezar (D60) | **Sin hacer**: `CellWaterStates.Evaluate` solo corre en el cierre diferido del día |

Entre el dueño del agua (`SessionWater`, `GameSession`) y el paso de la creación (cuatro archivos más) salen 7 archivos, y el día real del solver está bloqueado por otras cosas. De ahí las tres.

## En qué se partió
| Historia | Qué entrega | A quién | Criterios | Archivos | Estado |
|---|---|---|---|---|---|
| [021a](historia-021a-agua-asentada-en-la-raiz.md) | El agua de una partida montada puede empezar asentada con el método no explícito, con sus estados por celda evaluados | A la raíz (`GameSession`), sin conectar todavía | CA-19a, CA-19b, CA-28, D60 | 3 | Lista |
| [021b](historia-021b-paso-de-asentamiento-en-la-creacion.md) | La partida nueva con río empieza con el río lleno | Al orquestador de la creación (ADR-0024 D1), y por él a `Game` y a SimCli | CA-19a y CA-19b de punta a punta | 4 | Bloqueada (021a) |
| [021c](historia-021c-dias-del-solver-en-el-asentamiento.md) | Después del no explícito, días del solver hasta que el agua se estabiliza | Al paso de 021b | CA-19c | por contar | Bloqueada |

**El primer hito visible (D129) necesita 021a y 021b, no 021c**: ADR-0009 D13 admite «si no caben, solo el no explícito».

021a y 021b pueden ir encadenadas en una sesión (mismo módulo, comparten `Session/`; «Cadenas de historias»).

No se implementa nada desde esta ficha.
