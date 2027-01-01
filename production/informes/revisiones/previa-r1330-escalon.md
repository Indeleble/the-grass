# Revisión previa: r1330-escalon (caminos 043)

Revisión independiente (r1333-revision-043, solo lectura) del diff `main...sesion/r1330-escalon`, 2027-01-01.

Commit revisado: 1a561252ec0ba03263d74c7d26b920a8a571835d
Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 0

## Cómo se ha medido
Prueba temporal, ya borrada, con la partida montada de `FootbridgeAccessTests`, sobre `main` y sobre la rama: tablero de 8 m, cuatro posiciones del nodo, caídas del 10, 20 y 26 %, terreno de detrás bajando, llano o subiendo, y camino recto, a 45° o de lado. Además, dos caminos en el mismo extremo.
- De 368 medidas comparables del escalón, 89 mejoran, 278 quedan igual y 1 empeora (hallazgo 1).
- Casi todos los tableros a 30° y 45° se rechazaron con `deck_cuts_terrain` en la propia prueba: en diagonal hay muy pocos casos medidos.

## Hallazgos
1. **Medio. Con el nodo fuera de la rejilla, un segundo camino se rechaza o vuelve a abrir el escalón.** `RoadPlanSurface.cs:65-69`, `AccessRamp.cs:70-75`.
   - Antes, todo camino de un mismo extremo pedía la misma cota para las celdas de apoyo. Ahora depende de la franja de cada uno, y dos caminos piden cotas distintas para la misma celda.
   - Escenario: nodo en (24300, 33900), ladera y tablero del 20 %. Se traza un camino de lado (a 90°, o a 45° del que sube) y, sin que empiece su obra, el que sube recto. El segundo sale no construible: `earthworks_rejected 4` (`OverlapsWorkOrder`). En `main` los dos se construyen.
   - Con el que sube ya construido, el segundo vuelve a excavar: el escalón pasa de 0,041 a 0,071 m (a 90°) o a 0,068 m (a 45°).
   - No es nuevo en los demás nodos: con el nodo en un lado o en una esquina, `main` ya rechaza varias de estas parejas.
2. **Medio. El criterio 1 no se cumple en todas las laderas que admite el tablero.** Mismo código.
   - Una celda de apoyo fuera de la franja da `null` en `levelOf` y se excava hasta la cota del extremo, aunque el terreno suba. Queda un hoyo junto al camino y la media baja.
   - Camino recto y ladera uniforme del 26 %, nodo en (24300, 33900): 0,053 m, por encima de los 0,05 m del test. Con el camino a 45° en ese nodo: 0,053 m al 20 % y 0,069 m al 26 %.
   - El test nuevo solo llega al 20 % y con el camino recto; el tablero admite hasta 15° (26,8 %).
   - **Arreglo propuesto para 1 y 2, probado solo con esta medida:** fuera de la franja, usar como cota la del terreno (`terrain.Surface(cell)`), con el mismo tope de la línea del tablero. Con (24300, 33900), el recto baja a 0 y el de 45° a 0,004 m con el tablero hacia el este (hacia el sur, el de 45° no cambia: 0,057 m al 20 % y 0,074 m al 26 %); los dos caminos se construyen sin empezar obra y quedan a 0. No he pasado la batería con ese cambio.
   - Tests que faltan: 26 % en `Hillsides`, y dos caminos en el extremo alto con el nodo fuera de la rejilla, con la obra sin empezar y ya hecha.
3. **Menor. La ficha no describe bien lo que queda con escalón.** «Decisiones propias», segundo punto.
   - También queda si el camino sube en oblicuo o menos que el tablero: a 45°, 0,050 m al 20 % y 0,065 m al 26 %, con el nodo en un lado o en una esquina.
   - «Exigiría un lomo de tierra» no vale para un camino llano que cruza la ladera: detrás el terreno ya sube, y lo que falta es no excavarlo. Con el arreglo de 2, ese caso baja de 0,091 a 0 m en (24300, 33900) con el tablero hacia el este. En un lado o en una esquina sigue en 0,10 m, porque la celda es del propio camino.
   - Falta escribir las cifras: hasta 0,13 m con el 26 %.

## Lo que se pedía mirar
- **Lomo o escalón nuevo por la celda que conserva su cota: no.** La celda toma la menor de dos cotas, la del camino y la de la línea del tablero prolongada. Con el camino recto, la media no pasa de la cota del extremo y el perfil no sube para volver a bajar. En ninguna de las medidas de un solo camino aparece un lomo mayor que en `main`.
- **Terreno por encima del tablero: nada nuevo.** 22 casos en la rama y 26 en `main`. Los que quedan ya estaban en `main`.
- **Camino llano o bajando desde el extremo alto: aceptable y dicho, con la corrección del hallazgo 3.** El escalón es el mismo que en `main`: 0,05 m al 10 %, 0,10 m al 20 % y 0,13 m al 26 %. Está por debajo de los 25 cm que aceptó el usuario en la 042b (2026-12-31). Si el terreno de detrás es llano o baja, quitarlo sí exigiría levantar tierra.

## Filtro y pruebas
- Sobre el código de la punta: rápidas de `Roads` en Debug, 1758 pasan, 1 omitida, 0 fallan; lentas de `Roads` en Release, 159 pasan, 0 fallan. Sin avisos.
- `comprobar-historia`, `comprobar-premisas` y `comprobar-tests-aflojados`: sin hallazgos. `comprobar-deuda`: ninguna EXACTA.
- TDD: `79fb8a254` (test) va antes que `7b8614fd7`, con fallo inicial de aserción.
- No repetido, tomado de la ficha: rápidas de la solución, lentas de `Session` y `SimCli`, y hash con río (`535b9d6f9013378b`).

## Pendiente que no es hallazgo
- Captura en el juego revisada por el usuario: la ficha ya lo dice.
- `production/epics/caminos.md` sigue con la 043 en `Lista`: lo cambia la principal al integrar.
