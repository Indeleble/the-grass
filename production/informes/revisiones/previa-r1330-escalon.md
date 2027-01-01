# Revisión previa: r1330-escalon (caminos 043)

Revisión independiente, 2027-01-01. Primera ronda (r1333-revision-043) hasta `1a561252e`: 3 hallazgos. Primer repaso (r1341-repaso-043) hasta `4695e735c`: 2 hallazgos. Este segundo repaso (r1343-repaso-043) lee solo `4695e735c...sesion/r1330-escalon`.

Commit revisado: ca8bc53bf7fb243f18467a3b5e1533ccd9c1fbd2
Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 1

## Rondas anteriores
| Hallazgo | Estado |
|---|---|
| Ronda 1: 1, segundo camino; 2, criterio 1 en todas las laderas | Cerrados en lo que miraban; el 2 no medía el extremo alto con acceso en el bajo: hallazgo 1 |
| Repaso 1: 1, tierra a mitad de tablero | Cerrado en `87a4c310e`, con test antes (`79d5d3885`). Con un camino, a 45°, 0 casos con tierra sobre el tablero del 10 al 26,5 % |
| Repaso 1: 2, «Lo que queda» incompleto y sin destino | Cerrado en lo que pedía; dos frases nuevas no son ciertas: hallazgo 2 |

## Cómo se ha medido
Prueba temporal, ya retirada, con 3312 casos: tablero de 8 m, cuatro posiciones del nodo, caídas del 10, 20, 24, 25, 26 y 26,5 %, tablero al este, al sur, a 15°, 30°, 45°, 60° y 75°. Un acceso en un extremo, uno en cada extremo (los dos órdenes, con la primera obra hecha o sin empezar) y dos en el alto. Repetida sobre `2eab80932` (antes de la historia) y con el código de `4695e735c`.
Frente a `4695e735c`, el arreglo cambia 6 casos: 4 pierden la tierra a mitad de tablero. Los otros 2 (60°, al 24 y 25 %, acceso bajo ya hecho y después el alto) cambian tierra sobre el tablero (0,002 y 0,023 m) por escalón (0,013 y 0,033 m). Las parejas dan las mismas cifras que la tabla de abajo.

## Hallazgos abiertos
1. **Medio, solucionable ahora. El acceso del extremo bajo abre un escalón de 0,10 m en el alto.** `AccessRamp.cs`, `DeckEnd.BearingHeight` y `HeightBeside`. No lo introduce la rama: la cifra es la misma en `2eab80932`. Pero incumple el criterio 1.
   - Escenario: nodo (25000, 33000), tablero a 45°, 26 %, acceso recto en el extremo bajo, solo o tras el alto. El terreno queda 0,102 m bajo el extremo alto (límite del test: 0,05 m), y 0,142 m al 26,5 %. También (24000, 32000) a 30°: 0,042 m al 26 % y 0,060 m al 26,5 %. Al 20 % no pasa.
   - Causa: la historia arregló solo el extremo del que el tablero baja. En el bajo, las celdas de delante, bajo el tablero, se excavan hasta la cota del extremo (0,61 m en ese caso) y el talud sube por debajo del tablero hasta el otro extremo.
   - Las mismas celdas causan los rechazos `earthworks_rejected 4` y `slope_too_steep` con un camino en cada extremo, que la ficha manda a la 042d.
   - Arreglo probado, solo en `AccessRamp.cs` (unas 20 líneas): si el tablero sube desde el extremo, `BearingHeight` da a sus celdas la línea del tablero, también prolongada hacia atrás, y `HeightBeside` usa esa misma línea para los puntos de detrás. Hacen falta las dos partes: con la primera sola aparece tierra a 45° con el acceso de lado. Eso explica que el primer repaso lo descartara.

   | Con el arreglo probado | Punta | Probado |
   |---|---|---|
   | Escalón máximo del extremo alto | 0,142 m | 0,001 m |
   | Un camino en cada extremo, 30° y 45°, 26 %: se construyen | 23 de 32 | 32 de 32 |
   | Acceso bajo a 30°, tierra sobre el tablero, 10 y 20 % | 0,022 y 0,044 m | ninguna |
   | Acceso bajo a 30°, 26 % | 0,057 m | 0,013 m |
   | Acceso bajo a 45°, 26 % | ninguna | 0,004 m, 4 casos de lado |
   | Carpeta `Roads` en Release, con las lentas | pasa | pasa |

   - Sin medir: terreno llano detrás del extremo bajo. Ahí la línea prolongada queda por debajo del suelo y excavaría; hay que dejar el terreno como está, igual que se hizo en el alto, y comprobarlo.
   - Test que falta: `Hillside_BothEndsOfTheDeckMeetTheGround` solo prueba tableros al este y al sur. Ampliarlo a 30° y 45° falla hoy.
2. **Menor. Dos frases nuevas o revisadas de la ficha no son ciertas, y la 042d las hereda.**
   - «0,001 m como mucho en todos los casos que se construyen»: falso con acceso en el extremo bajo (hallazgo 1).
   - «Con la primera obra hecha se construye»: falso si el primero es el del extremo bajo; esos dos nodos dan `slope_too_steep`. Además, con la primera obra sin empezar y el bajo primero, al 26 % también se rechazan (24000, 33000) y (24000, 32000) a 45°, y (24000, 33000) a 30°.
   - Tras el arreglo, rehacer las cifras de la ficha y, en la 042d, CA-H042d-6 (el acceso al otro extremo) y CA-H042d-7 («ya se ha probado y no lo arregla»): solo debe quedar allí lo que siga pasando.

## Apuntado, con destino: no es solucionable en esta rama
**Parejas de caminos en el extremo alto → caminos 042d.**

| Caída | Obra del primero | Se construyen antes de la historia | En `1a561252e` | En la punta | Rechazos en la punta |
|---|---|---|---|---|---|
| 10 % | las dos | 320 de 320 | 320 | 320 | ninguno |
| 20 % | sin empezar | 69 de 160 | 60 | 85 | 64 `ramp_too_steep`, 11 `earthworks_rejected 4` |
| 20 % | hecha | 116 de 160 | 113 | 100 | 60 `ramp_too_steep` |
| 26 % | sin empezar | 20 de 160 | 14 | 16 | 128 `ramp_too_steep`, 16 `earthworks_rejected 4` |
| 26 % | hecha | 50 de 160 | 31 | 28 | 119 `ramp_too_steep`, 13 `slope_too_steep` |

- Frente a `1a561252e` se ganan 63 parejas y se pierden 52. De las perdidas, solo 5 quedaban bien (escalón de 0,05 m como mucho y nada sobre el tablero); las demás dejaban escalón, hasta 0,11 m, o tierra sobre el tablero, hasta 0,18 m.
- Casi todo `ramp_too_steep` sale de `StepsOffDecks`: la plataforma de la unión sigue la ladera y, en un camino que la cruza, el borde queda a 0,15 m del tablero al 20 % y a 0,195 m al 26 %. El límite es 0,134 m.
- **Subir ese límite a los 0,25 m aceptados no vale.** Probado: se construyen 300 de 320 al 20 % y 261 de 320 al 26 %, pero 41 dejan tierra sobre el tablero, hasta 0,184 m, y fallan tests de `Roads` que fijan ese límite. Lo aceptado en la 042b es terreno por debajo del extremo, no por encima.
- Lo que hay que cambiar es la plataforma (`RoadPlanJunctions.cs`, `RoadPlanElevation.cs`), que es la 042d. `RoadPlanJunctions.cs` está además cambiado en `sesion/r1021-056`, sin integrar.
- Añadido ya a la 042d en `ca8bc53bf`:
  - CA-H042d-6: en ladera del 20 y 26 %, un segundo camino es construible en cualquier orden, con la primera obra sin empezar o hecha, o se rechaza con un motivo propio.
  - Ampliar CA-H042d-2 a las parejas del hallazgo 2, en ladera.

**Borde del extremo bajo con el tablero a 30° → caminos 042d, CA-H042d-7 (nuevo).**
- 0,022 m al 10 %, 0,044 m al 20 % y 0,057 m al 26 %, igual que antes de la historia. La celda de detrás del extremo se rellena hasta su cota y el borde lee también la vecina, que no cambia.
- El primer repaso no encontró arreglo. El segundo sí, para casi todo: hallazgo 1. Aquí queda solo lo que siga pasando después.
- En el extremo alto a 30° quedan cuatro casos de 0,001 a 0,009 m, que irían con el mismo criterio.

## Filtro y pruebas
- `Roads` en Release con las lentas, sobre la punta: 2079 pasan (sin contar la prueba temporal), 1 omitido, 0 fallan.
- `comprobar-tests-aflojados` (desde `4695e735c`), `comprobar-premisas`, `comprobar-historia` y `validar-docs`: sin hallazgos. `comprobar-deuda`: ninguna EXACTA.
- TDD: `79d5d3885` (test) va antes que `87a4c310e`, con fallo inicial de aserción.
- No repetido, tomado de la ficha: rápidas de la solución, lentas de `Session` y `SimCli`, y hash con río.

## Pendiente que no es hallazgo
- Captura en el juego revisada por el usuario: la ficha ya lo dice.
- `production/epics/caminos.md` sigue con la 043 en `Lista`, y la 042d como bloqueada por la 042b, que ya está integrada: lo cambia la principal.
