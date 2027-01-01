# Revisión previa: r1330-escalon (caminos 043)

Revisión independiente, 2027-01-01. Primera ronda (r1333) hasta `1a561252e`: 3 hallazgos. Primer repaso (r1341) hasta `4695e735c`: 2. Segundo repaso (r1343) hasta `ca8bc53bf`: 2 y 1 deuda. Este tercer repaso (r1347-repaso-043) lee solo `ca8bc53bf..sesion/r1330-escalon`.

Commit revisado: 806aa25e3043475b51aa9fde01ab5ff8ea644ebe
Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

## Rondas anteriores
| Hallazgo | Estado |
|---|---|
| Ronda 1 (3) y primer repaso (2) | Cerrados |
| Repaso 2: 1, el acceso del extremo bajo abre escalón en el alto | Cerrado en `eb5e72d12`, con test antes (`41082117e`, fallo de aserción). Incluye 30°, 45° y el llano detrás del extremo bajo |
| Repaso 2: 2, dos frases falsas de la ficha | Cerrado: cifras rehechas en la 043 y la 042d |
| CA-H042d-7 (borde a 30°) | Bien retirado: con un camino por extremo ya no hay tierra a 30° en ladera alineada |

## La cifra del informe: 84 -> 49 parejas en el extremo bajo al 26 %
**Es correcto; no es una regresión que haya que arreglar en esta rama.** Repetido con una prueba propia, mismas cifras (320 parejas por fila, primera obra hecha):

| Extremo bajo | Se construyen | Quedan bien | Bien antes y ahora no | Bien ahora y antes no |
|---|---|---|---|---|
| 20 % | 154 -> 193 | 69 -> 189 | 29 | 149 |
| 26 % | 84 -> 49 | 27 -> 46 | 21 | 40 |

«Bien»: los dos extremos a 0,05 m o menos del suelo y nada de tierra sobre el tablero. La ficha dice 28 al 20 %: la otra pareja se sigue construyendo, con 0,008 m de tierra.
- De las 78 que dejan de construirse al 26 %, 57 dejaban escalón o tierra sobre el tablero. Rechazarlas no pierde nada.
- Las 21 restantes sí son una pérdida real, sobre todo caminos de lado. Se rechazan todas con `ramp_too_steep` en el nodo. Invertir el orden solo salva 1, y trazarlas con la primera obra sin empezar, ninguna.
- Causa: antes el primer camino excavaba un rellano horizontal en el extremo, y la plataforma de la unión salía horizontal por casualidad. Ese rellano es el que abría el escalón de 0,10 m en el otro extremo. Ahora el terreno sigue la ladera, la plataforma también, y su borde se aparta del tablero más de lo que admite `StepsOffDecks`. Es el mismo rechazo que el extremo alto ya tenía.
- No se arregla aquí: recuperar el rellano devuelve el defecto que la historia corrige. Lo que falta es la plataforma a la cota del tablero (`RoadPlanJunctions.cs`), que es la 042d, CA-H042d-2 y 6. Ese archivo está cambiado en `sesion/r1021-056`, sin integrar.

## Hallazgos abiertos
1. **Menor. En una ladera que también cae de través, el acceso deja tierra sobre el borde del tablero.** `AccessRamp.cs`, `HeightAtAHigherEnd` y `HeightsAtALowerEnd`.
   - Ni los tests ni las cifras de la ficha lo miran: todas las laderas caen justo en la dirección del tablero, y en el juego casi ninguna lo hace. Incumple la regla 9 («en todo su ancho») y CA-H042b-2.
   - Escenario: nodo (25000, 33000), tablero al este de 8 m, caída del 26 % a lo largo y del 10 % de través, acceso de lado en el extremo bajo. El terreno pasa 0,0188 m del borde, en la punta. Sin acceso no lo pasa en ningún caso.
   - Medido: 752 casos con un solo acceso, caídas del 20 y 26 %, y del 5 y 10 % de través (el terreno, rebajado para que el tablero no lo corte).

   | Versión | Con tierra sobre el tablero | Máximo |
   |---|---|---|
   | Antes de la historia (`2eab80932`) | 291 | 0,074 m |
   | `ca8bc53bf` | 285 | 0,070 m |
   | Punta | 235 | 0,019 m |

   - La rama lo mejora, pero 24 casos son nuevos de `eb5e72d12`: acceso en el extremo bajo, tablero a 45°, hasta 0,0076 m.
   - Causa probable (leída, sin probar): las celdas de apoyo suben hasta el tablero y la vecina del lado de arriba, fuera de la franja, ya está por encima; en el borde, la media lo pasa. `RoomAt` ve esas vecinas, pero con sitio negativo solo deja de subir las celdas de delante (`under = 0`), no baja ninguna; en el extremo alto no se miran.
   - Qué hacer: test con caída de través en los dos extremos y ceder en las celdas de apoyo lo que pase el borde, sin salir de los 0,05 m de escalón. Si no cabe, demostrarlo con cifras y darle historia propia: la 042d trata de parejas y no lo recoge.
2. **Menor. El destino de las parejas perdidas no obliga a recuperarlas.** `historia-042d-…md`, CA-H042d-6.
   - Admite «o se rechaza con un motivo propio»: la 042d podría cerrarse con las 21 parejas del 26 % y las 28 del 20 % aún rechazadas, y no dice que antes se construían bien.
   - Qué hacer: añadir al criterio que esas 49 (extremo bajo, primera obra hecha, sin defecto en `ca8bc53bf`) vuelven a construirse, con dos ejemplos para el test: nodo (24000, 32000), tablero al este, los dos caminos de lado, al 20 y al 26 %.

## Comprobado y sin hallazgo
- `IsOver`, `LineBeside`, `HeightBeside`, `Bearing` y `GroundShares`: leídos. Con el tablero horizontal, el resultado es el de antes. Enteros y orden fijo: sin riesgo para el determinismo.
- Largos de 4, 5, 6, 6,5 y 12 m, un acceso, 20 y 26 % (1280 casos; la ficha solo mide 8 m): se construye todo lo que se construía y 5 más, sin tierra sobre el tablero (antes, 132 casos). Desde 5 m, escalón de 0,001 m.
- Con 4 m quedan 8 casos sobre 0,05 m, hasta 0,138 m (antes, 96, hasta 0,64 m). No es hallazgo: en tableros cortos y empinados las mismas celdas sirven a los dos extremos, aceptado por el usuario en la 042b (2026-12-31).

## Filtro y pruebas
- `Roads` en Release con las lentas, sobre la punta: 2112 pasan (sin contar la prueba temporal, ya retirada), 1 omitido, 0 fallan.
- `comprobar-tests-aflojados` (desde `ca8bc53bf`), `comprobar-premisas`, `comprobar-historia` y `validar-docs`: sin hallazgos.
- `comprobar-deuda`: una EXACTA, TD-497 (M), por `RoadPlanEvaluator.cs`, con historia herramientas-de-trazado 090. El resto, CARPETA.
- No repetido, tomado de la ficha: rápidas de la solución, lentas de `Session` y `SimCli`, y hash con río.

## Pendiente que no es hallazgo
- Captura en el juego revisada por el usuario: la ficha ya lo dice.
- `production/epics/caminos.md`: la principal actualiza el estado de la 043 y el bloqueo de la 042d (la 042b ya está integrada).
