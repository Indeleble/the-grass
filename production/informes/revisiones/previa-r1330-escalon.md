# Revisión previa: r1330-escalon (caminos 043)

Revisión independiente, 2027-01-01. Primera ronda (r1333) hasta `1a561252e`: 3 hallazgos. Primer repaso (r1341) hasta `4695e735c`: 2. Segundo (r1343) hasta `ca8bc53bf`: 2 y 1 deuda. Tercero (r1347) hasta `806aa25e3`: 2 menores. Este cuarto repaso (r1352-repaso-043) lee solo `806aa25e3..sesion/r1330-escalon`.

Commit revisado: b41875c68e1b11ae29326167fb1547f5b4d6a407
Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Hallazgos del tercer repaso
| Hallazgo | Estado |
|---|---|
| 1. Tierra sobre el borde del tablero si la ladera cae también de través | Cerrado en `894ab3380`, con test antes (`7e4ec2cc5`; la ficha anota 88 fallos, con su aserción) |
| 2. La 042d no obligaba a recuperar las parejas perdidas | Cerrado: CA-H042d-6 exige las 49, sin poder rechazarlas, con los dos ejemplos para el test |

Las rondas anteriores siguen cerradas.

## Medida propia
Prueba temporal, fuera de la rama, en las tres versiones: tablero de 8 m, 4 nodos, 4 direcciones, caída del 10, 20 y 26 % a lo largo. Un acceso (5 direcciones, los dos extremos) y uno en cada extremo (3 pares de direcciones, dos órdenes, primera obra hecha o sin empezar).

| Casos | Versión | Se construyen | Con tierra sobre el tablero | Escalón de más de 0,05 m |
|---|---|---|---|---|
| Un acceso, 5 y 10 % de través (1920) | Antes de la historia (`2eab80932`) | 1917 | 1122, hasta 0,089 m | 1197, hasta 0,157 m |
| | `806aa25e3` | 1920 | 983, hasta 0,047 m | 960, hasta 0,085 m |
| | Punta | 1920 | **0** | 960, hasta 0,088 m |
| Uno en cada extremo, 5 y 10 % de través (2304) | Antes de la historia | 2139 | 1774, hasta 0,308 m | 1015, hasta 0,166 m |
| | `806aa25e3` | 2259 | 1791, hasta 0,047 m | 367, hasta 0,085 m |
| | Punta | 2278 | **0** | 429, hasta 0,088 m |
| Sin caída de través (1056) | `806aa25e3` y punta | 1056 | 0 | 0 (0,001 m) |

El escalón es el del peor de los dos extremos, tenga acceso o no, y los pares de direcciones son otros: por eso los recuentos no coinciden con los de la ficha. Los máximos sí.
- Ningún trazado que quedara bien (sin tierra y con 0,05 m o menos) deja de construirse, ni respecto a `806aa25e3` ni respecto a antes de la historia.

## Casos límite que no son hallazgo
- **Escalón de hasta 0,088 m con un 10 % de través.** Sin ninguna obra ya hay 0,077 m, porque el borde alto del tablero es el que toca el suelo. Frente a `806aa25e3`, quitar la tierra sube el máximo 0,003 m, y 12 casos que quedaban bien pasan de 0,05 m. Frente a antes de la historia, ninguno que quedara bien pasa de ese límite. Tiene criterio y cifras: CA-H042d-8.
- **Segundos caminos rechazados al 26 % con la primera obra sin empezar** (14 según la ficha): también en CA-H042d-8.
- **Tableros de 5 m con caída de través** (un acceso): sin tierra (en `806aa25e3`, 1030 casos de 1920). Con el 5 % de través, 30 casos pasan de 0,05 m, hasta 0,21 m (25 en `806aa25e3`, con el mismo máximo; 363 y 0,64 m antes de la historia). Los 5 nuevos son una sola ladera: nodo (24300, 33900), 45°, 26 %, de 0,040 a 0,073 m. Lo trato como el límite de los tableros cortos y empinados que el usuario aceptó en la 042b (2026-12-31). CA-H042d-8 solo da cifras de 8 m: conviene que la 042d mida también 5 m.
- Con un 20 % de través, que la historia no mide, quedan 32 casos con 0,0011 m de tierra, en el redondeo de 1 mm del test (en `806aa25e3`, hasta 0,093 m).

## Código leído
- `Bearing`, `HeightAtAHigherEnd`, `HeightsAtALowerEnd`, `RoomAt`, `CellsAtTheEnd`, `Across`, `GiveWayAt` y `Share`: sin hallazgo. Todo en enteros; las celdas van en orden fijo y los diccionarios solo se consultan: sin riesgo para el determinismo.
- En `Bearing`, las celdas vecinas solo se excavan, nunca se rellenan; las de apoyo ceden las últimas, como dice la ficha.
- `SideFallTolerance` (0,09 m) solo se aplica al 10 % de través, es de los tests nuevos y CA-H042d-8 obliga a bajarla a 0,05 m. El test de un camino en cada extremo deja fuera, con comentario, el 26 % con la primera obra sin empezar.

## Filtro y pruebas
- Compilación de `Simulation.Tests` en Release sobre la punta: 0 avisos.
- `Roads` en Release con las lentas: 2208 pasan, 1 omitido, 0 fallan.
- Lentas de `SimCli` en Release: 30 pasan.
- Lentas de `Session` en Release: 39 pasan y 1 falló, `SessionVegetationCostTests.ADayOfTheGrass_InAGameOfFourKilometres_FitsItsTime` (mediana de 82 ms, límite 20). Mide tiempo, la rama no toca la hierba y había otros procesos `dotnet` en marcha: causa probable, la carga. Repetida sola dos veces, pasa: 12 y 10 ms. No se repitió la tanda entera.
- `comprobar-premisas`, `comprobar-historia`, `comprobar-tests-aflojados` (desde `806aa25e3`) y `validar-docs`: sin hallazgos.
- `comprobar-deuda`: una EXACTA, TD-497 (M), por `RoadPlanEvaluator.cs`, con historia herramientas-de-trazado 090. El resto, CARPETA.
- No repetido, tomado de la ficha: rápidas de la solución y hash con río.

## Pendiente que no es hallazgo
- Captura en el juego revisada por el usuario: la ficha ya lo dice.
- `production/epics/caminos.md`: la principal actualiza el estado de la 043 (sigue `Lista`) y el bloqueo de la 042d (la 042b ya está integrada).
