# Historia 048: No se pone un acopio bajo una pasarela hecha

> **Épica**: montaje (`production/epics/montaje.md`); la lanza [pasarelas](../../epics/pasarelas.md) · **MVP**: sí
> **Estado**: En curso
> **Capa**: Base · **Tipo**: Integración · **Estimación**: S
> **Origen**: hallazgo P1 de la pasarela (`hallazgos-abiertos.md`).
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), regla 5 · **ADR**: ADR-0029 D3 (aprobado)
> **Rama**: sesion/r1084-acopio-pasarela · **Última actualización**: 2026-12-28

## Criterios de aceptación
- [ ] En la partida montada, colocar un acopio que toque una celda bajo el tablero de una pasarela hecha se rechaza con `StockpileRejections.FootbridgeOverhead`.
- [ ] Junto a la pasarela, sin celdas bajo el tablero, el acopio se coloca.
- [ ] Una zanja cuyo acopio de tierra caería bajo el tablero elige otro sitio o se rechaza con el mismo motivo; el test dice cuál de las dos hace hoy la colocación.
- [ ] Lo que ya respondía el puerto de obstáculos (edificios, almacenes) se sigue respondiendo.
- [ ] Guardar, cargar y continuar da el mismo hash.

## Archivos (2; hasta 4)
`src/Simulation/Session/` (la raíz que compone los puertos y un archivo nuevo que añade `Footbridge` sobre `IStockpileObstacles` leyendo `IRoadDecks`).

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
