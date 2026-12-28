# Historia 048: No se pone un acopio bajo una pasarela hecha

> **Épica**: montaje (`production/epics/montaje.md`); la lanza [pasarelas](../../epics/pasarelas.md) · **MVP**: sí
> **Estado**: Implementada
> **Capa**: Base · **Tipo**: Integración · **Estimación**: S
> **Origen**: hallazgo P1 de la pasarela (`hallazgos-abiertos.md`).
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), regla 5 · **ADR**: ADR-0029 D3 (aprobado)
> **Rama**: sesion/r1084-acopio-pasarela · **Última actualización**: 2026-12-28

## Criterios de aceptación
- [x] En la partida montada, colocar un acopio que toque una celda bajo el tablero de una pasarela hecha se rechaza con `StockpileRejections.FootbridgeOverhead`.
- [x] Junto a la pasarela, sin celdas bajo el tablero, el acopio se coloca.
- [x] Una zanja cuyo acopio de tierra caería bajo el tablero elige otro sitio o se rechaza con el mismo motivo; el test dice cuál de las dos hace hoy la colocación. **Elige otro sitio**: la orden termina y ningún montón queda bajo el tablero.
- [x] Lo que ya respondía el puerto de obstáculos (edificios, almacenes) se sigue respondiendo.
- [x] Guardar, cargar y continuar da el mismo hash.

## Archivos (3; hasta 4)
`src/Simulation/Session/`: `FootbridgeStockpileObstacles.cs` (nuevo; añade `Footbridge` sobre `IStockpileObstacles` leyendo `IRoadDecks`), `SessionTerraforming.cs` y `SessionWorldSystems.cs` (lo componen).

## Decisiones
- `[PREGUNTA: aplicada la recomendada]` Cuenta toda pasarela viva, no solo la hecha: también la confirmada sin empezar y la que está en obra, porque un tablero ya no puede tenderse sobre un acopio y un acopio no debe llegar bajo uno que viene de camino. La cancelada no cuenta.
- Las celdas «bajo el tablero» son las mismas que se comprueban al tender la pasarela sobre un acopio (`RoadPlanSurface.Strip`).

## Dependencias
031a.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.

## Evidencias
**Fallo inicial** — `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionFootbridgeStockpileTests" -m:1`: 7 fallan, 8 pasan (los vecinos del tablero y lo que ya respondía el puerto).
```
Place_UnderABuiltFootbridge_IsRejectedWithFootbridgeOverhead(x: 12, 16, 19)  Expected: ReasonCode { Id = 4 }  Actual: ReasonCode { Id = 0 }
Place_WithOneCellOfSeveralUnderTheDeck_IsRejected                            Expected: ReasonCode { Id = 4 }  Actual: ReasonCode { Id = 0 }
Place_UnderAFootbridgeNotBegun_IsRejected_AndAcceptedOnceItIsDeleted         Expected: ReasonCode { Id = 4 }  Actual: ReasonCode { Id = 0 }
AGameWithAFootbridge_SavedLoadedAndContinued_RefusesAlikeAndGivesTheSameHash Expected: ReasonCode { Id = 4 }  Actual: ReasonCode { Id = 0 }
ATrench_WhoseStockpileWouldFallUnderTheDeck_MakesItOnAnotherCell             Assert.All() Failure: Assert.False() Expected: False Actual: True
```

**Verde final** (2026-12-28):
- Historia: `SessionFootbridgeStockpileTests`, 16 de 16 (tras quitar los `using`).
- Rápidas (`dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`, sobre `b6f2a29f6`): Presentation 3501 de 3501; Simulation 11219 pasan, 1 omitido, 0 fallan.
- Lentas en Release: `Tests.Session` 36 de 36; `Tests.SimCli` 30 de 30.
- Hash con río, `--seed 1 --days 1`: día 1 12:00 `d0dd847bbbbb5eac` (el esperado), 24:00 `52eada2e84f6e527`.
- `dotnet format --verify-no-changes` en los archivos tocados: sin cambios. `comprobar-antes-de-revisar.ps1`: premisas y documentos sin avisos; sus 3 `using` sin uso, quitados en `4f5a03056`.
- `comprobar-deuda.ps1`: ninguna deuda EXACTA; las 9 de CARPETA no ven cumplido su disparador con este cambio.
- Soak: no pasado en esta sesión.

## Revisión de código
Autorrevisión de la sesión; **pendiente la revisión independiente** (es simulación).
- Arquitectura y determinismo: sin Godot, sin estado propio ni guardado nuevo; recorre `SectionIds` de la red.
- El rechazo se compone sobre el puerto del anfitrión, que responde primero.
- Coste: cada pregunta recalcula la franja de cada pasarela viva (el puerto pide no guardar nada). Sin medir.
