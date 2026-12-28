# Revisión previa: sesion/r1060-veg038 (historia vegetación 038, zanja, presa y verano seco)

> **Fecha**: 2026-12-28 · **Revisor**: r1063-previa-r1060 (primera pasada, hasta `4b0bea356`) y r1066-repaso-r1060 (repaso de `4b0bea356..1446d797c`), solo lectura, Opus

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (`19440cf43`, `d55324a8f`, solo test y ficha): el hallazgo 3 queda cerrado como describe su sección; `VegetationSoakTests` 4 de 4 en Release según la sesión. Lo que sigue es el repaso anterior.

Los dos hallazgos de la primera pasada están cerrados. El repaso abre uno menor (el 3), que es también la deuda: CA-40 necesita el verano sin río.

## El dato para el usuario
**Con el caudal del juego, la orilla no pierde franja verde en verano: 10 m → 10 m** (0 m), con cauces de 2 y de 4 m. Sustituye al «10 m → 0 m» anterior, que era un efecto del caudal mal puesto. Ya se puede usar para la pregunta 17 de la épica, con dos límites: no incluye la avenida de primavera y es un cauce recto de prueba, no el valle real (lo recoge la 039).

| Ancho | Calado medido, primavera / verano | Manning (primera pasada) |
|---|---|---|
| 2 m | 47 / 11,3 cm | 52,9 / 11,7 cm |
| 4 m | 26,6 / 7,4 cm | 31,2 / 7,5 cm |

- En verano coincide con el cálculo. En primavera sale entre un 11 y un 15 % menos: el cálculo cuenta el roce de las paredes, y es probable que el desagüe libre, a unos 360 m, rebaje algo la lámina. No cambia la conclusión.
- Todos los calados de verano superan los 5 cm visibles; el de 4 m, por 2,4 cm.

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: sin problemas. `git diff --check`: limpio. Árbol de la rama: limpio.
- El repaso solo cambia `MvpScenariosTests.cs` y la ficha; nada de `src/` ni `data/`. No se ha compilado ni pasado ningún test (encargo): los resultados son los de la ficha.

## Hallazgos
1. **[SERIO] El agua de los tests entraba sin el factor de calendario. CERRADO** (`fe606ca8a`).
   - `TestRiver.Flow` (`MvpScenariosTests.cs:398-414`) multiplica por `Calendar.Factor`, hecho con los datos de `data/game/time`, sin un 6,09 a mano. Es la misma cuenta que `RiverInflow.UnitsOfAStep` en año normal. El río y la presa pasan los dos por ahí.
   - El desborde se mide desde el cauce (`:179-185`), como se pidió. Solo mira la fila 60, pero las 2401 celdas verdes del año 10 son las de dos franjas de 10 m a lo largo de las 240 filas (2400): tampoco se ve desborde en el resto.
   - La presa sigue en 108 celdas y es creíble: sin muro el agua no sale del cauce, y con muro el embalse ya se llenaba hasta la coronación con el caudal anterior.
2. **[MEDIO] La ficha daba por válido el dato erróneo. CERRADO** (`1446d797c`).
   - Tabla rehecha, caudales anotados y la línea que desmentía la estimación, quitada. Dice que el año 10 repite el río y que la avenida no está medida.
3. **[MENOR] CA-40 solo pone a prueba la hierba seca por un efecto del borde del mapa. ABIERTO.**
   - **Dónde**: `tests/Simulation.Tests/Vegetation/VegetationSoakTests.cs:63` (fotos) y `:86` (`mostDry > 0`); ficha, líneas 94 y 120.
   - **Qué pasa**: la única hierba que se agosta está junto al desagüe, que baja la lámina: 1 celda de unas 2400 con el cauce de 2 m y 20 con el de 4 m. En la orilla normal la seca vale 0 los cinco años y H_ef casi no se mueve.
   - **Escenario**: un ajuste pequeño del caudal, del solver o de los 5 cm visibles deja esa celda mojada y el test falla sin que la hierba tenga un defecto. Al revés, un error al agostar y reverdecer la ribera año tras año no se vería aquí.
   - **Por qué es menor**: los rangos se cumplen, y otros tests cubren partes: `DrySummer_…` (un verano sin agua) y `Year_WithRainSummerAndWorks_…` (un año con humedad al azar). Falta la repetición durante varios años.
   - **Arreglo**: ver la sección siguiente.

## ¿Basta la prueba de CA-40? No: hay que añadir el verano sin río
Cumple la letra del criterio (nada sale de su rango), pero casi no lo pone a prueba. Es barato, en el mismo test y sin más tiempo de ejecución:
1. En los años 2 y 4, usar en verano una foto sin agua (`new int[TestRiver.Shape.CellCount]`) en lugar de `river.Summer`; los años 1, 3 y 5 siguen con el río normal. Es el caso límite del año seco del juego, que corta el río en verano (`RiverInflow.FactorOf`), aunque hoy todos los años son normales.
2. Cambiar `mostDry > 0` por una aserción sobre la orilla en `TestRiver.MeasuredRow`, lejos del desagüe: al acabar cada verano sin río, las celdas que estaban verdes tienen hierba seca, y la del año 4 es mayor que la del año 2.
3. Escribir antes la aserción: con las fotos actuales falla (allí la seca es 0), y ese es el fallo inicial.
4. En la ficha, corregir las líneas 94 y 120 y anotar el fallo inicial y la medida.

No hace falta en `Banks_…` (año 10): su criterio pide un río que se repite. Tampoco en el dato de la franja, que es el del año normal.

## Criterios contra tests
| Criterio | ¿Lo comprueba de verdad? |
|---|---|
| Zanja, verano seco, CA-38 (hierba) | Sí. No usan caudal; sin cambios desde la primera pasada. |
| Presa y celdas a 12 m o más | Sí, ahora con el caudal del juego. |
| Franja en verano | Sí: medida con el caudal del juego. |
| Año 10 | Sí en su forma: solo dice que la hierba no deriva, y la ficha lo aclara. |
| CA-40 (hierba) | Los rangos, sí; la hierba seca, casi nada (hallazgo 3). |

## Para la principal
- La rama espera al hallazgo 3. Cabe en la vía corta (solo test y ficha, unas 20 líneas): la sesión pasa `VegetationSoakTests` en Release y la principal repasa el diff.
- Al integrar, `production/epics/vegetacion.md`, pregunta 17: cambiar la estimación «sin medir» por la medida (0 m perdidos) y preguntar al usuario. El verano no se nota en la orilla del río en un año normal.
