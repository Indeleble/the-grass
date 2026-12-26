# Revisión previa: r873-ficha-146 (2026-12-26)

**Es una autorrevisión.** La misma sesión que corrigió la ficha la ha revisado: no es la revisión independiente de la norma del 2026-12-19, y no ha intervenido ningún agente `qa-tester`. La principal decide si basta para una rama que solo toca documentos de `production/`.

## Qué se revisó
La ficha 146 contra `RoadFootprints.cs`, `RoadNetwork.Split`, `BuildRoadHandler`, `SplitSectionHandler`, `ClosingSurroundings`, `ClosingBatters`, `AutomaticStockpileGround`, `SessionRoads`, `SessionRoadRules` y los tests actuales. Sin compilar ni ejecutar tests.

## Hallazgos sobre la ficha original (todos corregidos en la rama)
| Gravedad | Hallazgo | Corrección |
|---|---|---|
| serio | El CA-H146-4 no nombraba test, y el arnés de `CancelClosingTests` usa `NoRoads`: un test con un doble de `IRoadFootprintReader` pasaría sin el arreglo | CA-H146-5 exige `RoadFootprints` y red reales, con la geometría y el resultado esperado |
| medio | El CA-H146-2 pedía «los mismos sitios que antes de cortarlo»: antes salían también los taludes del encargo, así que no se podía cumplir | CA-H146-4 lo limita a la franja |
| medio | Ningún criterio pasaba por quien corta de verdad (`BuildRoadCommand`) | CA-H146-4 en `SessionRoadWorkTests` |
| menor | El CA-H146-1 juntaba huella y cota, y no decía qué estados probar | CA-H146-1 y CA-H146-2 separados |
| menor | El defecto omitía el segundo lector de `At` (montones automáticos) | Añadido |
| menor | La partida no rellena `Footbridge`: la regla de pasarelas solo se prueba con reglas de test | Anotado en «Notas» |

## Comprobaciones
- Archivos de producción: 2 (`RoadFootprints.cs`, `SessionRoads.cs`), dentro de 5.
- Versión del manifiesto (2026-12-12b): vigente.
- Los escenarios de los CA-H146-4 y CA-H146-5 salen de leer el código; no se han ejecutado. Los confirmará el **Fallo inicial** de `/dev-story`.
- `tools/validar-docs.ps1` y `tools/comprobar-epicas.ps1`: el resultado va en el informe de la sesión.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
