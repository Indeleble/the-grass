# Revisión previa: r1372-pasarelas-046 (caminos 046)

> Revisión independiente de solo lectura, sesión `r1375-revision-046`, 2027-01-01. Diff `main...sesion/r1372-pasarelas-046`, 4 commits.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 0
Commit revisado: 67abfdbe8324559b6b21c2825f5eed85e43009c2

El arreglo hace lo que promete: los bordes quedan apoyados y la tierra no pasa del tablero. El problema es su precio. Se pierden más segundos caminos de los que dice la ficha, sobre todo al dibujar en pausa, y el usuario decidiría la `[PREGUNTA]` con cifras equivocadas.

## Cómo se ha medido
Con una sonda temporal, fuera del repositorio, que usa las órdenes de la sesión, como `FootbridgeAsDrawnTests`, sobre `main` y sobre la rama: tableros de 4, 6, 8 y 12 m, 4 posiciones en la rejilla, 6 direcciones, caída a lo largo de 0 a 26 % y lateral de 0 a 20 %.

## Hallazgos

### M1 (medio, abierto): el segundo camino se pierde en más casos que los de la ficha
La ficha lo limita a pasarelas de 8 m en oblicuo **y** con caída lateral. También pasa alineadas, sin caída lateral y en llano. Casos que `main` acepta y la rama rechaza:

| Tablero | En pausa (las dos órdenes en el mismo paso) | Segunda orden un paso después de la primera |
|---|---|---|
| 4 m | 8 de 22 | 4 de 12 |
| 6 m | **160 de 258** | 8 de 56 |
| 8 m | 58 de 392 | 26 de 270 |
| 12 m | 0 de 432 | 0 de 96 |

- **En pausa es donde importa.** El jugador dibuja los dos caminos, ambos salen válidos en la vista previa y al reanudar el segundo se rechaza (`ResultChanged`); tiene que volver a dibujarlo. Con 6 m pasa en 18 de 24 casos en llano. Con 8 m: 2 de 144 sin caída lateral, 16 de 142 al 10 % y 40 de 106 al 20 %.
- **Con el juego en marcha afecta poco.** En todos los casos perdidos, la misma orden se acepta un paso después (60 s de juego). Construyendo uno tras otro no se pierde ninguno (576 de 576).
- **Nuevo en la rama:** 24 órdenes con la vista previa válida se rechazan al aplicarse un paso después; en `main`, ninguna.
- Los dos caminos en un solo plan se aceptan siempre (48 de 48). `main` ya rechazaba en pausa muchos casos de 4 y 6 m (410 y 174 de 432): la rama lo agrava, no lo crea.

**Causa:** el relleno ancho del primer extremo (`AccessRamp.cs:109`) ocupa celdas que necesita el segundo. La vuelta al relleno estrecho (`AccessRamp.cs:576-586`) solo actúa sobre la orden que se evalúa; la primera ya está puesta.
**No sobra relleno:** en los 36 casos perdidos en pausa con escalón medido, `main` deja de 0,136 a 0,211 m. Es una elección real entre escalón y orden simultánea.
**Arreglo:** corregir la ficha y la `[PREGUNTA]` con esta tabla, y que la decida el usuario antes de integrar. Si elige conservar los bordes, cambiar CA-H046-3 y convertir el test saltado en uno que fije lo aceptado (uno tras otro, y los dos en un plan). Si no, hay que evitar el solape en tableros de menos de 12 m.

### m1 (menor, abierto): las cifras del escalón que queda son cortas
La ficha da como máximo 0,054 m al 26 % y 0,052 m al 20 % con 10 % lateral. En otras posiciones hay 0,063 m al 20 % con 10 % lateral (extremo en 24 000/24 000, dirección 966/259) y 0,088 m al 20 % con 20 % lateral, por encima de los 0,08 m que admite el test. En esos dos casos el escalón es el mismo que en `main`: no empeora, pero tampoco mejora.
**Arreglo:** poner esas cifras en la ficha y en el comentario de `BorderFaults`.

### m2 (menor, abierto): la ficha dice que toda la deuda es de CARPETA
`comprobar-deuda.ps1` da una EXACTA: TD-497 (`RoadPlanEvaluator.cs`, esfuerzo M, ya con la historia herramientas-de-trazado 090). No hay que pagarla aquí; solo corregir la frase.

## Tierra y tablero
- Bordes, construyendo uno tras otro (576 casos): peor escalón de 0,211 a 0,088 m; por encima de 0,05 m en el extremo alto, de 312 a 28 casos; en el bajo, de 228 a 0.
- La tierra pasa del tablero como mucho 0,8 mm en todo su ancho, igual que en `main` y dentro del redondeo de 1 mm.
- Dos caminos en el mismo extremo, uno tras otro (288 casos): la rama acepta 36 que `main` rechazaba y rechaza 8 que aceptaba.

## Determinismo y hash
- `IsRefused` solo lee, y la vista previa y la orden pasan por el mismo código. Sin azar, reloj ni recorridos de diccionarios nuevos. `comprobar-premisas.ps1`: limpio.
- SimCli `--seed 1 --days 1`: día 1 12:00 = `535b9d6f9013378b`, sin cambio. Esa partida no construye pasarelas, así que no prueba el relleno nuevo; lo cubren los tests de `Roads`.
- Coste: una evaluación más de terraformación por trozo con pasarela (dos si vuelve al estrecho). No medido.

## Tests que cambian (`comprobar-tests-aflojados.ps1`)
- **Línea base de tamaños:** las dos cifras bajan (780 a 778 y 39 a 33). Más estricta.
- **CA-H042b-3:** admite media anchura más solo hacia los lados; a lo largo del tablero el límite no cambia. Lo exige CA-H046-1. Justificado.
- **Test saltado:** `AcrossAHillside_BothRoadsAreGivenAtOnce` cubre un solo caso, y el test de los bordes deja fuera la orden simultánea con caída lateral. Ninguno prueba 6 m ni la pausa: por eso no se vio M1.
- Tolerancia de 0,08 m: la que ya se usaba en el eje al 26 %, ahora también al 20 % con caída lateral (ver m1).

## Pruebas pasadas en el commit revisado (Release)
`Roads` rápidas 1967 y lentas 258; `Architecture` 590. Sin fallos. `comprobar-historia.ps1` y `validar-docs.ps1`: sin problemas.

## Pendiente, no es hallazgo
CA-H046-4: captura del extremo alto, que revisa el usuario.
