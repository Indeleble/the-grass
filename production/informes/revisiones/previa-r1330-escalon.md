# Revisión previa: r1330-escalon (caminos 043)

Revisión independiente, 2027-01-01. Primera ronda (r1333-revision-043) hasta `1a561252e`: 3 hallazgos. Este repaso (r1341-repaso-043) lee solo `1a561252e...sesion/r1330-escalon`.

Commit revisado: 4695e735cd59cc87b87f9307ff8cdc6f6b2f8a36
Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 1

## Primera ronda
| Hallazgo | Estado |
|---|---|
| 1. Un segundo camino se rechaza o reabre el escalón | Cerrado en lo que es de esta historia: las celdas de apoyo ya no dependen del camino. Las parejas que quedan, apuntadas abajo |
| 2. El criterio 1 no se cumple en todas las laderas | Cerrado: con un solo camino, 0,001 m de escalón como mucho en 240 casos (antes, 0,13 m) |
| 3. La ficha no describe lo que queda | Abierto en parte: hallazgo 2 |

## Cómo se ha medido
Prueba temporal, ya retirada, en la partida montada: tablero de 8 m, cuatro posiciones del nodo, caídas del 10, 20 y 26 %. Con un camino, 480 casos: tablero al este, al sur, a 30° y a 45°, los dos extremos y cinco direcciones de acceso. Con dos caminos, 1280 casos (también en llano): tablero al este y al sur. Se ha repetido sobre `2eab80932` (antes de la historia) y `1a561252e`.

## Hallazgos abiertos
1. **Medio, solucionable ahora. Tierra a mitad de tablero (0,073 m en mi medida; 0,076 m en la ficha).** `RoadTerraformingRequest.cs`, `WithBanksUnder`; `AccessRamp.cs`, `DeckBanks`.
   - Causa: el apoyo sube la celda del extremo 0,8 mm, y eso ya es un relleno con su talud. En diagonal el talud baja 0,66 m hasta la celda siguiente y el terreno, 0,74 m: esa celda sube 0,077 m, bajo el centro del tablero. `DeckBanks.Fitted` debía evitarlo, pero mide el talud con la franja sin el apoyo; si el camino no rellena nada, no hay talud que medir y devuelve la franja tal cual.
   - Escenario: nodo (24300, 33900), tablero a 45°, acceso oblicuo. Pasa del tablero 0,019 m al 24 %, 0,046 m al 25 %, 0,073 m al 26 % y 0,087 m al 26,5 %. Ya ocurría antes de la historia.
   - Arreglo, probado: si `DeckBanks` no encuentra talud en `road`, medirlo otra vez con `piece.Surface.Strip`. Son unas 10 líneas en dos archivos que la rama ya toca.
   - Resultado: las cinco caídas quedan por debajo del tablero, no cambia ninguna cifra de las parejas y pasan los 1992 tests de la carpeta `Roads`, con las lentas.
   - Test que falta: ese escenario con `AssertUnderItsDeck`. `Hillside_TheHigherEndMeetsARoadAtAnyAngle` salta esa comprobación en los tableros oblicuos.
2. **Menor. «Lo que queda» de la ficha está incompleto y sin destino.**
   - Falta decir que hay parejas que se construyen con tierra sobre el tablero: nodo en el centro de una celda, oblicuo ya hecho y después uno de lado, 0,050 m al 10 % y 0,100 m al 20 %; y, fuera de la rejilla al 26 %, de lado y después recto, hasta 0,055 m.
   - Falta decir que también se rechazan los de lado tras un oblicuo o tras otro de lado, no solo tras el recto. «Dos casos» admitidos antes al 20 % se queda corto: con todas las parejas son 34.
   - Falta el destino de cada punto: el de «Apuntado», abajo. Tras el arreglo, actualizar también la línea de los 0,076 m.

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
- La 042d solo habla de llano. La principal tiene que añadirle:
  - CA-H042d-6: en ladera del 20 y 26 %, un segundo camino es construible en cualquier orden, con la primera obra sin empezar o hecha, o se rechaza con un motivo propio.
  - Ampliar CA-H042d-2 a las parejas del hallazgo 2, en ladera.

**Borde del extremo bajo con el tablero a 30° → caminos 042d, CA-H042d-7 (nuevo).**
- 0,022 m al 10 %, 0,044 m al 20 % y 0,057 m al 26 %, igual que antes de la historia. La celda de detrás del extremo se rellena hasta su cota y el borde lee también la vecina, que no cambia.
- He probado a dejar las celdas en la línea del tablero, como en el extremo alto: el máximo sigue en 0,057 m y aparecen casos nuevos a 45°. No tengo un arreglo que funcione.
- En el extremo alto a 30° quedan tres casos de 0,002 a 0,009 m, que irían con el mismo criterio.

## Filtro y pruebas
- Punta limpia, `Roads` en Release con las lentas: 2079 pasan, 1 omitido, 0 fallan. Coincide con la ficha.
- `comprobar-tests-aflojados` (desde `1a561252e`), `comprobar-premisas` y `comprobar-historia`: sin hallazgos.
- TDD: `d5ff3cbe4` (test) va antes que `0b6af10a8`, con fallo inicial de aserción.
- No repetido, tomado de la ficha: rápidas de la solución, lentas de `Session` y `SimCli`, y hash con río.

## Pendiente que no es hallazgo
- Captura en el juego revisada por el usuario: la ficha ya lo dice.
- `production/epics/caminos.md` sigue con la 043 en `Lista`, y la 042d como bloqueada por la 042b, que ya está integrada: lo cambia la principal.
