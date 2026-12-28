# Revisión previa: sesion/r1060-veg038 (historia vegetación 038, zanja, presa y verano seco)

> **Fecha**: 2026-12-28 · **Revisor**: sesión r1063-previa-r1060 (solo lectura, Opus) · **Diff**: `main...sesion/r1060-veg038` (`4bcf9c493` test en rojo → `3217322b6` test en verde → `4b0bea356` docs)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 2

La deuda son los mismos dos hallazgos; se arreglan en la rama, en los dos archivos de test y la ficha.

## El dato para el usuario
**Es un efecto del cauce de prueba, no del juego:** el test mete 0,06 m³/s en primavera y 0,006 en verano, y el juego multiplica esos valores por el factor de calendario (487/80 = 6,09) y mete 0,365 y 0,0365; con ese caudal el verano da unos 9 cm (7,5 a 12 según el ancho), por encima de los 5 cm visibles, así que la orilla **no debería perder la franja**. No debe darse al usuario el «10 m → 0 m».

| | Cauce de prueba | Valle del juego |
|---|---|---|
| Caudal primavera / verano | 0,06 / 0,006 m³/s | 0,365 / 0,0365 m³/s |
| Pendiente | 0,0006 | mínima 0,0005 (`min_channel_gradient`) |
| Ancho × hondo | 2 o 4 m × 0,5 m | 3 × 0,5 m, en celdas de 2 m |

Calado por Manning (n = 0,035, pendiente 0,0006), en cm, primavera / verano:

| Ancho | Caudal del test | Medido en el test | Caudal del juego |
|---|---|---|---|
| 2 m | 16,0 / 3,9 | 15 / 3,8 | 52,9 / 11,7 |
| 3 m | 12,2 / 3,0 | — | 38,4 / 9,0 |
| 4 m | 10,2 / 2,5 | 10 / 2,5 | 31,2 / 7,5 |

- La fórmula reproduce lo medido por el test: la pendiente y el ancho son razonables, y la diferencia es el caudal.
- En el valle real de primavera se midió más calado que con Manning, no menos: 0,51 m de media (`caudal-r710-2026-12-23.md`).
- El calado de **verano** con el caudal del juego es cálculo del revisor; no está medido, ni en el solver ni en el valle.

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: sin problemas. `comprobar-deuda.ps1 -Rama`: nada. `git diff --check`: limpio.
- `comprobar-premisas.ps1` no se ha pasado: solo mira `src/`, que la rama no toca. No se ha compilado ni pasado ningún test (encargo); los resultados son los de la ficha.

## Hallazgos
1. **[SERIO] El agua de los tests del río y de la presa entra sin el factor de calendario.**
   - **Dónde**: `tests/Simulation.Tests/Vegetation/MvpScenariosTests.cs:203` y `:205` (presa), `:369-372` (río) y `Flow`, `:389`. El juego lo aplica en `src/Simulation/Water/RiverInflow.cs:45`, con `game.Calendar.Factor` (`SessionWater.cs:104-105`).
   - **Qué pasa**: el río lleva 6,09 veces menos agua que el del juego. En verano queda bajo los 5 cm y para la hierba desaparece.
   - **A qué afecta**: el dato de la franja es falso para el juego; la presa, el año 10 y CA-40 se comprueban con un río que no es el de `data/` en la partida.
   - **Arreglo**: multiplicar el caudal por `Calendar.Factor` con los datos de `data/game/time` (o tomarlo de `RiverInflow`), no con un 6,09 escrito a mano, y volver a medir todo.
   - **Al arreglarlo, previsible**:
     - `VegetationSoakTests.cs:81` (`mostDry > 0`) fallará si ningún verano agosta nada. No basta con quitar la aserción: CA-40 necesita que la hierba seca se ponga a prueba, por ejemplo con un verano sin río. Es lo que hace el juego en año seco (`RiverInflow.FactorOf`), aunque hoy todos los años son normales (`AbsentYearType`).
     - `Banks_…` (año 10) pasará casi sin cambios de verdor. Sigue cumpliendo el criterio, que pide un río que se repite; la ficha debe decirlo.
     - Con 1 celda de ancho la primavera llega a unos 53 cm y desborda los 50 del cauce. La franja puede empezar más ancha y encoger en verano: hay que contarla desde el cauce y decir cuánto es desborde.
     - En la presa cambian las 108 celdas comparadas; se eligen solas, pero hay que anotar la cifra nueva.
2. **[MEDIO] La ficha presenta el dato como válido y desmiente una estimación correcta.**
   - **Dónde**: `historia-038-zanja-presa-y-verano-seco.md:94-104`, sobre todo la 103 («Contradice la estimación sin medir»), y las cifras de las líneas 87 y 91.
   - **Qué pasa**: la estimación de la línea 42 (35 y 9 cm) sí lleva el factor y coincide con la tabla de arriba. Con el dato actual, el usuario respondería a la pregunta 17 de la épica creyendo que el verano seca la orilla entera.
   - **Arreglo**: rehacer la tabla con la medida nueva, quitar esa línea y anotar el caudal usado.

## Criterios contra tests
| Criterio | ¿Lo comprueba de verdad? |
|---|---|
| Zanja | Sí. Sin agua en la zanja da 0 y falla (visto en el rojo). El erial se mira a 20 m o más. No usa caudal: no le afecta el hallazgo 1. |
| Presa | Sí en su forma: sin muro, `shore` sale vacía o su cobertura es 0, y falla. Caudal erróneo (hallazgo 1). |
| Celdas a 12 m o más | Sí, `ShoreOfThePool` lo exige en primavera y verano. Por eso el «25 % o menos» sin muro se cumple por construcción: es lo que pide el criterio, no un defecto. |
| Franja en verano | Mide, pero con el caudal erróneo (hallazgo 1). |
| Verano seco | Sí. Comprueba día a día que lo que pierde de verde pasa a seco, a la unidad, y que reverdece. La foto es fija: no le afecta. |
| CA-38 (hierba) | Sí. Sin agua da 0 y falla. No le afecta. |
| Año 10 | Sí en su forma; exige más de 0 y el 90 %. Caudal erróneo (hallazgo 1). |
| CA-40 (hierba) | Sí: recorre todas las celdas cada día y exige que haya hierba seca. Caudal erróneo (hallazgo 1). |

## Lo comprobado sin hallazgo
- El test va antes, con fallos por aserción y sin código de producción. Umbrales iguales a los de los criterios.
- Los parámetros de la hierba salen de `data/`. El solver usa n = 0,035 y pasos de 60 s, como el juego.
- El paso diario (6,0875 días naturales) sí lleva el factor de calendario; solo falta en el agua.
- Sin azar, fechas ni orden de `HashSet` que cambie un resultado. Las dos clases llevan `Slow`.

## Para la principal
- La rama no se integra hasta el arreglo y su repaso. Pregunta 17 de `production/epics/vegetacion.md:195`: no responderla con el dato actual.
