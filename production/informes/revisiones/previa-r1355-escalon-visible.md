# Revisión previa: r1355-escalon-visible (caminos 043, PJ-11)

Revisión independiente, 2027-01-01 (sesión r1358). Diff leído: `main...sesion/r1355-escalon-visible` (3 commits).

Commit revisado: b4b61694b6bce4703675d9cc18424ee50b60e5ed
Veredicto: APROBADA
Hallazgos abiertos: 0

Repaso corto de la principal (2027-01-01): el hallazgo era solo de documentos; CA-H042d-9 escrito en `main` y la fila del 26 % de la 043 se añade al integrar.
Deuda solucionable pendiente: 0

El código y el test están bien. Falta solo texto en las fichas 042d y 043.

## Hallazgo
1. **Medio. Los segundos caminos perdidos no tienen destino en la 042d.** `hallazgos-abiertos.md` (PJ-11) y la ficha 043 («Destino propuesto: caminos 042d») remiten a ella, pero la rama no la toca y en `main` tampoco dice nada del extremo a 0,5 m. Sus criterios no lo cubren: las cifras de CA-H042d-2 y las 49 parejas de CA-H042d-6 son con el extremo a ras, y CA-H042d-6 deja fuera el extremo alto al 10 %, donde a 0,5 m se pierden 51.
   **Escenario:** quien haga la 042d cumple todos sus criterios y el jugador sigue sin poder trazar esos caminos.
   **Arreglo (solo documentos):** la sesión tiene que reclamar `production/stories/caminos/historia-042d-*`, o lo escribe la principal. Añadir:
   - Los criterios 2 y 6 se prueban también con los extremos a la altura de `default_footbridge_end_height_m`, y el 6 también en el extremo alto al 10 %.
   - Cifras de partida de la tabla de abajo, con las 46 parejas buenas que dejan de construirse (29 al 10 %, 17 al 20 %). Ejemplo para el test, al 10 %: nodo (24000, 33000), tablero a 30°, un camino recto hacia atrás (180° respecto al tablero) y el segundo a 135°.
   - El escalón de 0,076 m al 26 % con un solo camino.
   - En la ficha 043, la fila del 26 %, que no está: se construyen 126 → 31 y la tierra máxima sobre el tablero sube de 0,217 a 0,259 m.

## Lo que se pidió comprobar
- **Misma altura que la herramienta: sí.** El test lee `DefaultFootbridgeEndHeightM` de `data/` con `BaseGameContent.DrawingTool`, igual que `ValleyTools.cs:163-166`.
- **Mismo camino: sí, salvo el clic.** Usa `FootbridgeDrawing.Over`, `PlanStroke`, `RoadPlanAssembler`, `RoadPlanEvaluator` y `BuildRoads.CommandOf`, como `PlanConfirmation.cs:201`; tipos y anchos salen de las reglas, como en `PlanGhost.cs:255-262`. Monta el trazo a mano en vez de pasar por `ToolPlan`, que copia los mismos tres valores (`ToolPlan.cs:401-403`). Mide la malla que se dibuja (`FootbridgeMesh`), y el suelo con la misma interpolación que `TerrainHeightSampler`.
- **Otro valor distinto: no.** Las copias de 0,5 m o 500 mm están en `tests/Presentation.Tests/Tools` (coinciden con `data/` y prueban el trazo, no el terreno) y en `DrawingToolDataTests`, que fija el dato. Los `FootbridgeAccess*` de la 043 siguen probando el extremo a ras a propósito, y la ficha lo dice.

## Medida propia
Sonda temporal, ya retirada, con el `AccessRamp.cs` de `main` y el de la punta. Tablero de 8 m, los 4 nodos y 4 direcciones del test. Tierra medida sobre el eje del tablero.

**Un camino en el extremo alto** (a 180°, 135° y 90° del tablero; 48 casos por celda). Se construyen todos en las dos versiones, sin tierra sobre el tablero. Escalón máximo en metros, antes → ahora:

| Altura del extremo | 10 % | 20 % | 26 % |
|---|---|---|---|
| 0,25 m | 0,050 → 0,000 | 0,100 → 0,000 | 0,153 → 0,076 |
| 0,5 m | 0,050 → 0,000 | 0,100 → 0,000 | 0,157 → 0,076 |
| 1 m | 0,072 → 0,047 | 0,100 → 0,035 | 0,157 → 0,079 |

A ras dan lo mismo las dos, pero la mitad de los casos no se pudo medir: la sonda no llegó a tener pasarela y no se ha mirado por qué.

**Dos caminos en el extremo alto a 0,5 m, primera obra hecha** (320 parejas por fila). «Buena»: 0,05 m de escalón o menos y nada de tierra.

| Caída | Se construyen | Buenas | Tierra máxima (m) | Se pierden / de ellas buenas | Se ganan |
|---|---|---|---|---|---|
| 10 % | 183 → 145 | 84 → 127 | 0,070 → 0,042 | 51 / 29 | 13 |
| 20 % | 147 → 69 | 49 → 53 | 0,140 → 0,124 | 89 / 17 | 11 |
| 26 % | 126 → 31 | 0 → 0 | 0,217 → 0,259 | 104 / 0 | 9 |

Coincide con la ficha al 10 y 20 %. Apoya la recomendación: se construyen menos, pero más quedan bien. Otras 4 al 10 % y 4 al 20 % se siguen construyendo y dejan de quedar bien.

## Código y comprobaciones
- `AccessRamp.cs:112-127`: aritmética entera y determinista. `Math.Clamp` no puede fallar: detrás del extremo alto la línea nunca baja de su cota. Test antes que el arreglo; la sonda repite los fallos anotados (0,157 y 0,100 m).
- `Roads` en Release con lentas: 2213 pasan, 1 omitido, 0 fallan. Premisas, historia, documentos y tests aflojados: sin avisos. Deuda EXACTA: ninguna. No repetido: rápidas, `Session`, `SimCli` y hash.
- Pendiente, no es hallazgo: el usuario acepta la pérdida y ve la captura nueva; la principal pasa soak y batería.
